namespace GF2Learn.Web.Models;

public sealed class CurriculumRead
{
    public required string UserSub { get; set; }
    public required string ContentSlug { get; set; }
    public DateTimeOffset ReadAt { get; set; }
}

// The revision survives a manual save. Null means no draft, "" means an intentionally blank editor.
public sealed class ExerciseWorkspace
{
    public required string UserSub { get; set; }
    public required string ContentSlug { get; set; }
    public int PartIndex { get; set; }
    public long Revision { get; set; }
    public string? Draft { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
