namespace GF2Learn.Web.Client.Models;

public sealed record ExerciseChapter(IReadOnlyList<ExercisePart> Parts, string NotesHtml);

public sealed record ExercisePart(
    int PartIndex,
    string Title,
    string TaskHtml,
    string Code,
    string SolutionHtml,
    string Tip,
    string Test,
    string ExpectedOutput);
