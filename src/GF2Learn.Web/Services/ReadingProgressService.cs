using GF2Learn.Web.Data;
using GF2Learn.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GF2Learn.Web.Services;

public interface IReadingProgressService
{
    Task<IReadOnlyList<string>> GetReadSlugsAsync(string userSub, CancellationToken cancellationToken = default);
    Task<DateTimeOffset?> SetReadAsync(string userSub, string slug, bool isRead, CancellationToken cancellationToken);
}

public sealed class ReadingProgressService(Gf2LearnDbContext db) : IReadingProgressService
{
    public async Task<IReadOnlyList<string>> GetReadSlugsAsync(string userSub, CancellationToken cancellationToken = default)
        => await db.CurriculumReads.AsNoTracking().Where(r => r.UserSub == userSub)
            .Select(r => r.ContentSlug).ToListAsync(cancellationToken);

    public async Task<DateTimeOffset?> SetReadAsync(string userSub, string slug, bool isRead, CancellationToken cancellationToken)
    {
        var row = await db.CurriculumReads.FindAsync([userSub, slug], cancellationToken);
        if (isRead && row is null)
        {
            row = new CurriculumRead { UserSub = userSub, ContentSlug = slug, ReadAt = DateTimeOffset.UtcNow };
            db.Add(row);
        }
        else if (!isRead && row is not null)
        {
            db.Remove(row);
        }

        await db.SaveChangesAsync(cancellationToken);
        return isRead ? row?.ReadAt : null;
    }
}
