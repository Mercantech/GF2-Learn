using System.Text.Json;
using GF2Learn.Web.Data;
using GF2Learn.Web.Models;
using GF2Learn.Web.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GF2Learn.Tests.Services;

public sealed class LearningDataTests
{
    private const string Exercise = "01-variabler";
    private const string Chapter = "02-variabler-og-datatyper";
    private const string Owner = "learner-a";
    private const string Other = "learner-b";
    private static readonly ContentService Content = LoadContent();
    private readonly EphemeralDataProtectionProvider _keys = new();
    private readonly KnowledgeCheckCatalog _questions = new();

    [Fact]
    public async Task Accounts_cannot_read_or_import_each_others_work_even_for_the_same_part()
    {
        var backup = await CreateBackupAsync();
        await using var db = CreateDatabase();
        var data = Data(db);
        var progress = Exercises(db);
        Assert.NotNull(await progress.SavePartAsync(Other, new(Exercise, 0, "Mit svar", 0), false));
        var before = await data.ExportAsync(Other, default);
        Assert.False(data.IsValid(Other, backup));
        await Assert.ThrowsAsync<InvalidDataException>(() => data.ImportAsync(Other, backup, null, default));
        Assert.Empty((await data.ReadAsync(Owner, default)).Data.Exercises);

        var preview = await data.ImportAsync(Owner, backup, null, default);
        Assert.NotNull(preview?.Ticket);
        await Assert.ThrowsAsync<InvalidDataException>(() => data.ImportAsync(Other, backup, preview.Ticket, default));
        Assert.NotNull(await data.ImportAsync(Owner, backup, preview.Ticket, default));
        Assert.Equal("Mit svar", Assert.Single(await progress.GetAnswersAsync(Other, Exercise)).AnswerText);
        Assert.Equal("Kladde", Assert.Single(await progress.GetAnswersAsync(Owner, Exercise)).AnswerText);
        Assert.Empty(await progress.GetVerificationsAsync(Other, Exercise));
        var after = (await data.ReadAsync(Other, default)).Data;
        Assert.Equal(Assert.Single(before.Data.Exercises).Versions, Assert.Single(after.Exercises).Versions);
        Assert.Null(after.Exercises[0].Draft);
        Assert.Null(after.Exercises[0].VerifiedAt);
        Assert.Empty(after.Quiz);
        Assert.Empty(after.Reading);
    }

    [Fact]
    public async Task Preview_is_read_only_and_confirmation_restores_all_progress_only_once()
    {
        var file = JsonSerializer.Serialize(await CreateBackupAsync(), JsonSerializerOptions.Web);
        var backup = JsonSerializer.Deserialize<LearningBackup>(file, JsonSerializerOptions.Web);
        Assert.NotNull(backup);
        await using var db = CreateDatabase();
        var data = Data(db);
        var preview = await data.ImportAsync(Owner, backup, null, default);
        Assert.NotNull(preview?.Ticket);
        Assert.Equal(2, preview.Summary.Versions);
        Assert.Equal(1, preview.Summary.Drafts);
        Assert.Equal(1, preview.Summary.Approvals);
        Assert.Equal(1, preview.Summary.Answers);
        Assert.Equal(1, preview.Summary.Readings);
        Assert.False(db.ChangeTracker.HasChanges());
        var empty = (await data.ReadAsync(Owner, default)).Data;
        Assert.Empty(empty.Exercises);
        Assert.Empty(empty.Quiz);
        Assert.Empty(empty.Reading);

        var restored = await data.ImportAsync(Owner, backup, preview.Ticket, default);
        Assert.NotNull(restored);
        Assert.Null(restored.Ticket);
        Assert.Equal(6, restored.Summary.Additions);
        db.ChangeTracker.Clear();
        var saved = (await data.ReadAsync(Owner, default)).Data;
        var original = Assert.Single(backup.Data.Exercises);
        var part = Assert.Single(saved.Exercises);
        Assert.Equal(original.Versions, part.Versions);
        Assert.Equal("Kladde", part.Draft);
        Assert.Equal(original.DraftAt, part.DraftAt);
        Assert.Equal(original.VerifiedAt, part.VerifiedAt);
        Assert.True(Assert.Single(await Exercises(db).GetVerificationsAsync(Owner, Exercise)).IsSolved);
        Assert.Equal(Assert.Single(backup.Data.Quiz), Assert.Single(saved.Quiz));
        Assert.True(saved.Quiz[0].IsCorrect);
        Assert.Equal(Assert.Single(backup.Data.Reading), Assert.Single(saved.Reading));

        Assert.Null(await data.ImportAsync(Owner, backup, preview.Ticket, default));
        var retry = await data.ImportAsync(Owner, backup, null, default);
        Assert.NotNull(retry?.Ticket);
        Assert.Equal(0, retry.Summary.Additions);
        Assert.Equal(6, retry.Summary.Duplicates);
        var repeated = await data.ImportAsync(Owner, backup, retry.Ticket, default);
        Assert.NotNull(repeated);
        Assert.Equal(0, repeated.Summary.Additions);
        Assert.Equal(2, await db.ExerciseAnswers.CountAsync());
    }

