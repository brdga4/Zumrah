using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Zumrah.Api.Data;
using Zumrah.Api.Features.Auth;
using Zumrah.Api.Features.Auth.Student.Registration.DTOs;
using Zumrah.Api.Models;
using Zumrah.Api.Features.Universities;
using StudentModel = Zumrah.Api.Models.Student;

namespace Zumrah.Api.Features.Auth.Student.Registration;

public static class RegisterStudentEndpoint
{
    public static IEndpointRouteBuilder MapRegisterStudentEndpoints(
        this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/student/register", Register)
            .AllowAnonymous();

        app.MapPost("/api/auth/student/verify-email", VerifyEmail)
            .AllowAnonymous();

        return app;
    }

    private static async Task<IResult> Register(
        RegisterStudentRequest request,
        ZumrahDbContext db,
        OtpService otpService,
        IPasswordHasher<StudentModel> passwordHasher,
        RegistrationEmailSender sender,
        UniversityManagementService universities,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        CancellationToken cancellation)
    {
        // Name validation
        string? name = request.Name?.Trim();

        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
        {
            return Results.BadRequest(new
            {
                code = "INVALID_NAME",
                message = "Name is required and cannot exceed 100 characters."
            });
        }

        string email = (request.UniversityEmail ?? "").Trim().ToLowerInvariant();

        // The pre-multi-university client only served King Saud University.
        var universityId = request.UniversityId ?? University.KingSaudId;
        if (!await UniversityAccess.IsActiveAsync(db, universityId, cancellation))
            return InvalidRegistration("INVALID_UNIVERSITY", "The selected university is not accepting registrations.");

        var allowPersonal = AllowsPersonalEmail(configuration, environment);
        if (!await universities.IsEmailAllowedAsync(email, universityId, allowPersonal, cancellation))
            return InvalidRegistration("INVALID_EMAIL", "Use an email address for the selected university.");

        if (!await db.Majors.AnyAsync(major => major.MajorId == request.MajorId &&
                major.UniversityId == universityId && (request.CollegeId == null || major.CollegeId == request.CollegeId), cancellation) ||
            (request.UniversityId.HasValue && !request.CollegeId.HasValue))
            return InvalidRegistration("INVALID_MAJOR", "Select a major in the selected college and university.");

        if (string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 8 ||
            request.Password.Length > 100)
        {
            return Results.BadRequest(new
            {
                code = "INVALID_PASSWORD",
                message = "Password must be between 8 and 100 characters."
            });
        }

        DateTime now = DateTime.UtcNow;

        // Checks for existing account
        if (await db.Students.AnyAsync(s => s.UniversityEmail == email))
        {
            return Results.Conflict(new
            {
                code = "EMAIL_ALREADY_REGISTERED",
                message = "This university email is already registered."
            });
        }


        // Checks for pending registrations
        var pendingReg = await db.PendingRegistrations.SingleOrDefaultAsync(p => p.UniversityEmail == email);

        if (pendingReg is not null &&
            now < pendingReg.LastOtpSentAt.AddSeconds(60))
        {
            return Results.Json(new
            {
                code = "OTP_COOLDOWN",
                message = "Please wait 60 seconds before requesting another OTP."
            }, statusCode: 429);
        }

        if (pendingReg is null)
        {
            pendingReg = new PendingRegistration
            {
                PendingRegistrationId = Guid.NewGuid(),
                UniversityId = universityId,
                UniversityEmail = email,
                CreatedAt = now
            };

            db.PendingRegistrations.Add(pendingReg);
        }

        // Generates an OTP
        string otp = otpService.GenerateCode();

        // Replaces all registration information
        pendingReg.Name = name;
        pendingReg.UniversityEmail = email;
        pendingReg.PasswordHash = passwordHasher.HashPassword(new StudentModel(), request.Password);
        pendingReg.MajorId = request.MajorId;
        pendingReg.UniversityId = universityId;

        pendingReg.OtpHash = otpService.HashCode(
            pendingReg.PendingRegistrationId, email, otp);

        pendingReg.OtpExpiresAt = now.AddMinutes(10);
        pendingReg.FailedAttempts = 0;
        pendingReg.LastOtpSentAt = now;

        try
        {
            await db.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(new { code = "REGISTRATION_CHANGED", message = "Try the latest verification code or resend it." });
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 })
        {
            return Results.Conflict(new { code = "REGISTRATION_CHANGED", message = "Try the latest verification code or resend it." });
        }

