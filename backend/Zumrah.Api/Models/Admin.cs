namespace Zumrah.Api.Models;

public class Admin
{
    public Guid AdminId { get; set; }

    public Guid? UniversityId { get; set; }

    public bool IsSuperAdmin { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
