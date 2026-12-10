namespace Zumrah.Api.Models;

public class College : IUniversityOwned
{
    public Guid UniversityId { get; set; }

    public Guid CollegeId { get; set; }

    public ICollection<Major> Majors { get; set; } = [];

    public string CollegeName { get; set; } = string.Empty;

    public Guid? CreatedByAdminId { get; set; }

    public Guid? UpdatedByAdminId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
