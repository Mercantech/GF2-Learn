using GF2Learn.Web.Data;
using GF2Learn.Web.Models;
using Microsoft.AspNetCore.Antiforgery;

namespace GF2Learn.Web.Services;

public static class ProgressEndpoints
{
    // A previous tab can outlive a logout and the next user's login. Validate the page's
    // identity-bound token on reads too, so such a tab cannot load the next user's answers.
    public static async ValueTask<object?> ValidatePage(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        http.Response.Headers.CacheControl = "private, no-store";
        if (UserIdentity.GetSubject(http.User) is null)
            return Results.Unauthorized();
        var antiforgery = http.RequestServices.GetRequiredService<IAntiforgery>();
        try
        {
            await antiforgery.ValidateRequestAsync(http);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.BadRequest(new { detail = "Siden er udløbet. Genindlæs og prøv igen." });
        }
        return await next(context);
    }

    public static async ValueTask<object?> SerializeWrites(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (HttpMethods.IsGet(http.Request.Method))
            return await next(context);
        var db = http.RequestServices.GetRequiredService<Gf2LearnDbContext>();
        var ct = http.RequestAborted;
        var sub = UserIdentity.GetSubject(http.User)!;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.LockProgressAsync(sub, ct);
        var result = await next(context);
        if (result is not IStatusCodeHttpResult { StatusCode: >= 400 })
            await tx.CommitAsync(ct);
        return result;
    }

    public static void MapBackups(this RouteGroupBuilder group)
    {
        group.MapGet("/mine", async (HttpContext http, LearningDataService data, CancellationToken ct) =>
            Results.Ok(await data.ReadAsync(UserIdentity.GetSubject(http.User)!, ct)));

        group.MapGet("/export", async (HttpContext http, LearningDataService data, CancellationToken ct) =>
        {
            var archive = await data.ExportAsync(UserIdentity.GetSubject(http.User)!, ct);
            http.Response.Headers.ContentDisposition = $"attachment; filename=gf2-learn-{DateTime.UtcNow:yyyy-MM-dd}.json";
            return Results.Ok(archive);
        });

        group.MapPost("/import/preview", (LearningBackup backup, HttpContext http, LearningDataService data,
            CancellationToken ct) => ImportAsync(backup, http, data, false, ct));
        group.MapPost("/import/confirm", (LearningBackup backup, HttpContext http, LearningDataService data,
            CancellationToken ct) => ImportAsync(backup, http, data, true, ct));
    }

    private static async Task<IResult> ImportAsync(LearningBackup backup, HttpContext http,
        LearningDataService service, bool confirm, CancellationToken ct)
    {
        var ticket = confirm ? http.Request.Headers["X-Import-Preview"].ToString() : null;
        if (confirm && string.IsNullOrWhiteSpace(ticket))
            return Results.BadRequest();
        try
        {
            var result = await service.ImportAsync(UserIdentity.GetSubject(http.User)!, backup, ticket, ct);
            return result is null ? Results.Conflict() : Results.Ok(result);
        }
        catch (InvalidDataException ex)
        {
            return Results.BadRequest(new { detail = ex.Message });
        }
    }

    public sealed record ReadingRequest(string ContentSlug, bool? IsRead);

    public static void MapLearningWrites(this RouteGroupBuilder group)
    {
        group.MapPost("/reading", async (ReadingRequest request, HttpContext http, ContentService content,
            IReadingProgressService service, CancellationToken ct) =>
        {
            if (request.IsRead is not bool read || content.GetCurriculum(request.ContentSlug) is null)
                return Results.BadRequest();
            var stamp = await service.SetReadAsync(UserIdentity.GetSubject(http.User)!, request.ContentSlug, read, ct);
            return Results.Ok(new { isRead = read, readAt = stamp });
        });

        group.MapPost("/exercise", (SaveExercisePartRequest request, HttpContext http,
            IExerciseProgressService service, IAppUserService users, CancellationToken ct) =>
            SaveAsync(request, http, service, users, false, ct));
        group.MapPost("/exercise/draft", (SaveExercisePartRequest request, HttpContext http,
            IExerciseProgressService service, IAppUserService users, CancellationToken ct) =>
            SaveAsync(request, http, service, users, true, ct));
    }

    private static async Task<IResult> SaveAsync(SaveExercisePartRequest request, HttpContext http,
        IExerciseProgressService service, IAppUserService users, bool draft, CancellationToken ct)
    {
        var sub = UserIdentity.GetSubject(http.User)!;
        if (!request.Revision.HasValue)
            return Results.BadRequest(new { detail = "Genindlæs siden, før du gemmer." });
        ExercisePartVersionDto? saved;
        try
        {
            saved = await service.SavePartAsync(sub, request, draft, ct);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { detail = ex.Message });
        }
        if (saved is null)
            return Results.Conflict(new { detail = "Der er gemt en nyere udgave i en anden fane." });
        if (!draft)
            await users.TouchActivityAsync(sub, DateTimeOffset.UtcNow, ct);
        return Results.Ok(saved);
    }
}
