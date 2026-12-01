using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Common;

/// <summary>Business error translated to an HTTP response by the exception middleware.</summary>
public class AppException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }
    public IDictionary<string, string[]>? Errors { get; }

    public AppException(string message, int statusCode = 400, string code = "BAD_REQUEST", IDictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
        Errors = errors;
    }

    public static AppException NotFound(string what) => new($"{what} was not found.", 404, "NOT_FOUND");
    public static AppException Forbidden(string message = "You do not have permission to perform this action.") => new(message, 403, "FORBIDDEN");
    public static AppException Conflict(string message) => new(message, 409, "CONFLICT");
    public static AppException Validation(string field, string message) =>
        new(message, 422, "VALIDATION_FAILED", new Dictionary<string, string[]> { [field] = new[] { message } });
    public static AppException Validation(IDictionary<string, string[]> errors) =>
        new("One or more validation errors occurred.", 422, "VALIDATION_FAILED", errors);
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}

public class ListQuery
{
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Sort { get; set; }
    public bool Desc { get; set; }
    /// <summary>Exact-match filters keyed by property name (from remaining query string values).</summary>
    public Dictionary<string, string> Filters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }

    public int SafePage => Page < 1 ? 1 : Page;
    public int SafePageSize => PageSize is < 1 ? 20 : Math.Min(PageSize, 5000);
}

public static class QueryExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, ListQuery q, CancellationToken ct = default)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip((q.SafePage - 1) * q.SafePageSize).Take(q.SafePageSize).ToListAsync(ct);
        return new PagedResult<T> { Items = items, Total = total, Page = q.SafePage, PageSize = q.SafePageSize };
    }

    /// <summary>Sort by a property name (validated against the type, so no injection is possible).</summary>
    public static IQueryable<T> SortBy<T>(this IQueryable<T> query, string? property, bool desc, string fallback)
    {
        var prop = FindProperty(typeof(T), property) ?? FindProperty(typeof(T), fallback);
        if (prop is null) return query;
        var p = Expression.Parameter(typeof(T), "e");
        var body = Expression.Property(p, prop);
        var lambda = Expression.Lambda(body, p);
        var method = desc ? "OrderByDescending" : "OrderBy";
        var call = Expression.Call(typeof(Queryable), method, new[] { typeof(T), prop.PropertyType }, query.Expression, Expression.Quote(lambda));
        return query.Provider.CreateQuery<T>(call);
    }

    /// <summary>Case-insensitive contains search over the given string properties.</summary>
    public static IQueryable<T> SearchIn<T>(this IQueryable<T> query, string? term, params string[] properties)
    {
        if (string.IsNullOrWhiteSpace(term) || properties.Length == 0) return query;
        var p = Expression.Parameter(typeof(T), "e");
        var lowered = Expression.Constant(term.Trim().ToLower());
        Expression? body = null;
        var toLower = typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;
        var contains = typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!;
        foreach (var name in properties)
        {
            var prop = FindProperty(typeof(T), name);
            if (prop is null || prop.PropertyType != typeof(string)) continue;
            var member = Expression.Property(p, prop);
            var notNull = Expression.NotEqual(member, Expression.Constant(null, typeof(string)));
            var cond = Expression.AndAlso(notNull, Expression.Call(Expression.Call(member, toLower), contains, lowered));
            body = body is null ? cond : Expression.OrElse(body, cond);
        }
        return body is null ? query : query.Where(Expression.Lambda<Func<T, bool>>(body, p));
    }

    /// <summary>Applies exact-match filters for simple properties (Guid, enum, bool, int, string).</summary>
    public static IQueryable<T> ApplyFilters<T>(this IQueryable<T> query, IDictionary<string, string> filters)
    {
        foreach (var (key, raw) in filters)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var prop = FindProperty(typeof(T), key);
            if (prop is null) continue;
            var target = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            object? value;
            try
            {
                value = target switch
                {
                    _ when target == typeof(Guid) => Guid.Parse(raw),
                    _ when target.IsEnum => Enum.Parse(target, raw, true),
                    _ when target == typeof(bool) => bool.Parse(raw),
                    _ when target == typeof(int) => int.Parse(raw),
                    _ when target == typeof(string) => raw,
                    _ => null
                };
            }
            catch { throw AppException.Validation(key, $"Invalid filter value for {key}."); }
            if (value is null) continue;
            var p = Expression.Parameter(typeof(T), "e");
            var member = Expression.Property(p, prop);
            var constant = Expression.Constant(value, prop.PropertyType);
            var eq = Expression.Equal(member, constant);
            query = query.Where(Expression.Lambda<Func<T, bool>>(eq, p));
        }
        return query;
    }

    public static PropertyInfo? FindProperty(Type type, string? name) =>
        string.IsNullOrWhiteSpace(name) ? null :
        type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
}

public static class Guard
{
    public static void Require(bool condition, string field, string message)
    {
        if (!condition) throw AppException.Validation(field, message);
    }
}
