using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Zumrah.Api.Data;
using Zumrah.Api.Features.Auth;
using Zumrah.Api.Models;
using Zumrah.Api.Models.Enums;

namespace Zumrah.Api.Features.Universities;

public static class UniversityEndpoints
{
    public static IEndpointRouteBuilder MapUniversityEndpoints(this IEndpointRouteBuilder app)
    {
        var catalog = app.MapGroup("/api/universities");
        catalog.MapGet("", async (UniversityManagementService service, CancellationToken cancellation) =>
            Results.Ok((await service.ListAsync(true, cancellation)).Select(UniversityResponse.From)))
            .AllowAnonymous();
        catalog.MapGet("/{universityId:guid}", GetUniversity).AllowAnonymous();
        catalog.MapGet("/{universityId:guid}/majors", GetMajors).AllowAnonymous();
        catalog.MapGet("/{universityId:guid}/courses", GetCourses).RequireAuthorization("UniversityMember");

        var admin = app.MapGroup("/api/admin/universities").RequireAuthorization("SuperAdmin");
        admin.MapGet("", async (UniversityManagementService service, CancellationToken cancellation) =>
            Results.Ok((await service.ListAsync(false, cancellation)).Select(UniversityResponse.From)));
        admin.MapPost("", (UniversityRequest request, UniversityManagementService service, CancellationToken cancellation) =>
            SaveUniversity(null, request, service, cancellation));
        admin.MapPut("/{universityId:guid}", (Guid universityId, UniversityRequest request,
            UniversityManagementService service, CancellationToken cancellation) =>
            SaveUniversity(universityId, request, service, cancellation));
        admin.MapGet("/{universityId:guid}/admins", GetAdmins);
        admin.MapPost("/{universityId:guid}/admins", CreateAdmin);
        admin.MapPut("/{universityId:guid}/admins/{adminId:guid}", AssignAdmin);

        app.MapGet("/api/admin/universities/{universityId:guid}/stats", GetStats).RequireAuthorization("Admin");
        return app;
    }

    private static async Task<IResult> GetUniversity(Guid universityId, UniversityManagementService service,
        CancellationToken cancellation)
    {
        var university = await service.FindAsync(universityId, true, cancellation);
        return university is null ? Results.NotFound() : Results.Ok(UniversityResponse.From(university));
    }

    private static async Task<IResult> GetMajors(Guid universityId, ZumrahDbContext db, CancellationToken cancellation)
    {
        if (!await UniversityAccess.IsActiveAsync(db, universityId, cancellation))
            return Results.NotFound();

        var majors = await db.Majors.IgnoreQueryFilters().Where(major => major.UniversityId == universityId)
            .OrderBy(major => major.MajorName)
            .Select(major => new { major.MajorId, major.MajorName, major.CollegeId }).ToListAsync(cancellation);
        return Results.Ok(majors);
    }

    private static async Task<IResult> GetCourses(Guid universityId, HttpContext context, ZumrahDbContext db, CancellationToken cancellation)
    {
        if (db.UniversityScope is Guid scope && scope != universityId)
            return Results.Forbid();

        if (!await UniversityAccess.IsActiveAsync(db, universityId, cancellation))
            return Results.NotFound();

        var query = db.Courses.Where(course => course.UniversityId == universityId);
        if (context.User.IsInRole(UniversityAccess.Student))
        {
            if (!Guid.TryParse(context.User.FindFirst("sub")?.Value, out var studentId))
                return Results.Unauthorized();

            query = query.Where(course => db.MajorCourses.Any(assignment =>
                assignment.CourseId == course.CourseId && db.Students.Any(student =>
                    student.StudentId == studentId && student.MajorId == assignment.MajorId)));
        }

        var courses = await query.OrderBy(course => course.CourseCode)
            .Select(course => new { course.CourseId, course.CourseCode, course.CourseName }).ToListAsync(cancellation);
        return Results.Ok(courses);
    }

