namespace GF2Learn.Web.Models;

public sealed record SaveExercisePartRequest(
    string ContentSlug,
    int PartIndex,
    string? AnswerText,
    long? Revision);

public sealed record ExercisePartAnswerDto(
    int PartIndex,
    string? AnswerText,
    DateTimeOffset CompletedAt,
    long Revision = 0,
    bool IsDraft = false);

public sealed record ExercisePartVersionDto(
    long Id,
    string? AnswerText,
    DateTimeOffset SavedAt,
    long Revision = 0,
    bool IsDraft = false);

public sealed record ExercisePartVerificationDto(
    int PartIndex,
    bool IsSolved,
    DateTimeOffset VerifiedAt);

public sealed record ExerciseChapterProgress(
    string ContentSlug,
    int TotalParts,
    int CompletedParts,
    bool IsComplete);
