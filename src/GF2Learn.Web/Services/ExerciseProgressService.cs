using GF2Learn.Web.Data;
using GF2Learn.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GF2Learn.Web.Services;

public interface IExerciseProgressService
{
    Task<ExercisePartVersionDto?> SavePartAsync(
        string userSub, SaveExercisePartRequest request, bool asDraft, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExercisePartAnswerDto>> GetAnswersAsync(
        string userSub,
        string contentSlug,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExercisePartVersionDto>> GetPartVersionsAsync(
        string userSub,
        string contentSlug,
        int partIndex,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExerciseChapterProgress>> GetExerciseProgressAsync(
        string userSub,
        IReadOnlyList<(string Slug, int TotalParts)> exercises,
        CancellationToken cancellationToken = default);

    Task SaveVerificationAsync(
        string userSub,
        string contentSlug,
        int partIndex,
        bool isSolved,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExercisePartVerificationDto>> GetVerificationsAsync(
        string userSub,
        string contentSlug,
        CancellationToken cancellationToken = default);
}

public sealed class ExerciseProgressService(Gf2LearnDbContext db, ContentService content, ExerciseCatalog catalog) : IExerciseProgressService
{
    internal const int MaxAnswerLength = 16_000;
    internal const int MaxVersionsPerPart = 10;

    public async Task<ExercisePartVersionDto?> SavePartAsync(
        string userSub, SaveExercisePartRequest request, bool asDraft, CancellationToken cancellationToken = default)
    {
        var (slug, partIndex, text, revision) = request;
        var item = content.GetExercise(slug);
        if (item is null || partIndex < 0 || partIndex >= catalog.CountParts(item.Body))
            throw new ArgumentException("Opgaven findes ikke.");
        if (text is null || text.Contains('\0') || (!asDraft && string.IsNullOrWhiteSpace(text)))
            throw new ArgumentException("Skriv kode, før du gemmer en version.");
        if (text.Length > MaxAnswerLength)
            throw new ArgumentException("Koden fylder mere end 16.000 tegn. Intet blev gemt.");

        // The progress endpoint holds a per-account transaction lock through this operation.
        var workspace = await db.ExerciseWorkspaces.FindAsync([userSub, slug, partIndex], cancellationToken);
        var rows = await db.ExerciseAnswers.Where(a => a.UserSub == userSub
            && a.ContentSlug == slug && a.PartIndex == partIndex).ToListAsync(cancellationToken);
        var versions = rows.OrderByDescending(a => a.CompletedAt).ThenByDescending(a => a.Id).ToArray();
        var last = versions.FirstOrDefault();
        var current = workspace?.Revision ?? last?.Id ?? 0;
        var sameVersion = last?.AnswerText == text;

        // A retry after a lost response may already have succeeded.
        if (workspace?.Draft == text && asDraft)
            return new(0, text, workspace.UpdatedAt, current, true);
        if (workspace?.Draft is null && sameVersion)
            return new(last!.Id, text, last.CompletedAt, current);
        if (revision != current)
            return null;

        var now = DateTimeOffset.UtcNow;
        if (workspace is null)
        {
            workspace = new ExerciseWorkspace { UserSub = userSub, ContentSlug = slug, PartIndex = partIndex };
            db.Add(workspace);
        }
        workspace.Revision = current + 1;
        workspace.Draft = asDraft && !sameVersion ? text : null;
        workspace.UpdatedAt = now;

        if (!asDraft && !sameVersion)
        {
            db.RemoveRange(versions.Skip(MaxVersionsPerPart - 1));
            last = new ExerciseAnswer
            {
                UserSub = userSub, ContentSlug = slug, PartIndex = partIndex,
                AnswerText = text, CompletedAt = now
            };
            db.Add(last);
        }
        await db.SaveChangesAsync(cancellationToken);
        return workspace.Draft is not null
            ? new(0, text, now, workspace.Revision, true)
            : new(last!.Id, text, last.CompletedAt, workspace.Revision);
    }

    public async Task<IReadOnlyList<ExercisePartAnswerDto>> GetAnswersAsync(
        string userSub, string contentSlug, CancellationToken cancellationToken = default)
    {
        await using var snapshot = db.Database.IsNpgsql() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, cancellationToken)
            : null;
        var rows = await db.ExerciseAnswers.AsNoTracking()
            .Where(a => a.UserSub == userSub && a.ContentSlug == contentSlug)
            .ToListAsync(cancellationToken);
        var latest = rows.OrderByDescending(a => a.CompletedAt).ThenByDescending(a => a.Id)
            .DistinctBy(a => a.PartIndex).ToDictionary(a => a.PartIndex);
        var workspaces = await db.ExerciseWorkspaces.AsNoTracking()
            .Where(a => a.UserSub == userSub && a.ContentSlug == contentSlug)
            .ToDictionaryAsync(a => a.PartIndex, cancellationToken);

        return latest.Keys.Union(workspaces.Keys).Order().Select(index =>
        {
            var version = latest.GetValueOrDefault(index);
            var workspace = workspaces.GetValueOrDefault(index);
            var draft = workspace?.Draft;
            return new ExercisePartAnswerDto(index, draft ?? version?.AnswerText,
                draft is null ? version!.CompletedAt : workspace!.UpdatedAt,
                workspace?.Revision ?? version!.Id, draft is not null);
        }).ToList();
    }

    public async Task<IReadOnlyList<ExercisePartVersionDto>> GetPartVersionsAsync(
        string userSub,
        string contentSlug,
        int partIndex,
        CancellationToken cancellationToken = default)
    {
        return await db.ExerciseAnswers
            .AsNoTracking()
            .Where(a => a.UserSub == userSub
                        && a.ContentSlug == contentSlug
                        && a.PartIndex == partIndex)
            .OrderByDescending(a => a.CompletedAt).ThenByDescending(a => a.Id)
            .Take(MaxVersionsPerPart)
            .Select(a => new ExercisePartVersionDto(a.Id, a.AnswerText, a.CompletedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExerciseChapterProgress>> GetExerciseProgressAsync(
        string userSub,
        IReadOnlyList<(string Slug, int TotalParts)> exercises,
        CancellationToken cancellationToken = default)
    {
        var withParts = exercises.Where(e => e.TotalParts > 0).ToList();
        if (withParts.Count == 0)
            return [];

        var slugs = withParts.Select(e => e.Slug).ToList();
        var totalPartsBySlug = withParts.ToDictionary(
            exercise => exercise.Slug,
            exercise => exercise.TotalParts,
            StringComparer.Ordinal);
        var verifiedParts = await db.ExercisePartVerifications
            .AsNoTracking()
            .Where(v => v.UserSub == userSub
                        && slugs.Contains(v.ContentSlug)
                        && v.IsSolved)
            .Select(v => new { v.ContentSlug, v.PartIndex })
            .ToListAsync(cancellationToken);

        var completedCounts = verifiedParts
            .Where(part => part.PartIndex >= 0
                           && part.PartIndex < totalPartsBySlug[part.ContentSlug])
            .GroupBy(x => x.ContentSlug)
            .ToDictionary(g => g.Key, g => g.Count());

        return withParts
            .Select(e =>
            {
                var completed = completedCounts.GetValueOrDefault(e.Slug, 0);
                return new ExerciseChapterProgress(
                    e.Slug,
                    e.TotalParts,
                    completed,
                    completed >= e.TotalParts);
            })
            .ToList();
    }

    public async Task SaveVerificationAsync(
        string userSub,
        string contentSlug,
        int partIndex,
        bool isSolved,
        CancellationToken cancellationToken = default)
    {
        // Acquire the account lock after the external AI request has completed.
        await using var tx = db.Database.IsNpgsql() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
        await db.LockProgressAsync(userSub, cancellationToken);
        var existing = await db.ExercisePartVerifications
            .FirstOrDefaultAsync(
                v => v.UserSub == userSub
                     && v.ContentSlug == contentSlug
                     && v.PartIndex == partIndex,
                cancellationToken);

        var verifiedAt = DateTimeOffset.UtcNow;
        if (existing is null)
        {
            db.ExercisePartVerifications.Add(new ExercisePartVerification
            {
                UserSub = userSub,
                ContentSlug = contentSlug,
                PartIndex = partIndex,
                IsSolved = isSolved,
                VerifiedAt = verifiedAt
            });
        }
        else
        {
            existing.IsSolved = isSolved;
            existing.VerifiedAt = verifiedAt;
        }

        await db.SaveChangesAsync(cancellationToken);
        if (tx is not null) await tx.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExercisePartVerificationDto>> GetVerificationsAsync(
        string userSub,
        string contentSlug,
        CancellationToken cancellationToken = default)
    {
        return await db.ExercisePartVerifications
            .AsNoTracking()
            .Where(v => v.UserSub == userSub && v.ContentSlug == contentSlug)
            .OrderBy(v => v.PartIndex)
            .Select(v => new ExercisePartVerificationDto(v.PartIndex, v.IsSolved, v.VerifiedAt))
            .ToListAsync(cancellationToken);
    }
}
