using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Zumrah.Api.Data;
using Zumrah.Api.Features.Auth;
using Zumrah.Api.Features.Auth.Student.Login.DTOs;
using Zumrah.Api.Features.Auth.Student.Registration.DTOs;
using StudentModel = Zumrah.Api.Models.Student;

namespace Zumrah.Api.Features.Auth.Student.Login;

public static class LoginStudentEndpoint
{
    public static IEndpointRouteBuilder MapLoginStudentEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/student/login", Login)
            .AllowAnonymous();

        return app;
    }

    private static async Task<IResult> Login(
        LoginStudentRequest request,
        ZumrahDbContext db,
        IPasswordHasher<StudentModel> passwordHasher,
        JwtTokenService jwtTokenService)
    {
        string email = request.UniversityEmail?.Trim().ToLowerInvariant() ?? "";
        if (email.Length is 0 or > 255 || string.IsNullOrWhiteSpace(request.Password) || request.Password.Length > 100)
            return Results.Json(new { code = "INVALID_CREDENTIALS", message = "Invalid university email or password." }, statusCode: 401);

        // Find student
        var student = await db.Students.SingleOrDefaultAsync(
            s => s.UniversityEmail == email);

        // Check credentials
        if (student is null ||
            passwordHasher.VerifyHashedPassword(
                student,
                student.PasswordHash,
                request.Password) == PasswordVerificationResult.Failed)
        {
            return Results.Json(new
            {
                code = "INVALID_CREDENTIALS",
                message = "Invalid university email or password."
            }, statusCode: 401);
        }

        var university = await db.Universities.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UniversityId == student.UniversityId && item.IsActive);
        if (university is null)
            return Results.Json(new { code = "UNIVERSITY_INACTIVE", message = "Your university is inactive." }, statusCode: 403);

        // Get student's major, college, and chat room
        var major = await db.Majors
            .Include(m => m.College)
            .Include(m => m.ChatRoom)
            .SingleAsync(m => m.MajorId == student.MajorId);

        if (major.ChatRoom is null)
            return Results.Json(new { code = "MAJOR_CHAT_ROOM_MISSING", message = "The selected major is not ready." }, statusCode: 503);

        // Generate JWT
        string token = jwtTokenService.CreateToken(
            student.StudentId, "Student");

        // Fill the response DTO
        var response = new LoginStudentResponse
        {
            AccessToken = token,

            Student = new StudentResponse
            {
                StudentId = student.StudentId,
                Name = student.Name,
                UniversityEmail = student.UniversityEmail,
                University = StudentUniversityResponse.From(university),

                College = new CollegeResponse
                {
                    CollegeId = major.College.CollegeId,
                    CollegeName = major.College.CollegeName
                },

                Major = new MajorResponse
                {
                    MajorId = major.MajorId,
                    MajorName = major.MajorName
                },

                MajorChatRoomId = major.ChatRoom.ChatRoomId
            }
        };

        return Results.Ok(response);
    }
}
