namespace Zumrah.Api.Models;

public class University
{
    public static readonly Guid KingSaudId = new("e2c29665-7fa8-4cc7-94a8-2c86d5786d68");

    public Guid UniversityId { get; set; }
    public string UniversityName { get; set; } = string.Empty;
    public string UniversityNameEn { get; set; } = string.Empty;
    public string UniversityCode { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ICollection<UniversityEmailDomain> EmailDomains { get; set; } = [];
}

public class UniversityEmailDomain
{
    public string Domain { get; set; } = string.Empty;
    public Guid UniversityId { get; set; }
}

public interface IUniversityOwned
{
    Guid UniversityId { get; set; }
}
