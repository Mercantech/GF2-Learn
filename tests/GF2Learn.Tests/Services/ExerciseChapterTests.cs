using GF2Learn.Web.Client.Services;
using GF2Learn.Web.Models;
using GF2Learn.Web.Services;
using Microsoft.AspNetCore.Builder;

namespace GF2Learn.Tests.Services;

public sealed class ExerciseChapterTests
{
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

    [Fact]
    public void Editor_omits_git_steps_but_keeps_surrounding_notes_and_normal_markdown_unchanged()
    {
        const string source = """
            Afprøv din kode.

            :::git-step
            branch: main
            commit: "feat: opgaver"
            :::

            Sammenlign resultaterne.
            """;
        var preprocessor = new ContentPreprocessor(LoadContent());
        var markdown = new MarkdownService(preprocessor);
        var chapter = new ExercisePageBuilder(preprocessor).Build(source, md => markdown.ToHtml(md), html => html);

        Assert.Contains("Afprøv din kode.", chapter.NotesHtml);
        Assert.Contains("Sammenlign resultaterne.", chapter.NotesHtml);
        Assert.DoesNotContain("Git-trin", chapter.NotesHtml);
        Assert.DoesNotContain("main", chapter.NotesHtml);
        Assert.DoesNotContain("feat: opgaver", chapter.NotesHtml);
        Assert.Contains("Git-trin", markdown.ToHtml(source));
    }

    [Fact]
    public void Published_chapters_keep_each_task_its_editor_feedback_and_Vatson_context_together()
    {
        var content = LoadContent();
        var preprocessor = new ContentPreprocessor(content);
        var builder = new ExercisePageBuilder(preprocessor);
        var markdown = new MarkdownService(preprocessor);
        var highlighter = new MarkdownCodeHighlighter();
        var ai = new ExerciseAiContextService(content);
        var catalog = new ExerciseCatalog();
        var chapters = content.GetAll().Where(c => c.Section == ContentSectionType.Exercises)
            .OrderBy(c => c.Slug, StringComparer.Ordinal).ToList();

        // Existing progress and bookmarks depend on the chapter slug and the zero-based part number.
        Assert.Equal(new[] { 9, 6, 6, 12, 12, 15, 16, 8, 8, 4 },
            chapters.Select(c => catalog.CountParts(c.Body)));
        foreach (var item in chapters)
        {
            var chapter = builder.Build(item.Body, md => markdown.ToHtml(md, item.Slug), highlighter.Apply);
            var contexts = ai.ParseParts(item.Body);
            Assert.Equal(catalog.CountParts(item.Body), chapter.Parts.Count);
            Assert.Equal(chapter.Parts.Count, contexts.Count);
            Assert.Equal(chapter.Parts.Count, chapter.Parts.Select(p => p.Title).Distinct().Count());
            Assert.DoesNotContain(":::", chapter.NotesHtml);
            Assert.DoesNotContain("git-step", chapter.NotesHtml);
            Assert.NotEmpty(item.RelatedPensum);
            Assert.All(item.RelatedPensum, slug => Assert.NotNull(content.GetCurriculum(slug)));
            for (int i = 0; i < chapter.Parts.Count; i++)
            {
                var part = chapter.Parts[i];
                var context = contexts[i];
                Assert.Equal(i, part.PartIndex);
                Assert.Equal(i, context.PartIndex);
                Assert.Equal(part.Code, context.StarterCode);
                Assert.False(string.IsNullOrWhiteSpace(part.Title));
                Assert.False(string.IsNullOrWhiteSpace(part.TaskHtml));
                Assert.False(string.IsNullOrWhiteSpace(part.Tip));
                Assert.False(string.IsNullOrWhiteSpace(part.Test));
                Assert.DoesNotContain("TODO", part.Code);
                Assert.Contains("language-csharp", part.SolutionHtml);
                Assert.False(string.IsNullOrWhiteSpace(context.ReferenceSolutionCode));
                Assert.Equal(PlaygroundSourceBuilder.GetSimulatedStdinLines(part.Code),
                    PlaygroundSourceBuilder.GetSimulatedStdinLines(context.ReferenceSolutionCode));
            }
        }
    }
}
