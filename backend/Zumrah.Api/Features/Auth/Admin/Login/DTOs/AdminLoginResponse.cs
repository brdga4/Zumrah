namespace Zumrah.Api.Features.Auth.Admin.Login.DTOs;

public class AdminLoginResponse
{
    public string AccessToken { get; set; } = string.Empty;

    public AdminResponse Admin { get; set; } = new();
}

public class AdminResponse
{
    public Guid AdminId { get; set; }

    public Guid? UniversityId { get; set; }
    public Guid DefaultUniversityId { get; set; }
    public bool IsSuperAdmin { get; set; }
    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}
