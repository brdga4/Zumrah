using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Zumrah.Api.Data;
using Zumrah.Api.Models;

namespace Zumrah.Api.Features.Universities;

public sealed record UniversityResponse(
    Guid UniversityId, string UniversityName, string UniversityNameEn, string UniversityCode,
    string? LogoUrl, bool IsActive, IReadOnlyList<string> EmailDomains)
{
    public static UniversityResponse From(University university) =>
        new(university.UniversityId, university.UniversityName, university.UniversityNameEn,
            university.UniversityCode, university.LogoUrl, university.IsActive,
            university.EmailDomains.Select(domain => domain.Domain).Order().ToArray());
}

public sealed record UniversityRequest(
    string? UniversityName, string? UniversityNameEn, string? UniversityCode,
    string? LogoUrl, bool IsActive, string[]? EmailDomains);

public sealed class UniversityManagementService(ZumrahDbContext db)
{
    public async Task<List<University>> ListAsync(bool activeOnly, CancellationToken cancellation) =>
        await db.Universities.AsNoTracking().Include(university => university.EmailDomains)
            .Where(university => !activeOnly || university.IsActive)
            .OrderBy(university => university.UniversityName)
            .ToListAsync(cancellation);

    public Task<University?> FindAsync(Guid universityId, bool activeOnly, CancellationToken cancellation) =>
        db.Universities.AsNoTracking().Include(university => university.EmailDomains)
            .SingleOrDefaultAsync(university => university.UniversityId == universityId &&
                (!activeOnly || university.IsActive), cancellation);

    public async Task<(University? University, string? Error)> SaveAsync(
        Guid? universityId, UniversityRequest request, CancellationToken cancellation)
    {
        var name = request.UniversityName?.Trim() ?? "";
        var nameEn = request.UniversityNameEn?.Trim() ?? "";
        var code = request.UniversityCode?.Trim().ToUpperInvariant() ?? "";
        var logo = string.IsNullOrWhiteSpace(request.LogoUrl) ? null : request.LogoUrl.Trim();
        var domains = (request.EmailDomains ?? []).Select(domain => domain?.Trim().ToLowerInvariant() ?? "")
            .Distinct(StringComparer.Ordinal).ToArray();

        if (name.Length is < 1 or > 200 || nameEn.Length is < 1 or > 200 ||
            !Regex.IsMatch(code, @"\A[A-Z0-9][A-Z0-9-]{1,29}\z") ||
            domains.Length > 30 || domains.Any(domain => !IsValidDomain(domain)) ||
            (request.IsActive && domains.Length == 0) ||
            (logo is not null && (logo.Length > 500 || !Uri.TryCreate(logo, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo))))
            return (null, "INVALID_UNIVERSITY");

        var university = universityId is Guid id
            ? await db.Universities.Include(item => item.EmailDomains)
                .SingleOrDefaultAsync(item => item.UniversityId == id, cancellation)
            : new University { UniversityId = Guid.NewGuid(), CreatedAt = DateTime.UtcNow };

        if (university is null)
            return (null, "UNIVERSITY_NOT_FOUND");

        if (await db.Universities.AnyAsync(item => item.UniversityId != university.UniversityId &&
                item.UniversityCode == code, cancellation) ||
            await db.UniversityEmailDomains.AnyAsync(item => item.UniversityId != university.UniversityId &&
                domains.Contains(item.Domain), cancellation))
            return (null, "UNIVERSITY_CONFLICT");

        if (universityId is null)
            db.Universities.Add(university);
        else
            university.UpdatedAt = DateTime.UtcNow;

        university.UniversityName = name;
        university.UniversityNameEn = nameEn;
        university.UniversityCode = code;
        university.IsActive = request.IsActive;
        university.LogoUrl = logo;

        foreach (var existing in university.EmailDomains.Where(domain => !domains.Contains(domain.Domain)).ToArray())
        {
            db.UniversityEmailDomains.Remove(existing);
            university.EmailDomains.Remove(existing);
        }

        var currentDomains = university.EmailDomains.Select(domain => domain.Domain).ToHashSet();
        foreach (var domain in domains.Where(domain => !currentDomains.Contains(domain)))
            university.EmailDomains.Add(new UniversityEmailDomain { Domain = domain, UniversityId = university.UniversityId });

        try
        {
            await db.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 })
        {
            return (null, "UNIVERSITY_CONFLICT");
        }

        return (university, null);
    }

    public async Task<bool> IsEmailAllowedAsync(string email, Guid universityId, bool allowPersonal,
        CancellationToken cancellation)
    {
        if (email.Length > 255 || !MailAddress.TryCreate(email, out var address) ||
            !string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase) ||
            !IsValidDomain(address.Host))
            return false;

        var owner = await db.UniversityEmailDomains.Where(domain => domain.Domain == address.Host)
            .Select(domain => (Guid?)domain.UniversityId).SingleOrDefaultAsync(cancellation);

        return owner == universityId || (owner is null && allowPersonal);
    }

    private static bool IsValidDomain(string domain) =>
        Regex.IsMatch(domain, @"\A(?=.{1,253}\z)(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z](?:[a-z0-9-]{0,61}[a-z0-9])?\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