    [Fact]
    public async Task Restore_preserves_the_active_version_when_two_saves_share_a_timestamp()
    {
        await using var db = CreateDatabase();
        var progress = Exercises(db);
        var first = await progress.SavePartAsync(Owner, new(Exercise, 1, "Første", 0), false);
        Assert.NotNull(first);
        Assert.NotNull(await progress.SavePartAsync(Owner, new(Exercise, 1, "Seneste", first.Revision), false));
        foreach (var answer in db.ExerciseAnswers)
            answer.CompletedAt = first.SavedAt;
        await db.SaveChangesAsync();

        var backup = await Data(db).ExportAsync(Owner, default);
        await using var target = CreateDatabase();
        var data = Data(target);
        var preview = await data.ImportAsync(Owner, backup, null, default);
        Assert.NotNull(preview?.Ticket);
        Assert.NotNull(await data.ImportAsync(Owner, backup, preview.Ticket, default));
        Assert.Equal("Seneste", Assert.Single(await Exercises(target).GetAnswersAsync(Owner, Exercise)).AnswerText);
    }

    [Fact]
    public async Task Editing_the_file_or_swapping_in_another_valid_export_invalidates_confirmation()
    {
        var backup = await CreateBackupAsync();
        await using var db = CreateDatabase();
        var data = Data(db);
        var preview = await data.ImportAsync(Owner, backup, null, default);
        Assert.NotNull(preview?.Ticket);
        var tampered = backup with
        {
            Data = backup.Data with { Exercises = [backup.Data.Exercises[0] with { Draft = "Ændret" }] }
        };
        Assert.False(data.IsValid(Owner, tampered));
        await Assert.ThrowsAsync<InvalidDataException>(() => data.ImportAsync(Owner, tampered, preview.Ticket, default));
        var replacement = await data.ExportAsync(Owner, default);
        Assert.True(data.IsValid(Owner, replacement));
        Assert.Null(await data.ImportAsync(Owner, replacement, preview.Ticket, default));
        Assert.Empty(await db.ExerciseAnswers.ToListAsync());
        Assert.Empty(await db.ExerciseWorkspaces.ToListAsync());
    }

    [Fact]
    public async Task Saving_after_preview_requires_a_new_confirmation_and_preserves_the_new_draft()
    {
        var backup = await CreateBackupAsync();
        await using var db = CreateDatabase();
        var data = Data(db);
        var progress = Exercises(db);
        var preview = await data.ImportAsync(Owner, backup, null, default);
        Assert.NotNull(preview?.Ticket);
        Assert.NotNull(await progress.SavePartAsync(Owner, new(Exercise, 0, "Nyere kladde", 0), true));
        Assert.Null(await data.ImportAsync(Owner, backup, preview.Ticket, default));
        Assert.Empty(await db.ExerciseAnswers.ToListAsync());
        Assert.Empty(await db.KnowledgeCheckAnswers.ToListAsync());
        Assert.Empty(await db.CurriculumReads.ToListAsync());

        var revised = await data.ImportAsync(Owner, backup, null, default);
        Assert.NotNull(revised?.Ticket);
        Assert.Equal(1, revised.Summary.Skipped);
        Assert.Equal(0, revised.Summary.Drafts);
        Assert.NotNull(await data.ImportAsync(Owner, backup, revised.Ticket, default));
        Assert.Equal("Nyere kladde", Assert.Single(await progress.GetAnswersAsync(Owner, Exercise)).AnswerText);
    }

    [Fact]
    public async Task A_stale_tab_cannot_overwrite_a_draft_or_version_but_identical_retries_are_safe()
    {
        await using var db = CreateDatabase();
        var progress = Exercises(db);
        var request = new SaveExercisePartRequest(Exercise, 0, "Første", 0);
        var draft = await progress.SavePartAsync(Owner, request, true);
        Assert.NotNull(draft);
        Assert.True(draft.IsDraft);
        Assert.Equal(draft, await progress.SavePartAsync(Owner, request, true));
        Assert.Null(await progress.SavePartAsync(Owner, request with { AnswerText = "Forældet" }, false));
        Assert.Equal("Første", Assert.Single(await progress.GetAnswersAsync(Owner, Exercise)).AnswerText);
        Assert.Empty(await progress.GetPartVersionsAsync(Owner, Exercise, 0));

        var save = request with { Revision = draft.Revision };
        var version = await progress.SavePartAsync(Owner, save, false);
        Assert.NotNull(version);
        Assert.False(version.IsDraft);
        Assert.True(version.Revision > draft.Revision);
        Assert.Equal(version, await progress.SavePartAsync(Owner, save, false));
        Assert.Null(await progress.SavePartAsync(Owner, save with { AnswerText = "Forældet" }, true));
        Assert.False(Assert.Single(await progress.GetAnswersAsync(Owner, Exercise)).IsDraft);
        Assert.Single(await db.ExerciseAnswers.ToListAsync());
    }

