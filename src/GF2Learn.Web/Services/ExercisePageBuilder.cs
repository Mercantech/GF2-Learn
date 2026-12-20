using System.Text;
using System.Text.RegularExpressions;
using GF2Learn.Web.Client.Models;

namespace GF2Learn.Web.Services;

public sealed partial class ExercisePageBuilder(ContentPreprocessor preprocessor)
{
    [GeneratedRegex(@"^:::(?<name>[a-z-]+)(?:[ \t]+(?<args>[^\r\n]*))?\r?\n(?<body>[\s\S]*?)^:::", RegexOptions.Multiline)]
    private static partial Regex DirectiveRegex();

    [GeneratedRegex(@"^##[ \t]+(.+?)\s*\z", RegexOptions.Multiline)]
    private static partial Regex HeadingRegex();

    internal sealed record Part(int Index, string Title, string Task, string Code, string Solution,
        string Tip, string Test, string ExpectedOutput);

    // Vatson, the editor and saved answers must agree on each zero-based part index.
    internal static IReadOnlyList<Part> Parse(string markdown, StringBuilder? notes = null)
    {
        var parts = new List<Part>();
        var matches = DirectiveRegex().Matches(markdown);
        var end = 0;
        for (var i = 0; i < matches.Count; i++)
        {
            var match = matches[i];
            var before = markdown[end..match.Index].Trim();
            end = match.Index + match.Length;
            bool Is(int n, string kind) => n < matches.Count &&
                matches[n].Groups["name"].Value.Equals(kind, StringComparison.OrdinalIgnoreCase);
            string Body(int n) => matches[n].Groups["body"].Value.Trim();

            if (!Is(i, "exercise") || !Is(i + 1, "code-playground"))
            {
                // Keep surrounding notes. Git instructions belong outside the editor,
                // and the chapter header already links to the related chapters.
                notes?.AppendLine(before);
                if (!Is(i, "related-pensum") && !Is(i, "git-step"))
                    notes?.AppendLine(match.Value);
                continue;
            }

            var heading = HeadingRegex().Match(before);
            var intro = (heading.Success ? before[..heading.Index] : before).Trim();
            if (intro.Length > 0 && intro != "---")
                notes?.AppendLine(intro);

            var task = Body(i);
            var code = ExtractCode(Body(++i));
            var solution = Is(i + 1, "solution") ? Body(++i) : "";
            var feedback = Is(i + 1, "feedback") ? Body(++i).Split('\n', StringSplitOptions.TrimEntries) : [];
            string Field(string key) => feedback.FirstOrDefault(l => l.StartsWith(key + ":", StringComparison.Ordinal))
                ?[(key.Length + 1)..].Trim() ?? "";

            parts.Add(new Part(parts.Count, heading.Groups[1].Value.Trim(), task, code, solution,
                Field("tip"), Field("test"), Field("output").Replace("\\n", "\n")));
            end = matches[i].Index + matches[i].Length;
        }
        notes?.Append(markdown.AsSpan(end));
        return parts;
    }

    public ExerciseChapter Build(string markdown, Func<string, string> renderMarkdown, Func<string, string> highlight)
    {
        var notes = new StringBuilder();
        var parts = Parse(markdown, notes).Select(p => new ExercisePart(
            p.Index, p.Title, renderMarkdown(p.Task), p.Code,
            p.Solution.Length == 0 ? "" : highlight(preprocessor.BuildSolutionHtml(p.Solution)),
            p.Tip, p.Test, p.ExpectedOutput)).ToArray();
        return new ExerciseChapter(parts, renderMarkdown(notes.ToString().Trim()));
    }

    internal static string ExtractCode(string body)
    {
        var code = Regex.Match(body, @"```(?:csharp|cs)?\s*\r?\n([\s\S]*?)\r?\n```", RegexOptions.IgnoreCase);
        return code.Success ? code.Groups[1].Value.Trim() : body.Trim();
    }
}
