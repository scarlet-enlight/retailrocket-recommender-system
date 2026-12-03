namespace RetailRocket.Application.DTOs.Request.Shop.Users;

public record ConfirmPasswordResetDto
{
    public string Token { get; set; }
    public string NewPassword { get; set; }
    public string RepeatPassword { get; set; }
}