    [Fact]
    public async Task Only_the_ten_newest_versions_are_retained_per_account_and_part()
    {
        await using var db = CreateDatabase();
        var progress = Exercises(db);
        Assert.NotNull(await progress.SavePartAsync(Other, new(Exercise, 0, "Anden elev", 0), false));
        Assert.NotNull(await progress.SavePartAsync(Owner, new(Exercise, 1, "Anden opgave", 0), false));
        long revision = 0;
        for (var i = 1; i <= 12; i++)
        {
            var version = await progress.SavePartAsync(Owner, new(Exercise, 0, $"Svar {i}", revision), false);
            Assert.NotNull(version);
            revision = version.Revision;
        }

        var versions = await progress.GetPartVersionsAsync(Owner, Exercise, 0);
        Assert.Equal(Enumerable.Range(3, 10).Reverse().Select(i => $"Svar {i}"), versions.Select(v => v.AnswerText));
        Assert.Equal(10, await db.ExerciseAnswers.CountAsync(a => a.UserSub == Owner && a.PartIndex == 0));
        Assert.Equal("Anden elev", Assert.Single(await progress.GetPartVersionsAsync(Other, Exercise, 0)).AnswerText);
        Assert.Equal("Anden opgave", Assert.Single(await progress.GetPartVersionsAsync(Owner, Exercise, 1)).AnswerText);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Oversize_code_is_rejected_without_truncating_or_replacing_existing_work(bool asDraft)
    {
        await using var db = CreateDatabase();
        var progress = Exercises(db);
        var code = new string('x', 16_000);
        var saved = await progress.SavePartAsync(Owner, new(Exercise, 0, code, 0), asDraft);
        Assert.NotNull(saved);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            progress.SavePartAsync(Owner, new(Exercise, 0, "y" + code, saved.Revision), asDraft));
        var unchanged = Assert.Single(await progress.GetAnswersAsync(Owner, Exercise));
        Assert.Equal(code, unchanged.AnswerText);
        Assert.Equal(saved.Revision, unchanged.Revision);
        Assert.Equal(asDraft, unchanged.IsDraft);
        Assert.Equal(asDraft ? 0 : 1, await db.ExerciseAnswers.CountAsync());
    }

    private async Task<LearningBackup> CreateBackupAsync()
    {
        await using var source = CreateDatabase();
        var progress = Exercises(source);
        var first = await progress.SavePartAsync(Owner, new(Exercise, 0, "Svar 1", 0), false);
        Assert.NotNull(first);
        // Keep history ordering independent of clock precision on the test machine.
        (await source.ExerciseAnswers.SingleAsync()).CompletedAt = first.SavedAt.AddMinutes(-1);
        await source.SaveChangesAsync();
        var second = await progress.SavePartAsync(Owner, new(Exercise, 0, "Svar 2", first.Revision), false);
        Assert.NotNull(second);
        Assert.NotNull(await progress.SavePartAsync(Owner, new(Exercise, 0, "Kladde", second.Revision), true));
        await progress.SaveVerificationAsync(Owner, Exercise, 0, true);
        var quiz = new KnowledgeCheckProgressService(source, _questions, Content);
        var answer = _questions.Parse(Content.GetCurriculum(Chapter)!.Body)[0].CorrectIndex;
        Assert.NotNull(await quiz.SaveAnswerAsync(Owner, Chapter, 0, answer));
        await new ReadingProgressService(source).SetReadAsync(Owner, Chapter, true, default);
        return await Data(source).ExportAsync(Owner, default);
    }

    private LearningDataService Data(Gf2LearnDbContext db) => new(db, Content, _questions, _keys);
    private static ExerciseProgressService Exercises(Gf2LearnDbContext db) => new(db, Content, new ExerciseCatalog());

    private static Gf2LearnDbContext CreateDatabase() => new(new DbContextOptionsBuilder<Gf2LearnDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options);

    private static ContentService LoadContent()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "content", "opgaver")))
            root = root.Parent;
        Assert.NotNull(root);
        var app = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { ContentRootPath = root.FullName });
        app.Configuration["ContentPath"] = Path.Combine(root.FullName, "content");
        return new ContentService(app.Environment, app.Configuration);
    }
}
