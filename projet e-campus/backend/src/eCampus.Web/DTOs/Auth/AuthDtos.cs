namespace eCampus.Web.DTOs.Auth;

public record LoginRequest(string Email, string MotDePasse, bool SeSouvenir = false);
public record AuthResponse(bool Success, string Message, string? Email = null, string? Role = null);