        if (!await sender.SendAsync(email, otp, cancellation))
        {
            pendingReg.LastOtpSentAt = now.AddSeconds(-60);

            await db.SaveChangesAsync();

            return Results.Json(new
            {
                code = "OTP_SEND_FAILED",
                message = "Failed to send the verification email. Please try again."
            }, statusCode: 503);
        }

        return Results.Accepted(value: new
        {
            message = "Registration pending. Check your university email for the verification code.",
            expiresInSeconds = 600
        });
    }


    private static async Task<IResult> VerifyEmail(
        VerifyEmailRequest request,
        ZumrahDbContext db,
        OtpService otpService,
        JwtTokenService jwtTokenService,
        UniversityManagementService universities,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        CancellationToken cancellation)
    {
        string email = (request.UniversityEmail ?? "").Trim().ToLowerInvariant();

        var pending = await db.PendingRegistrations.SingleOrDefaultAsync(p => p.UniversityEmail == email, cancellation);
        if (pending is null)
            return InvalidRegistration("INVALID_OTP", "Invalid or expired verification code.");

        var university = await universities.FindAsync(pending.UniversityId, true, cancellation);
        if (university is null ||
            !await universities.IsEmailAllowedAsync(email, pending.UniversityId,
                AllowsPersonalEmail(configuration, environment), cancellation))
            return InvalidRegistration("INVALID_UNIVERSITY", "This university or email is no longer eligible.");

        if (pending.FailedAttempts >= 5)
        {
            return Results.Json(new
            {
                code = "TOO_MANY_ATTEMPTS",
                message = "Too many incorrect OTP attempts. Please request a new code."
            }, statusCode: 429);
        }

        // Check OTP expiration
        if (DateTime.UtcNow >= pending.OtpExpiresAt)
        {
            return Results.BadRequest(new
            {
                code = "INVALID_OTP",
                message = "Invalid or expired verification code."
            });
        }

        // Check OTP correctness
        if (!otpService.VerifyCode(
            pending.PendingRegistrationId,
            email,
            request.Otp,
            pending.OtpHash))
        {
            pending.FailedAttempts++;

            try
            {
                await db.SaveChangesAsync(cancellation);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Results.Conflict(new { code = "REGISTRATION_CHANGED", message = "Retry with the latest verification code." });
            }

            return Results.BadRequest(new
            {
                code = "INVALID_OTP",
                message = "Invalid or expired verification code."
            });
        }

        // Gets the student's major, college, and chat room
        var major = await db.Majors
            .Include(m => m.College)
            .Include(m => m.ChatRoom)
            .SingleAsync(m => m.MajorId == pending.MajorId);

        if(major.ChatRoom is null)
        {
            return Results.Json(new
            {
                code = "MAJOR_CHAT_ROOM_MISSING",
                message = "The selected major is not ready for registration. Please try again later."
            }, statusCode: 503);
        }

        // Creates the verified student
        var student = new StudentModel
        {
            StudentId = Guid.NewGuid(),
            UniversityId = university.UniversityId,
            UniversityEmail = pending.UniversityEmail,
            Name = pending.Name,
            PasswordHash = pending.PasswordHash,
            MajorId = pending.MajorId,
            CreatedAt = DateTime.UtcNow
        };

        db.Students.Add(student);
        db.PendingRegistrations.Remove(pending);

        try
        {
            await db.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(new { code = "REGISTRATION_CHANGED", message = "Retry with the latest verification code." });
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 })
        {
            return Results.Conflict(new { code = "EMAIL_ALREADY_REGISTERED", message = "This email is already registered." });
        }

        // Generates JWT
        string token = jwtTokenService.CreateToken(
            student.StudentId, "Student");

        // Fills the response DTO
        var response = new VerifyEmailResponse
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

        return Results.Json(response, statusCode: 201);
    }
    private static bool AllowsPersonalEmail(IConfiguration configuration, IWebHostEnvironment environment) =>
        (environment.IsDevelopment() || environment.IsEnvironment("Demo")) &&
        configuration.GetValue<bool>("Registration:AllowPersonalEmail");

    private static IResult InvalidRegistration(string code, string message) => Results.BadRequest(new { code, message });
}
