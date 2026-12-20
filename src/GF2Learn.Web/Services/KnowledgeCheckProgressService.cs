using GF2Learn.Web.Data;
using GF2Learn.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GF2Learn.Web.Services;

public enum QuizDeleteResult { Deleted, Conflict, Invalid }

public interface IKnowledgeCheckProgressService
{
    Task<KnowledgeCheckAnswerDto?> SaveAnswerAsync(
        string userSub,
        string contentSlug,
        int questionIndex,
        int selectedIndex,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeCheckAnswerDto>> GetAnswersAsync(
        string userSub,
        string contentSlug,
        CancellationToken cancellationToken = default);

    Task<QuizDeleteResult> DeleteAnswerAsync(
        string userSub,
        string contentSlug,
        int questionIndex,
        string version,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CurriculumChapterProgress>> GetCurriculumProgressAsync(
        string userSub,
        IReadOnlyList<(string Slug, int TotalQuestions)> chapters,
        CancellationToken cancellationToken = default);
}

public sealed class KnowledgeCheckProgressService(
    Gf2LearnDbContext db,
    KnowledgeCheckCatalog catalog,
    ContentService content) : IKnowledgeCheckProgressService
{
    private IReadOnlyList<QuizQuestion> Questions(string slug) =>
        content.GetCurriculum(slug) is { } chapter ? catalog.Parse(chapter.Body) : [];

    private static string Version(KnowledgeCheckAnswer answer) =>
        FormattableString.Invariant($"{answer.Id}-{answer.AnsweredAt.UtcTicks}");

    private static KnowledgeCheckAnswerDto Describe(KnowledgeCheckAnswer answer, QuizQuestion question) =>
        new(answer.QuestionIndex, answer.SelectedIndex, answer.SelectedIndex == question.CorrectIndex, Version(answer));

    public async Task<KnowledgeCheckAnswerDto?> SaveAnswerAsync(
        string userSub,
        string contentSlug,
        int questionIndex,
        int selectedIndex,
        CancellationToken cancellationToken = default)
    {
        var question = Questions(contentSlug).ElementAtOrDefault(questionIndex);
        if (question is null || selectedIndex < 0 || selectedIndex >= question.Options.Count)
            return null;

        var existing = await db.KnowledgeCheckAnswers
            .FirstOrDefaultAsync(
                a => a.UserSub == userSub
                     && a.ContentSlug == contentSlug
                     && a.QuestionIndex == questionIndex,
                cancellationToken);

        // A retry after a lost response must not overwrite an answer from another tab.
        // Replacing an answer requires explicitly deleting its current version first.
        if (existing is not null && existing.SelectedIndex >= 0 && existing.SelectedIndex < question.Options.Count)
            return Describe(existing, question);

        var answer = existing ?? new KnowledgeCheckAnswer
        {
            UserSub = userSub,
            ContentSlug = contentSlug,
            QuestionIndex = questionIndex
        };
        if (existing is null)
            db.KnowledgeCheckAnswers.Add(answer);

        // PostgreSQL timestamps are stored to the microsecond. The version must survive a round trip.
        var now = DateTimeOffset.UtcNow;
        answer.AnsweredAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
        answer.SelectedIndex = selectedIndex;
        answer.IsCorrect = selectedIndex == question.CorrectIndex;

        await db.SaveChangesAsync(cancellationToken);
        return Describe(answer, question);
    }

    public async Task<IReadOnlyList<KnowledgeCheckAnswerDto>> GetAnswersAsync(
        string userSub,
        string contentSlug,
        CancellationToken cancellationToken = default)
    {
        var questions = Questions(contentSlug);
        if (questions.Count == 0)
            return [];

        var answers = await db.KnowledgeCheckAnswers
            .AsNoTracking()
            .Where(a => a.UserSub == userSub && a.ContentSlug == contentSlug)
            .OrderBy(a => a.QuestionIndex)
            .ToListAsync(cancellationToken);
        return answers
            .Where(a => questions.ElementAtOrDefault(a.QuestionIndex) is { } question
                && a.SelectedIndex >= 0 && a.SelectedIndex < question.Options.Count)
            .Select(a => Describe(a, questions[a.QuestionIndex]))
            .ToList();
    }

    public async Task<QuizDeleteResult> DeleteAnswerAsync(
        string userSub,
        string contentSlug,
        int questionIndex,
        string version,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(version) || Questions(contentSlug).ElementAtOrDefault(questionIndex) is null)
            return QuizDeleteResult.Invalid;

        var answer = await db.KnowledgeCheckAnswers
            .FirstOrDefaultAsync(
                a => a.UserSub == userSub
                     && a.ContentSlug == contentSlug
                     && a.QuestionIndex == questionIndex,
                cancellationToken);

        if (answer is null)
            return QuizDeleteResult.Deleted;
        if (Version(answer) != version)
            return QuizDeleteResult.Conflict;

        db.KnowledgeCheckAnswers.Remove(answer);
        await db.SaveChangesAsync(cancellationToken);
        return QuizDeleteResult.Deleted;
    }

    public async Task<IReadOnlyList<CurriculumChapterProgress>> GetCurriculumProgressAsync(
        string userSub,
        IReadOnlyList<(string Slug, int TotalQuestions)> chapters,
        CancellationToken cancellationToken = default)
    {
        var chaptersWithQuestions = chapters
            .Where(c => c.TotalQuestions > 0)
            .ToList();
        var slugsWithQuestions = chaptersWithQuestions.Select(c => c.Slug).ToList();

        if (slugsWithQuestions.Count == 0)
            return [];

        var totalQuestionsBySlug = chaptersWithQuestions.ToDictionary(
            chapter => chapter.Slug,
            chapter => chapter.TotalQuestions,
            StringComparer.Ordinal);
        var answers = await db.KnowledgeCheckAnswers
            .AsNoTracking()
            .Where(a => a.UserSub == userSub && slugsWithQuestions.Contains(a.ContentSlug))
            .Select(answer => new { answer.ContentSlug, answer.QuestionIndex })
            .ToListAsync(cancellationToken);
        var answeredCounts = answers
            .Where(answer => answer.QuestionIndex >= 0
                             && answer.QuestionIndex < totalQuestionsBySlug[answer.ContentSlug])
            .GroupBy(answer => answer.ContentSlug)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        return chaptersWithQuestions
            .Select(c =>
            {
                var answered = answeredCounts.GetValueOrDefault(c.Slug, 0);
                return new CurriculumChapterProgress(
                    c.Slug,
                    c.TotalQuestions,
                    answered,
                    answered >= c.TotalQuestions);
            })
            .ToList();
    }
}
