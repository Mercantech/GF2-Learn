namespace GF2Learn.Web.Models;

// Deliberately excludes account identifiers, auth data and teacher/admin metadata.
public sealed record LearningBackup(LearningSnapshot Data, string Proof);
public sealed record LearningSnapshot(int Format, DateTimeOffset ExportedAt,
    SavedExercise[] Exercises, SavedQuiz[] Quiz, SavedReading[] Reading);
public sealed record SavedExercise(string Slug, int PartIndex, string Chapter, string Title,
    string? Draft, DateTimeOffset? DraftAt, SavedVersion[] Versions, DateTimeOffset? VerifiedAt);
public sealed record SavedVersion(string Code, DateTimeOffset SavedAt);
public sealed record SavedQuiz(string Slug, int QuestionIndex, string Chapter, string Question,
    int SelectedIndex, string Answer, bool IsCorrect, DateTimeOffset AnsweredAt);
public sealed record SavedReading(string Slug, string Chapter, DateTimeOffset ReadAt);
public sealed record LearningSummary(LearningSnapshot Data, int TotalExercises, int TotalQuestions, int TotalChapters);

public sealed class ImportSummary
{
    public int Versions { get; set; }
    public int Drafts { get; set; }
    public int Approvals { get; set; }
    public int Answers { get; set; }
    public int Readings { get; set; }
    public int Duplicates { get; set; }
    public int Skipped { get; set; }
    public int Additions => Versions + Drafts + Approvals + Answers + Readings;
}
