using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Zumrah.Api.Data;
using Zumrah.Api.Models;

namespace Zumrah.Api.Features.Auth;

public static class UniversityAccess
{
    public const string Student = "Student";
    public const string UniversityAdmin = "UniversityAdmin";
    public const string SuperAdmin = "SuperAdmin";

    public static async Task ValidateTokenAsync(TokenValidatedContext context)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<ZumrahDbContext>();
        var cancellation = context.HttpContext.RequestAborted;
        if (context.Principal?.Identity is not ClaimsIdentity identity ||
            !Guid.TryParse(identity.FindFirst("sub")?.Value, out var id))
        {
            context.Fail("Invalid account.");
            return;
        }

        string? role = identity.FindFirst("role")?.Value;
        if (role == Student)
        {
            var universityId = await db.Students
                .Where(student => student.StudentId == id)
                .Select(student => (Guid?)student.UniversityId)
                .SingleOrDefaultAsync(cancellation);
            if (universityId is null || !await IsActiveAsync(db, universityId.Value, cancellation))
            {
                context.Fail("Student or university is inactive.");
                return;
            }

            db.UniversityScope = universityId;
            return;
        }

        var admin = role is "Admin" or UniversityAdmin or SuperAdmin
            ? await db.Admins.AsNoTracking().SingleOrDefaultAsync(admin => admin.AdminId == id, cancellation)
            : null;
        if (admin is null || (!admin.IsSuperAdmin && admin.UniversityId is null))
        {
            context.Fail("Invalid administrator.");
            return;
        }

        foreach (var claim in identity.FindAll("role").ToArray())
            identity.RemoveClaim(claim);
        identity.AddClaim(new Claim("role", admin.IsSuperAdmin ? SuperAdmin : UniversityAdmin));
        db.UniversityScope = admin.UniversityId;
    }

    public static async Task ScopeAdminRequestAsync(HttpContext context, RequestDelegate next)
    {
        var path = context.Request.Path;
        if (!path.StartsWithSegments("/api/admin") ||
            path.StartsWithSegments("/api/admin/universities") ||
            !(context.User.IsInRole(SuperAdmin) || context.User.IsInRole(UniversityAdmin)))
        {
            await next(context);
            return;
        }

        var db = context.RequestServices.GetRequiredService<ZumrahDbContext>();
        if (context.Request.Query.TryGetValue("universityId", out var selection))
        {
            if (selection.Count != 1 || !Guid.TryParse(selection[0], out var universityId))
            {
                await Results.BadRequest(new { code = "INVALID_UNIVERSITY", message = "A valid university ID is required." })
                    .ExecuteAsync(context);
                return;
            }

            if (context.User.IsInRole(UniversityAdmin) && db.UniversityScope != universityId)
            {
                await Results.Forbid().ExecuteAsync(context);
                return;
            }

            if (!await db.Universities.AnyAsync(university => university.UniversityId == universityId, context.RequestAborted))
            {
                await Results.NotFound().ExecuteAsync(context);
                return;
            }

            db.UniversityScope = universityId;
        }
        else if (!path.StartsWithSegments("/api/admin/files") && !path.StartsWithSegments("/api/admin/reports"))
        {
            db.UniversityScope ??= University.KingSaudId;
        }

        await next(context);
    }

    public static Task<bool> IsActiveAsync(ZumrahDbContext db, Guid universityId, CancellationToken cancellation = default) =>
        db.Universities.AnyAsync(university => university.UniversityId == universityId && university.IsActive, cancellation);
}
