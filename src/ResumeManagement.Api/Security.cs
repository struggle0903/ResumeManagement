using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ResumeManagement.Application;
using ResumeManagement.Domain;
using ResumeManagement.Infrastructure;

namespace ResumeManagement.Api;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequirePermissionAttribute(string permission) : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var userIdText = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(userIdText, out var userId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var permissions = await db.UserRoles
            .Where(x => x.UserId == userId)
            .SelectMany(x => x.Role!.RolePermissions.Select(rp => rp.Permission!.Code))
            .Distinct()
            .ToListAsync(context.HttpContext.RequestAborted);

        if (!permissions.Contains(permission))
        {
            context.Result = new ForbidResult();
        }
    }
}

public sealed class JwtTokenService(IConfiguration configuration) : ITokenService
{
    public string CreateToken(SysUser user, IReadOnlyCollection<string> roles, IReadOnlyCollection<string> permissions)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new("real_name", user.RealName)
        };
        claims.AddRange(roles.Select(x => new Claim(ClaimTypes.Role, x)));
        claims.AddRange(permissions.Select(x => new Claim("permission", x)));

        var key = configuration["Jwt:Key"] ?? "resume-management-dev-key-change-before-production-2026";
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public sealed class AuditLogFilter(AppDbContext db) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var started = DateTime.UtcNow;
        var executed = await next();
        if (context.HttpContext.Request.Method == HttpMethods.Get)
        {
            return;
        }

        var userIdText = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        long.TryParse(userIdText, out var userId);
        db.OperationLogs.Add(new OperationLog
        {
            UserId = userId == 0 ? null : userId,
            Username = context.HttpContext.User.FindFirstValue(ClaimTypes.Name),
            Module = context.RouteData.Values["controller"]?.ToString()?.ToUpperInvariant() ?? "UNKNOWN",
            Action = context.HttpContext.Request.Method,
            RequestMethod = context.HttpContext.Request.Method,
            RequestUrl = context.HttpContext.Request.Path,
            ResponseCode = executed.HttpContext.Response.StatusCode,
            IpAddress = context.HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = context.HttpContext.Request.Headers.UserAgent.ToString(),
            DurationMs = (int)(DateTime.UtcNow - started).TotalMilliseconds
        });
        await db.SaveChangesAsync(context.HttpContext.RequestAborted);
    }
}

public static class ControllerUserExtensions
{
    public static long? CurrentUserId(this ControllerBase controller)
    {
        return long.TryParse(controller.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }

    public static string? CurrentUsername(this ControllerBase controller)
    {
        return controller.User.FindFirstValue(ClaimTypes.Name);
    }
}
