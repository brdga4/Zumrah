namespace Zumrah.Api.Models;

public class Student : IUniversityOwned
{
    public Guid UniversityId { get; set; }
    public University University { get; set; } = null!;

    public Guid StudentId { get; set; }

    public string UniversityEmail { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public Guid MajorId { get; set; }

    public DateTime CreatedAt { get; set; }

    public Major Major { get; set; } = null!;
}
