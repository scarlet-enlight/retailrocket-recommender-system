namespace RetailRocket.Application.DTOs.Response.Shop.Users;

public record UserResponseDto
{
    public string? Username { get; set; }
    public string? Email { get; set; }
    public DateTime CreatedAt { get; set; }
}