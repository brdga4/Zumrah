using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Identity;
using Resend;
using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Azure;
using Zumrah.Api.Features.Chat;
using Zumrah.Api.Models;
using Zumrah.Api.Data;
using Zumrah.Api.Features.Auth;
using Zumrah.Api.Features.Auth.Student.Registration;
using Zumrah.Api.Features;
using Zumrah.Api.Features.Students;
using Zumrah.Api.Features.Courses;
using Zumrah.Api.Features.Academics;
using Zumrah.Api.Features.Materials;
using Zumrah.Api.Features.Moderation;
using Zumrah.Api.Features.Universities;


var provisionSuperAdmin = args.Contains(SuperAdminProvisioning.Command, StringComparer.Ordinal);
if (provisionSuperAdmin && args.Length != 1)
    throw new ArgumentException("Run the provisioning command on its own and supply configuration through the environment.");

var builder = WebApplication.CreateBuilder(provisionSuperAdmin ? [] : args);

// Non-production hosts use a separate, loopback-only connection.
var production = builder.Environment.IsProduction();
// SignalR bearer tokens can be in the query string during negotiation.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
var connectionString = builder.Configuration.GetConnectionString(production ? "ProdConnection" : "LocalConnection")
    ?? throw new InvalidOperationException("Database connection string is missing.");

if (!production)
    connectionString = LocalConnection.RequireLoopback(connectionString);

builder.Services.AddDbContext<ZumrahDbContext>(options => options.UseMySQL(connectionString));

if (production)
    builder.Services.AddResend(options =>
    {
        options.ApiToken = builder.Configuration["Resend:ApiKey"]
            ?? throw new InvalidOperationException("Resend API key is missing.");
    });
builder.Services.AddScoped<RegistrationEmailSender>();

// JWT configuration
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? throw new InvalidOperationException(
        "JWT issuer is missing."
    );

var jwtAudience = builder.Configuration["Jwt:Audience"] ?? throw new InvalidOperationException(
        "JWT audience is missing."
    );

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException(
        "JWT signing key is missing."
    );

var jwtKeyBytes = Convert.FromBase64String(jwtKey);

if (jwtKeyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "JWT signing key must contain at least 32 bytes."
    );
}

// JWT authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,

            ValidateAudience = true,
            ValidAudience = jwtAudience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(jwtKeyBytes),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),

            NameClaimType = "sub",
            RoleClaimType = "role"
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = UniversityAccess.ValidateTokenAsync,
            OnMessageReceived = context =>
            {
                var accessToken =
                    context.Request.Query["access_token"].ToString();

                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/chat"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

// Authorization policies
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Student", policy =>
        policy.RequireRole(UniversityAccess.Student))
    .AddPolicy("Admin", policy =>
        policy.RequireRole(UniversityAccess.UniversityAdmin, UniversityAccess.SuperAdmin))
    .AddPolicy("SuperAdmin", policy => policy.RequireRole(UniversityAccess.SuperAdmin))
    .AddPolicy("UniversityMember", policy =>
        policy.RequireRole(UniversityAccess.Student, UniversityAccess.UniversityAdmin, UniversityAccess.SuperAdmin));


// Local hosts call the loopback Azurite emulator only.
if (production)
{
    var storageAccountName = builder.Configuration["BlobStorage:AccountName"]
        ?? throw new InvalidOperationException("Blob storage account name is missing.");
    builder.Services.AddAzureClients(clientBuilder =>
    {
        clientBuilder.AddBlobServiceClient(new Uri($"https://{storageAccountName}.blob.core.windows.net"));
        clientBuilder.UseCredential(new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned));
    });
}
else
{
    // Azurite 3.35 supports this service version. The SDK default targets a newer Azure API.
    var emulatorOptions = new BlobClientOptions(BlobClientOptions.ServiceVersion.V2025_07_05);
    builder.Services.AddSingleton(new BlobServiceClient("UseDevelopmentStorage=true", emulatorOptions));
}

// Cors policies
builder.Services.AddCors(options =>
{
    options.AddPolicy("ZumrahFrontends", policy =>
    {
        policy.WithOrigins(
            // Production custom domains
            "https://zumrah.tech",
            "https://admin.zumrah.tech",

            // Production frontends
            "https://zumrah.tech",
            "https://admin.zumrah.tech",
            "https://zumrah-student.pages.dev",
            "https://zumrah-admin.pages.dev",

            // Local development frontends
            "http://localhost:5173",
            "http://localhost:5174",

            "http://127.0.0.1:5173",
            "http://127.0.0.1:5174"
        )
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
    });
});

// Register services for DI
builder.Services.AddSignalR();

builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<OtpService>();
builder.Services.AddScoped<BlobStorageService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<AdminModerationService>();

builder.Services.AddScoped<IPasswordHasher<Student>, PasswordHasher<Student>>();
builder.Services.AddScoped<IPasswordHasher<Admin>, PasswordHasher<Admin>>();

builder.Services.AddScoped<StudentService>();
builder.Services.AddScoped<AcademicManagementService>();
builder.Services.AddScoped<UniversityManagementService>();
builder.Services.AddScoped<CourseService>();
builder.Services.AddScoped<FileService>();
builder.Services.AddScoped<AdminFileReviewService>();

var app = builder.Build();

if (provisionSuperAdmin)
{
    await SuperAdminProvisioning.RunAsync(app);
    return;
}

app.UseCors("ZumrahFrontends");

app.UseAuthentication();
app.UseAuthorization();
app.Use(UniversityAccess.ScopeAdminRequestAsync);

app.MapAllEndpoints();

app.MapHub<ChatHub>("/hubs/chat", options =>
{
    options.CloseOnAuthenticationExpiration = true;
})
    .RequireAuthorization("Student");

app.Run();
