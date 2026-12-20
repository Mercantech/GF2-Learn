namespace GF2Learn.Web.Services;

public static class ExerciseCategoryCatalog
{
    public sealed record CategoryDef(string Key, string Title, string Icon, int Order);

    public static readonly IReadOnlyList<CategoryDef> All =
    [
        new("grundlaeg", "Grundlæggende", "code-xml", 1),
        new("logik", "Logik og løkker", "git-branch", 2),
        new("samlinger", "Samlinger", "list", 3),
        new("oop", "Metoder og OOP", "folder", 4),
        new("fejl", "Fejlhåndtering", "file-search", 5),
        new("strings", "Tekststrenge", "code-xml", 6),
        new("projekter", "Miniprojekter", "folder", 7),
    ];

    public static string? GetTitle(string? key) =>
        All.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase))?.Title;
}
