using System.Net;
using System.Text.RegularExpressions;
using RetailRocket.Domain.Entities.Services;

namespace RetailRocket.Application.Services.Mail;

public static class EmailTemplates
{
    private static readonly string ResetHtml = ReadTemplate("password-reset.html");
    private static readonly string ResetText  = ReadTemplate("password-reset.html");
    
    private static string ReadTemplate(string filename)
    {
        var assembly = typeof(EmailTemplates).Assembly;
        var resourceName = assembly.GetManifestResourceNames().Single(n => n.EndsWith(filename, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resourceName);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
    
    private static string Render(string template, Dictionary<string, string> values) =>
        Regex.Replace(template, @"\{\{(\w+)\}\}",
            m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
    
    public static EmailContent PasswordReset(string username, string link, uint minutes)
    {
        var html = Render(ResetHtml, new()
        {
            ["username"] = WebUtility.HtmlEncode(username),
            ["link"]     = WebUtility.HtmlEncode(link),
            ["minutes"]  = minutes.ToString()
        });
        var text = Render(ResetText, new()
            {
                ["username"] = username,
                ["link"]     = link,
                ["minutes"]  = minutes.ToString() 
            });
            return new EmailContent("Reset your RetailRocket password", html, text);
    }

    public static EmailContent Newsletter(string username, string link)
    {
        return new EmailContent("topic", "html", "text");
    }
}