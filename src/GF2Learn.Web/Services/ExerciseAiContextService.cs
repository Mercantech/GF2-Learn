using System.Text.RegularExpressions;
using GF2Learn.Web.Models;

namespace GF2Learn.Web.Services;

public sealed class ExerciseAiContextService(ContentService content)
{
    public ExercisePartAiContext? GetPartContext(string contentSlug, int partIndex)
    {
        var item = content.GetExercise(contentSlug);
        return item is null ? null : ParseParts(item.Body).ElementAtOrDefault(partIndex);
    }

    public IReadOnlyList<ExercisePartAiContext> ParseParts(string markdown) =>
        ExercisePageBuilder.Parse(markdown).Select(p => new ExercisePartAiContext(
            p.Index,
            Regex.Replace(p.Task, @"\*\*([^*]+)\*\*", "$1").Replace("`", "").Trim(),
            p.Code,
            p.Solution.Length == 0 ? null : ExercisePageBuilder.ExtractCode(p.Solution))).ToArray();
}
