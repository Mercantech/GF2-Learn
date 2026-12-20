using System.Text.Json.Serialization;

namespace GF2Learn.Web.Models;

public sealed record SaveKnowledgeCheckAnswerRequest(
    [property: JsonRequired] string ContentSlug,
    [property: JsonRequired] int QuestionIndex,
    [property: JsonRequired] int SelectedIndex);

public sealed record KnowledgeCheckAnswerDto(
    int QuestionIndex,
    int SelectedIndex,
    bool IsCorrect,
    string Version);

public sealed record CurriculumChapterProgress(
    string ContentSlug,
    int TotalQuestions,
    int AnsweredQuestions,
    bool IsComplete);
