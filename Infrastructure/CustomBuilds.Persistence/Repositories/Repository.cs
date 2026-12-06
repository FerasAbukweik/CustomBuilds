using CustomBuilds.Infrastructure.ExtensionMethods;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Contracts.Repositories;
using System.Linq.Expressions;
using CustomBuilds.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Repositories;

public abstract class Repository<T>(ApplicationDbContext db) : IRepository<T> where T : class
{
    protected ApplicationDbContext Context { get; } = db;
    private DbSet<T> Entities => Context.Set<T>();

    protected IQueryable<T> Filter(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, object?>>[]? includes = null,
        int? take = null, int? skip = null,
        Expression<Func<T, object?>>? orderBy = null,
        bool orderByDescending = false,
        Expression<Func<T, object?>>[]? thenBy = null)
    {
        var query = Entities.IgnoreAutoIncludes().AsNoTracking().Where(predicate);

        foreach (var include in includes ?? [])
        {
            query = query.Include(include);
        }

        if (orderBy is not null)
        {
            var ordered = orderByDescending ? query.OrderByDescending(orderBy) : query.OrderBy(orderBy);

            foreach (var key in thenBy ?? [])
            {
                ordered = ordered.ThenBy(key);
            }

            query = ordered;
        }

        if (skip is { } offset)
        {
            query = query.Skip(offset);
        }

        return take is { } limit ? query.Take(limit) : query;
    }

    public Task<T[]> FilterAsync(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, object?>>[]? includes = null,
        int? take = null, int? skip = null,
        Expression<Func<T, object?>>? orderBy = null,
        bool orderByDescending = false,
        Expression<Func<T, object?>>[]? thenBy = null,
        CancellationToken ct = default)
    {
        return Filter(predicate, includes, take, skip, orderBy, orderByDescending, thenBy).ToArrayAsync(ct);
    }

    public Task<LazyResponseDTO<T>> LazyFetchAsync(
        ILazyRequest request,
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, object?>> orderBy,
        Expression<Func<T, object?>>[]? includes = null,
        bool orderByDescending = false,
        Expression<Func<T, object?>>[]? thenBy = null,
        CancellationToken ct = default)
    {
        return Filter(predicate, includes, orderBy: orderBy, orderByDescending: orderByDescending, thenBy: thenBy)
            .ReadPageAsync(request, ct);
    }

    public Task<int> CountAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default)
    {
        return Filter(predicate).CountAsync(ct);
    }

    public virtual async Task<T?> Find(
        Guid key,
        CancellationToken ct = default)
    {
        return await Entities.FindAsync([key], ct);
    }

    public void Add(T entity)
    {
        Entities.Add(entity);
    }

    public async Task<T?> DeleteAsync(
        Guid key,
        CancellationToken ct = default)
    {
        var found = await Find(key, ct);
        if (found is null)
        {
            return null;
        }

        Entities.Remove(found);
        return found;
    }
}
