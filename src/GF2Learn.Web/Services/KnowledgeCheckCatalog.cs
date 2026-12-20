using System.Text.RegularExpressions;

namespace GF2Learn.Web.Services;

public sealed record QuizQuestion(
    string Text,
    IReadOnlyList<string> Options,
    int CorrectIndex,
    string Explanation);

public sealed partial class KnowledgeCheckCatalog
{
    [GeneratedRegex(@"^:::(?<name>[a-z-]+)(?:[ \t]+(?<args>[^\r\n]*))?\r?\n(?<body>[\s\S]*?)^:::", RegexOptions.Multiline)]
    private static partial Regex DirectiveRegex();

    public int CountQuestions(string markdown) => Parse(markdown).Count;

    public IReadOnlyList<QuizQuestion> Parse(string markdown)
    {
        var result = new List<QuizQuestion>();
        foreach (Match match in DirectiveRegex().Matches(markdown))
        {
            if (match.Groups["name"].Value.Equals("knowledge-check", StringComparison.OrdinalIgnoreCase))
                result.AddRange(ParseBody(match.Groups["body"].Value));
        }
        return result;
    }

    internal static IReadOnlyList<QuizQuestion> ParseBody(string body)
    {
        var blocks = body.Split("---", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var questions = new List<QuizQuestion>();

        foreach (var block in blocks)
        {
            var lines = block.Split('\n', StringSplitOptions.TrimEntries);
            string? question = null;
            var options = new List<string>();
            int? correct = null;
            var explainLines = new List<string>();
            var inExplanation = false;

            foreach (var line in lines)
            {
                if (line.StartsWith("q:", StringComparison.OrdinalIgnoreCase))
                {
                    question = line[2..].Trim();
                    inExplanation = false;
                }
                else if (line.StartsWith("correct:", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(line["correct:".Length..].Trim(), out var index))
                        correct = index;
                    inExplanation = false;
                }
                else if (line.StartsWith("explain:", StringComparison.OrdinalIgnoreCase))
                {
                    explainLines.Add(line["explain:".Length..].Trim());
                    inExplanation = true;
                }
                else if (inExplanation)
                {
                    explainLines.Add(line);
                }
                else if (line.StartsWith("- "))
                {
                    options.Add(line[2..].Trim());
                }
            }

            if (string.IsNullOrWhiteSpace(question) || options.Count == 0 || correct is null)
                continue;

            if (correct < 0 || correct >= options.Count)
                continue;

            questions.Add(new QuizQuestion(
                question,
                options,
                correct.Value,
                string.Join("\n", explainLines)));
        }

        return questions;
    }
}
