using MailKit;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using RetailRocket.Application.Interfaces.Services.Mail;
using SmtpClient = MailKit.Net.Smtp.SmtpClient;
using RetailRocket.Domain.Exceptions;

namespace RetailRocket.Application.Services.Mail;

public class MailerService : IMailerService
{
    private readonly SmtpSettings _settings;
    private readonly ILogger<MailerService> _logger;

    public MailerService(IOptions<SmtpSettings> settings, ILogger<MailerService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }
    

    public async Task SendEmailAsync(string to, string subject, string htmlBody, string textBody)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;

            var builder = new BodyBuilder();
            
            builder.TextBody = textBody;
            builder.HtmlBody = htmlBody;
            
            message.Body = builder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                await client.ConnectAsync(_settings.Server, _settings.Port, _settings.Security);
                if (!string.IsNullOrEmpty(_settings.Username))
                    await client.AuthenticateAsync(_settings.Username, _settings.Password);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SMTP send failed: {Type}", ex.GetType().Name);
            throw new EmailDeliveryException("SMTP server is down. Please wait until the problem's been fixed.");
        }
    }
}