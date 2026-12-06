using CustomBuilds.Application.Contracts.Pagination;
using System.Linq.Expressions;
using CustomBuilds.Application.DTOs;

namespace CustomBuilds.Application.Contracts.Repositories;

public interface IRepository<T> where T : class
{
    Task<T[]> FilterAsync(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, object?>>[]? includes = null,
        int? take = null, int? skip = null,
        Expression<Func<T, object?>>? orderBy = null,
        bool orderByDescending = false,
        Expression<Func<T, object?>>[]? thenBy = null,
        CancellationToken ct = default);
    Task<LazyResponseDTO<T>> LazyFetchAsync(
        ILazyRequest request,
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, object?>> orderBy,
        Expression<Func<T, object?>>[]? includes = null,
        bool orderByDescending = false,
        Expression<Func<T, object?>>[]? thenBy = null,
        CancellationToken ct = default);
    Task<int> CountAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default);
    Task<T?> Find(
        Guid key,
        CancellationToken ct = default);
    void Add(T entity);
    Task<T?> DeleteAsync(
        Guid key,
        CancellationToken ct = default);
}
