namespace GF2Learn.Web.Client.Models;

public sealed record ExercisePartAnswerDto(
    int PartIndex,
    string? AnswerText,
    DateTimeOffset CompletedAt,
    long Revision = 0,
    bool IsDraft = false);
