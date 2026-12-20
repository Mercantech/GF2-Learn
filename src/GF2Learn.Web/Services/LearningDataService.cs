using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using GF2Learn.Web.Data;
using GF2Learn.Web.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GF2Learn.Web.Services;

public sealed class LearningDataService(Gf2LearnDbContext db, ContentService content,
    KnowledgeCheckCatalog quizzes, IDataProtectionProvider protection)
{
    internal const int Format = 1;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly Dictionary<string, ContentItem> _chapters = content.GetAll()
        .Where(c => c.Section == ContentSectionType.Curriculum).ToDictionary(c => c.Slug);
    private readonly Dictionary<string, ContentItem> _exercises = content.GetAll()
        .Where(c => c.Section == ContentSectionType.Exercises).ToDictionary(c => c.Slug);

    public async Task<LearningSummary> ReadAsync(string sub, CancellationToken ct)
    {
        await using var tx = db.Database.IsNpgsql() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct) : null;

        var versions = await db.ExerciseAnswers.AsNoTracking().Where(a => a.UserSub == sub).ToListAsync(ct);
        var work = await db.ExerciseWorkspaces.AsNoTracking().Where(w => w.UserSub == sub && w.Draft != null)
            .ToDictionaryAsync(w => (w.ContentSlug, w.PartIndex), ct);
        var approvals = await db.ExercisePartVerifications.AsNoTracking().Where(v => v.UserSub == sub && v.IsSolved)
            .ToDictionaryAsync(v => (v.ContentSlug, v.PartIndex), ct);
        var answers = await db.KnowledgeCheckAnswers.AsNoTracking().Where(a => a.UserSub == sub).ToListAsync(ct);
        var readings = await db.CurriculumReads.AsNoTracking().Where(r => r.UserSub == sub).ToListAsync(ct);

        var parts = _exercises.ToDictionary(p => p.Key, p => ExercisePageBuilder.Parse(p.Value.Body));
        var questions = _chapters.ToDictionary(c => c.Key, c => quizzes.Parse(c.Value.Body));
        var grouped = versions.ToLookup(v => (v.ContentSlug, v.PartIndex));
        var keys = grouped.Select(g => g.Key).Union(work.Keys).Union(approvals.Keys)
            .OrderBy(k => k.ContentSlug, StringComparer.Ordinal).ThenBy(k => k.PartIndex);
        var exercises = keys.Select(key =>
        {
            var (slug, index) = key;
            var draft = work.GetValueOrDefault(key);
            var title = parts.GetValueOrDefault(slug)?.ElementAtOrDefault(index)?.Title ?? $"Opgave {index + 1}";
            var history = grouped[key].OrderByDescending(v => v.CompletedAt).ThenByDescending(v => v.Id)
                .Select(v => new SavedVersion(v.AnswerText ?? "", v.CompletedAt)).ToArray();
            return new SavedExercise(slug, index, Name(_exercises, slug), title, draft?.Draft,
                draft?.UpdatedAt, history, approvals.GetValueOrDefault(key)?.VerifiedAt);
        }).ToArray();

        var quiz = answers.OrderBy(a => a.ContentSlug, StringComparer.Ordinal).ThenBy(a => a.QuestionIndex).Select(a =>
        {
            var q = questions.GetValueOrDefault(a.ContentSlug)?.ElementAtOrDefault(a.QuestionIndex);
            return new SavedQuiz(a.ContentSlug, a.QuestionIndex, Name(_chapters, a.ContentSlug),
                q?.Text ?? $"Spørgsmål {a.QuestionIndex + 1}", a.SelectedIndex,
                q?.Options.ElementAtOrDefault(a.SelectedIndex) ?? $"Valg {a.SelectedIndex + 1}",
                q?.CorrectIndex == a.SelectedIndex, a.AnsweredAt);
        }).ToArray();
        var read = readings.OrderBy(r => r.ContentSlug, StringComparer.Ordinal).Select(r =>
            new SavedReading(r.ContentSlug, Name(_chapters, r.ContentSlug), r.ReadAt)).ToArray();

        return new LearningSummary(new(Format, DateTimeOffset.UtcNow, exercises, quiz, read),
            parts.Values.Sum(p => p.Count), questions.Values.Sum(q => q.Count), _chapters.Count);
    }

    private static string Name(Dictionary<string, ContentItem> items, string slug) =>
        items.TryGetValue(slug, out var item) ? NavigationService.DisplayTitle(item) : slug;

    private IDataProtector ForAccount(string sub) => protection.CreateProtector("GF2Learn.LearningBackup.v1", sub);

    private static string Digest<T>(T data) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(data, Json)));

    public async Task<LearningBackup> ExportAsync(string sub, CancellationToken ct)
    {
        var data = (await ReadAsync(sub, ct)).Data;
        return new(data, ForAccount(sub).Protect(Digest(data)));
    }

    public bool IsValid(string sub, LearningBackup? backup)
    {
        if (backup?.Data is not { Format: Format, Exercises: not null, Quiz: not null, Reading: not null }
            || string.IsNullOrEmpty(backup.Proof) || backup.Proof.Length > 1024) return false;
        try
        {
            return ForAccount(sub).Unprotect(backup.Proof) == Digest(backup.Data);
        }
        catch (CryptographicException) { return false; }
    }

    // Only the confirmation request writes. The ticket also covers the current data:
    // a save in another tab requires a new preview instead of silently changing the plan.
    public async Task<ImportPreview?> ImportAsync(string sub, LearningBackup backup, string? ticket, CancellationToken ct)
    {
        if (!IsValid(sub, backup))
            throw new InvalidDataException("Vælg en uændret GF2 Learn-fil fra din egen konto.");

        var now = (await ReadAsync(sub, ct)).Data;
        var protector = ForAccount(sub).CreateProtector("preview").ToTimeLimitedDataProtector();
        var fingerprint = Digest(new { backup.Proof, now.Exercises, now.Quiz, now.Reading });
        if (ticket is not null)
        {
            try
            {
                if (ticket.Length > 1024 || protector.Unprotect(ticket) != fingerprint)
                    return null;
            }
            catch (CryptographicException) { return null; }
        }

        var plan = new ImportSummary();
        var incoming = backup.Data;
        var changes = new List<object>();
        var current = now.Exercises.ToDictionary(x => (x.Slug, x.PartIndex));
        var catalog = _exercises.ToDictionary(x => x.Key, x => ExercisePageBuilder.Parse(x.Value.Body));
        foreach (var item in incoming.Exercises)
        {
            var key = (item.Slug, item.PartIndex);
            var part = catalog.GetValueOrDefault(item.Slug)?.ElementAtOrDefault(item.PartIndex);
            if (part is null || item.Title != part.Title)
            {
                plan.Skipped += item.Versions.Length + (item.Draft is null ? 0 : 1) + (item.VerifiedAt.HasValue ? 1 : 0);
                continue;
            }

            var existing = current.GetValueOrDefault(key);
            var versions = existing?.Versions ?? [];
            var room = ExerciseProgressService.MaxVersionsPerPart - versions.Length;
            var restore = new List<ExerciseAnswer>();
            foreach (var version in item.Versions)
            {
                if (versions.Contains(version))
                {
                    plan.Duplicates++;
                    continue;
                }
                // Restores never evict a version or move a different answer to the top.
                if (room <= 0 || version.Code.Length > ExerciseProgressService.MaxAnswerLength
                    || (versions.Length > 0 && version.SavedAt >= versions[0].SavedAt))
                {
                    plan.Skipped++;
                    continue;
                }
                restore.Add(new ExerciseAnswer { UserSub = sub, ContentSlug = item.Slug,
                    PartIndex = item.PartIndex, AnswerText = version.Code, CompletedAt = version.SavedAt });
                room--;
                plan.Versions++;
            }

            // When timestamps tie, the highest database id represents the newest save.
            restore.Reverse();
            changes.AddRange(restore);

            if (item.Draft is not null && item.DraftAt is { } time)
            {
                if (existing?.Draft == item.Draft || versions.FirstOrDefault()?.Code == item.Draft)
                    plan.Duplicates++;
                else if (existing?.Draft is not null || versions.FirstOrDefault()?.SavedAt >= time)
                    plan.Skipped++;
                else
                {
                    if (ticket is not null)
                    {
                        var workspace = await db.ExerciseWorkspaces.FindAsync([sub, item.Slug, item.PartIndex], ct);
                        if (workspace is null)
                        {
                            workspace = new ExerciseWorkspace { UserSub = sub, ContentSlug = item.Slug, PartIndex = item.PartIndex };
                            // Older accounts may have a version but no workspace row yet.
                            workspace.Revision = (await db.ExerciseAnswers.Where(v => v.UserSub == sub &&
                                v.ContentSlug == item.Slug && v.PartIndex == item.PartIndex)
                                .MaxAsync(v => (long?)v.Id, ct)) ?? 0;
                            changes.Add(workspace);
                        }
                        workspace.Revision++;
                        workspace.UpdatedAt = time;
                        workspace.Draft = item.Draft;
                    }
                    plan.Drafts++;
                }
            }

            if (item.VerifiedAt is { } verifiedAt)
            {
                if (existing?.VerifiedAt is not null) plan.Duplicates++;
                else
                {
                    if (ticket is not null)
                    {
                        var approval = await db.ExercisePartVerifications.SingleOrDefaultAsync(v => v.UserSub == sub
                            && v.ContentSlug == item.Slug && v.PartIndex == item.PartIndex, ct);
                        if (approval is null)
                        {
                            approval = new ExercisePartVerification { UserSub = sub, ContentSlug = item.Slug, PartIndex = item.PartIndex };
                            changes.Add(approval);
                        }
                        approval.IsSolved = true;
                        approval.VerifiedAt = verifiedAt;
                    }
                    plan.Approvals++;
                }
            }
        }

        var questions = _chapters.ToDictionary(x => x.Key, x => quizzes.Parse(x.Value.Body));
        var answered = now.Quiz.ToDictionary(a => (a.Slug, a.QuestionIndex));
        foreach (var a in incoming.Quiz)
        {
            var q = questions.GetValueOrDefault(a.Slug)?.ElementAtOrDefault(a.QuestionIndex);
            if (q is null || q.Text != a.Question || q.Options.ElementAtOrDefault(a.SelectedIndex) != a.Answer)
                plan.Skipped++;
            else if (answered.TryGetValue((a.Slug, a.QuestionIndex), out var prior))
            {
                if (prior.SelectedIndex == a.SelectedIndex) plan.Duplicates++;
                else plan.Skipped++;
            }
            else
            {
                changes.Add(new KnowledgeCheckAnswer { UserSub = sub, ContentSlug = a.Slug,
                    QuestionIndex = a.QuestionIndex, SelectedIndex = a.SelectedIndex,
                    IsCorrect = a.SelectedIndex == q.CorrectIndex, AnsweredAt = a.AnsweredAt });
                plan.Answers++;
            }
        }
        var read = now.Reading.Select(c => c.Slug).ToHashSet();
        foreach (var r in incoming.Reading)
        {
            if (!_chapters.ContainsKey(r.Slug)) plan.Skipped++;
            else if (read.Contains(r.Slug)) plan.Duplicates++;
            else
            {
                changes.Add(new CurriculumRead { UserSub = sub, ContentSlug = r.Slug, ReadAt = r.ReadAt });
                plan.Readings++;
            }
        }
        if (ticket is null)
            return new(plan, protector.Protect(fingerprint, TimeSpan.FromMinutes(10)), incoming.ExportedAt);

        db.AddRange(changes);
        await db.SaveChangesAsync(ct);
        return new(plan, null, incoming.ExportedAt);
    }

    public sealed record ImportPreview(ImportSummary Summary, string? Ticket, DateTimeOffset ExportedAt);
}
