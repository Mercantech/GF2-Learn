using System.Text.Json;
using GF2Learn.Web.Data;
using GF2Learn.Web.Models;
using GF2Learn.Web.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;

namespace GF2Learn.Tests.Services;

public sealed class KnowledgeCheckProgressTests
{
    private const string Slug = "02-variabler-og-datatyper";
    private readonly KnowledgeCheckCatalog _catalog = new();
    private static readonly ContentService Content = LoadContent();

    [Fact]
    public void Quiz_questions_match_the_rendered_options_and_deep_links_in_every_chapter()
    {
        var preprocessor = new ContentPreprocessor(Content);
        var count = 0;
        foreach (var chapter in Content.GetAll().Where(c => c.Section == ContentSectionType.Curriculum))
        {
            var html = preprocessor.Process(chapter.Body, chapter.Slug);
            var questions = _catalog.Parse(chapter.Body);
            for (int i = 0; i < questions.Count; i++)
            {
                var question = questions[i];
                Assert.NotEmpty(question.Text);
                Assert.InRange(question.CorrectIndex, 0, question.Options.Count - 1);
                Assert.Contains($"id=\"quiz-{i + 1}\" data-correct=\"{question.CorrectIndex}\" data-question-index=\"{i}\"", html);
            }
            count += questions.Count;
        }
        Assert.Equal(116, count);
    }

    [Theory]
    [InlineData("unknown", 0, 0)]
    [InlineData(Slug, -1, 0)]
    [InlineData(Slug, 7, 0)]
    [InlineData(Slug, 0, -1)]
    [InlineData(Slug, 0, 99)]
    public async Task Out_of_range_answers_are_never_saved(string slug, int question, int selected)
    {
        await using var db = CreateDatabase();
        var service = new KnowledgeCheckProgressService(db, _catalog, Content);
        Assert.Null(await service.SaveAnswerAsync("a", slug, question, selected));
        Assert.Empty(db.KnowledgeCheckAnswers);
    }

    [Fact]
    public void Missing_selection_does_not_default_to_the_first_option()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SaveKnowledgeCheckAnswerRequest>(
            """{"ContentSlug":"02-variabler-og-datatyper","QuestionIndex":0}"""));
    }

    [Fact]
    public async Task Grading_uses_the_catalog_and_every_users_answers_and_resets_are_isolated()
    {
        await using var db = CreateDatabase();
        var service = new KnowledgeCheckProgressService(db, _catalog, Content);
        var question = _catalog.Parse(Content.GetCurriculum(Slug)!.Body)[0];
        var wrong = (question.CorrectIndex + 1) % question.Options.Count;
        var a = await service.SaveAnswerAsync("a", Slug, 0, question.CorrectIndex);
        var b = await service.SaveAnswerAsync("b", Slug, 0, wrong);
        Assert.NotNull(a);
        Assert.NotNull(b);
        Assert.True(a.IsCorrect);
        Assert.False(b.IsCorrect);
        Assert.Equal(a, Assert.Single(await service.GetAnswersAsync("a", Slug)));
        Assert.Equal(b, Assert.Single(await service.GetAnswersAsync("b", Slug)));
        Assert.Equal(QuizDeleteResult.Conflict, await service.DeleteAnswerAsync("b", Slug, 0, a.Version));
        Assert.Equal(QuizDeleteResult.Deleted, await service.DeleteAnswerAsync("a", Slug, 0, a.Version));
        Assert.Empty(await service.GetAnswersAsync("a", Slug));
        Assert.Equal(b, Assert.Single(await service.GetAnswersAsync("b", Slug)));
    }

    [Fact]
    public async Task Repeated_saves_and_late_deletes_do_not_replace_a_newer_answer()
    {
        await using var db = CreateDatabase();
        var service = new KnowledgeCheckProgressService(db, _catalog, Content);
        var answer = await service.SaveAnswerAsync("student", Slug, 0, 0);
        Assert.NotNull(answer);
        Assert.Equal(answer, await service.SaveAnswerAsync("student", Slug, 0, 0));
        Assert.Equal(answer, await service.SaveAnswerAsync("student", Slug, 0, 1));
        Assert.Single(db.KnowledgeCheckAnswers);
        Assert.Equal(QuizDeleteResult.Deleted, await service.DeleteAnswerAsync("student", Slug, 0, answer.Version));
        Assert.Equal(QuizDeleteResult.Deleted, await service.DeleteAnswerAsync("student", Slug, 0, answer.Version));
        var updated = await service.SaveAnswerAsync("student", Slug, 0, 1);
        Assert.NotNull(updated);
        Assert.NotEqual(answer.Version, updated.Version);
        Assert.Equal(QuizDeleteResult.Conflict, await service.DeleteAnswerAsync("student", Slug, 0, answer.Version));
        Assert.Equal(updated, Assert.Single(await service.GetAnswersAsync("student", Slug)));
    }

    private static Gf2LearnDbContext CreateDatabase() =>
        new(new DbContextOptionsBuilder<Gf2LearnDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static ContentService LoadContent()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "content", "pensum")))
            root = root.Parent;
        Assert.NotNull(root);
        var app = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { ContentRootPath = root.FullName });
        app.Configuration["ContentPath"] = Path.Combine(root.FullName, "content");
        return new ContentService(app.Environment, app.Configuration);
    }
}
