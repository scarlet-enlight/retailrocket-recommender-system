namespace RetailRocket.Application.Interfaces.Services.Mail;

public interface IMailerService
{
    public Task SendEmailAsync(string to, string subject, string htmlBody, string textBody);
}