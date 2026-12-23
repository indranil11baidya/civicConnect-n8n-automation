namespace CivicComplaint.API.Services;

public sealed class JwtSettings
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "CivicComplaint.API";
    public string Audience { get; set; } = "CivicComplaint.UI";
}
