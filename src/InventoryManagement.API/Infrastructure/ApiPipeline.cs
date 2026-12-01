using System.Text.Json;
using FluentValidation;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.API.Infrastructure;

/// <summary>Standard API envelope: { success, data } or { success:false, code, message, errors }.</summary>
public record ApiResponse(bool Success, object? Data = null, string? Message = null, string? Code = null, IDictionary<string, string[]>? Errors = null);

public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
{
    public async Task Invoke(HttpContext ctx)
    {
        try { await next(ctx); }
        catch (Exception ex)
        {
            if (ctx.Response.HasStarted) throw;
            var (status, code, message, errors) = ex switch
            {
                AppException a => (a.StatusCode, a.Code, a.Message, a.Errors),
                ValidationException v => (422, "VALIDATION_FAILED", "One or more validation errors occurred.",
                    (IDictionary<string, string[]>?)v.Errors.GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName)).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
                DbUpdateConcurrencyException => (409, "CONCURRENCY_CONFLICT", "The record was modified by another user. Reload and try again.", null),
                DbUpdateException d when d.InnerException?.Message.Contains("duplicate key") == true => (409, "DUPLICATE", "A record with the same unique value already exists.", null),
                DbUpdateException d when d.InnerException?.Message.Contains("foreign key") == true => (409, "IN_USE", "This record is referenced by other data and cannot be changed or deleted.", null),
                UnauthorizedAccessException u => (403, "FORBIDDEN", u.Message, null),
                OperationCanceledException => (499, "CANCELLED", "Request cancelled.", null),
                _ => (500, "SERVER_ERROR", env.IsDevelopment() ? ex.Message : "An unexpected error occurred. Please try again or contact support.", null)
            };
            if (status >= 500) logger.LogError(ex, "Unhandled error on {Path}", ctx.Request.Path);
            else logger.LogInformation("Request {Path} failed: {Code} {Message}", ctx.Request.Path, code, message);
            ctx.Response.StatusCode = status;
            await ctx.Response.WriteAsJsonAsync(new ApiResponse(false, null, message, code, errors), JsonOptions.Default);
        }
    }
}

public static class JsonOptions
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };
}

public class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task Invoke(HttpContext ctx)
    {
        var h = ctx.Response.Headers;
        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "strict-origin-when-cross-origin";
        h["Permissions-Policy"] = "camera=(self), microphone=(), geolocation=()";
        h["Cross-Origin-Opener-Policy"] = "same-origin";
        if (!ctx.Request.Path.StartsWithSegments("/swagger"))
            h["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' data: https://fonts.gstatic.com; script-src 'self'; connect-src 'self' ws: wss:; frame-ancestors 'none'; object-src 'none'; base-uri 'self'";
        return next(ctx);
    }
}

/// <summary>Resolves the tenant from the authenticated principal for every request.</summary>
public class TenantResolutionMiddleware(RequestDelegate next)
{
    public Task Invoke(HttpContext ctx, ITenantContext tenant, ICurrentUser user)
    {
        if (user.IsAuthenticated && user.UserType == UserType.OrganisationUser) tenant.SetOrganisation(user.OrganisationId);
        return next(ctx);
    }
}

/// <summary>Wraps successful object results in the standard envelope.</summary>
public class ApiResponseFilter : IAsyncResultFilter
{
    public Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult { Value: not ApiResponse and not ProblemDetails } obj && (obj.StatusCode is null or < 400))
            context.Result = new ObjectResult(new ApiResponse(true, obj.Value)) { StatusCode = obj.StatusCode ?? 200 };
        else if (context.Result is OkResult or NoContentResult)
            context.Result = new ObjectResult(new ApiResponse(true)) { StatusCode = 200 };
        return next();
    }
}

/// <summary>Runs registered FluentValidation validators for action arguments.</summary>
public class FluentValidationFilter(IServiceProvider sp) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var arg in context.ActionArguments.Values.Where(a => a is not null))
        {
            var validatorType = typeof(IValidator<>).MakeGenericType(arg!.GetType());
            if (sp.GetService(validatorType) is IValidator validator)
            {
                var result = await validator.ValidateAsync(new ValidationContext<object>(arg));
                if (!result.IsValid) throw new ValidationException(result.Errors);
            }
        }
        await next();
    }
}

/// <summary>Declarative permission check: module + action (also enforces subscription state for writes).</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public class PermissionAttribute(string module, PermissionAction action) : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var svc = context.HttpContext.RequestServices.GetRequiredService<PermissionService>();
        await svc.DemandAsync(module, action, context.HttpContext.RequestAborted);
    }
}

public class NotificationHub : Hub { }

public class SubClaimUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirst("sub")?.Value;
}

public class SignalRNotificationPusher(IHubContext<NotificationHub> hub) : INotificationPusher
{
    public Task PushAsync(Guid userId, object payload) => hub.Clients.User(userId.ToString()).SendAsync("notification", payload);
}

public static class QueryBuilder
{
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase) { "search", "page", "pageSize", "sort", "desc", "dateFrom", "dateTo", "format" };

    public static ListQuery FromRequest(HttpRequest req)
    {
        var q = new ListQuery
        {
            Search = req.Query["search"],
            Page = int.TryParse(req.Query["page"], out var p) ? p : 1,
            PageSize = int.TryParse(req.Query["pageSize"], out var ps) ? ps : 20,
            Sort = req.Query["sort"],
            Desc = bool.TryParse(req.Query["desc"], out var d) && d,
            DateFrom = DateTime.TryParse(req.Query["dateFrom"], out var df) ? DateTime.SpecifyKind(df, DateTimeKind.Utc) : null,
            DateTo = DateTime.TryParse(req.Query["dateTo"], out var dt) ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : null,
        };
        foreach (var (k, v) in req.Query)
            if (!Reserved.Contains(k) && !string.IsNullOrWhiteSpace(v)) q.Filters[k] = v.ToString();
        return q;
    }
}