    private static async Task<IResult> SaveUniversity(Guid? universityId, UniversityRequest request,
        UniversityManagementService service, CancellationToken cancellation)
    {
        var (university, error) = await service.SaveAsync(universityId, request, cancellation);
        if (university is null)
            return error switch
            {
                "UNIVERSITY_NOT_FOUND" => Results.NotFound(),
                "UNIVERSITY_CONFLICT" => Results.Conflict(new { code = error, message = "The code or email domain is already assigned." }),
                _ => Results.BadRequest(new { code = error, message = "Check the fields, HTTPS logo URL and email domains." })
            };

        var response = UniversityResponse.From(university);
        return universityId is null
            ? Results.Created($"/api/universities/{response.UniversityId}", response)
            : Results.Ok(response);
    }

    private static async Task<IResult> GetStats(Guid universityId, ZumrahDbContext db, CancellationToken cancellation)
    {
        if (db.UniversityScope is Guid scope && scope != universityId)
            return Results.Forbid();
        if (!await db.Universities.AnyAsync(university => university.UniversityId == universityId, cancellation))
            return Results.NotFound();

        return Results.Ok(new
        {
            students = await db.Students.CountAsync(student => student.UniversityId == universityId, cancellation),
            colleges = await db.Colleges.CountAsync(college => college.UniversityId == universityId, cancellation),
            majors = await db.Majors.CountAsync(major => major.UniversityId == universityId, cancellation),
            courses = await db.Courses.CountAsync(course => course.UniversityId == universityId, cancellation),
            pendingFiles = await db.CourseFiles.CountAsync(file => file.UniversityId == universityId && file.Status == FileStatus.PENDING, cancellation),
            pendingReports = await db.Reports.CountAsync(report => report.UniversityId == universityId && report.Status == ReportStatus.PENDING, cancellation)
        });
    }

    private static async Task<IResult> GetAdmins(Guid universityId, ZumrahDbContext db, CancellationToken cancellation)
    {
        var admins = await db.Admins.Where(admin => admin.UniversityId == universityId && !admin.IsSuperAdmin)
            .OrderBy(admin => admin.Username)
            .Select(admin => new { admin.AdminId, admin.Username, admin.Email })
            .ToListAsync(cancellation);
        return Results.Ok(admins);
    }

    private sealed record NewAdminRequest(string? Username, string? Email, string? Password);

    private static async Task<IResult> CreateAdmin(Guid universityId, NewAdminRequest request,
        ZumrahDbContext db, IPasswordHasher<Admin> hasher, CancellationToken cancellation)
    {
        if (!await db.Universities.AnyAsync(university => university.UniversityId == universityId, cancellation))
            return Results.NotFound();

        var username = request.Username?.Trim() ?? "";
        var email = request.Email?.Trim().ToLowerInvariant() ?? "";
        if (username.Length is < 2 or > 100 || username.Contains('@') ||
            email.Length > 255 || !System.Net.Mail.MailAddress.TryCreate(email, out var address) ||
            address.Address != email || request.Password is null || request.Password.Length is < 12 or > 100)
            return Results.BadRequest(new { code = "INVALID_ADMIN", message = "Check username, email and password (12–100 characters)." });

        var admin = new Admin
        {
            AdminId = Guid.NewGuid(), UniversityId = universityId,
            Username = username, Email = email, CreatedAt = DateTime.UtcNow
        };
        admin.PasswordHash = hasher.HashPassword(admin, request.Password);
        db.Admins.Add(admin);
        try
        {
            await db.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 })
        {
            return Results.Conflict(new { code = "ADMIN_EXISTS", message = "Username or email is already registered." });
        }

        return Results.Ok(new { admin.AdminId, admin.Username, admin.Email });
    }

    private static async Task<IResult> AssignAdmin(Guid universityId, Guid adminId, ZumrahDbContext db,
        CancellationToken cancellation)
    {
        if (!await db.Universities.AnyAsync(university => university.UniversityId == universityId, cancellation))
            return Results.NotFound();

        var updated = await db.Admins.Where(admin => admin.AdminId == adminId && !admin.IsSuperAdmin)
            .ExecuteUpdateAsync(setters => setters.SetProperty(admin => admin.UniversityId, universityId), cancellation);
        return updated == 0 ? Results.NotFound() : Results.NoContent();
    }
}
