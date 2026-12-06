using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Infrastructure.ExtensionMethods;

public static class QueryablePagingExtensions
{
    public static async Task<LazyResponseDTO<T>> ReadPageAsync<T>(
        this IQueryable<T> ordered,
        ILazyRequest page,
        CancellationToken ct = default)
    {
        var rows = page.Taken == 0 ? ordered : ordered.Skip(page.Taken);
        if (page.SectionSize == 0)
        {
            var all = await rows.ToArrayAsync(ct);
            var count = all.Length == 0 && page.Taken > 0 ? await ordered.CountAsync(ct) : page.Taken + all.Length;
            return new(count, all);
        }

        var section = await rows.Take(page.SectionSize)
            .Select(item => new { Item = item, Total = ordered.Count() })
            .ToArrayAsync(ct);

        if (section.Length > 0)
            return new(section[0].Total, section.Select(row => row.Item).ToArray());

        // An offset beyond the end has no result row to carry the count.
        return new(page.Taken == 0 ? 0 : await ordered.CountAsync(ct), []);
    }
}
