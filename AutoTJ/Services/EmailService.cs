using System.Net;
using System.Net.Mail;
using AutoTJ.Entities;

namespace AutoTJ.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendContactNotificationAsync(ContactMessage message, CancellationToken cancellationToken)
    {
        var smtp = _configuration.GetSection("Smtp");

        var host = smtp["Host"];
        var port = smtp.GetValue<int?>("Port") ?? 587;
        var enableSsl = smtp.GetValue<bool?>("EnableSsl") ?? true;
        var username = smtp["Username"];
        var password = smtp["Password"];
        var fromEmail = smtp["FromEmail"] ?? username;
        var fromName = smtp["FromName"] ?? "AutoTJ";
        var adminEmail = smtp["AdminEmail"];

        if (string.IsNullOrWhiteSpace(host)
            || string.IsNullOrWhiteSpace(username)
            || string.IsNullOrWhiteSpace(password)
            || string.IsNullOrWhiteSpace(fromEmail)
            || string.IsNullOrWhiteSpace(adminEmail))
        {
            throw new InvalidOperationException(
                "SMTP не настроен: заполните Smtp:Host/Username/Password/AdminEmail (пароль — через User Secrets или переменные окружения).");
        }

        using var client = new SmtpClient(host, port)
        {
            Credentials = new NetworkCredential(username, password),
            EnableSsl = enableSsl
        };

        using var mail = new MailMessage
        {
            From = new MailAddress(fromEmail, fromName),
            Subject = $"AutoTJ — новое обращение: {message.Subject}",
            Body =
                $"Имя: {message.Name}\n" +
                $"Email: {message.Email}\n" +
                $"Тема: {message.Subject}\n" +
                $"Дата: {message.SentAt:dd.MM.yyyy HH:mm} UTC\n\n" +
                $"Сообщение:\n{message.Text}",
            IsBodyHtml = false
        };
        mail.To.Add(adminEmail);
        mail.ReplyToList.Add(new MailAddress(message.Email, message.Name));

        await client.SendMailAsync(mail, cancellationToken);
    }
}
