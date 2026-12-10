using Microsoft.EntityFrameworkCore;
using Zumrah.Api.Data;
using Zumrah.Api.Features.Auth;
using Zumrah.Api.Models;
using Zumrah.Api.Features.Academics.DTOs;

namespace Zumrah.Api.Features.Academics;

public static class GetCollegesEndpoint
{
    public static IEndpointRouteBuilder MapGetCollegesEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/colleges", GetColleges)
            .AllowAnonymous();

        app.MapGet("/api/admin/colleges", GetAdminColleges)
            .RequireAuthorization("Admin");

        app.MapGet("/api/universities/{universityId:guid}/colleges", GetUniversityColleges)
            .AllowAnonymous();

        return app;
    }

    private static Task<IResult> GetColleges(ZumrahDbContext db) =>
        GetUniversityColleges(University.KingSaudId, db);

    private static Task<IResult> GetAdminColleges(ZumrahDbContext db) =>
        ListColleges(db, db.UniversityScope!.Value);

    private static async Task<IResult> GetUniversityColleges(Guid universityId, ZumrahDbContext db)
    {
        if (!await UniversityAccess.IsActiveAsync(db, universityId))
            return Results.NotFound();

        return await ListColleges(db, universityId);
    }

    private static async Task<IResult> ListColleges(ZumrahDbContext db, Guid universityId)
    {
        // Get all colleges and their majors
        var colleges = await db.Colleges.IgnoreQueryFilters()
            .Where(college => college.UniversityId == universityId)
            .Include(c => c.Majors)
            .AsNoTracking()
            .OrderBy(c => c.CollegeName)
            .ToListAsync();

        // Fill the response DTO
        var response = new GetCollegesResponse
        {
            Colleges = colleges.Select(c => new CollegeItemResponse
            {
                CollegeId = c.CollegeId,
                CollegeName = c.CollegeName,

                Majors = c.Majors
                    .OrderBy(m => m.MajorName)
                    .Select(m => new MajorItemResponse
                    {
                        MajorId = m.MajorId,
                        MajorName = m.MajorName
                    })
                    .ToList()
            }).ToList()
        };

        return Results.Ok(response);
    }
}
