using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;

namespace ClinicSpace.Api.Email;

public sealed record EmailMessage(string To, string Subject, string Body);

/// <summary>The app only knows this interface. Which sender is used is decided in Program.cs from configuration.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct);
}

public sealed class EmailOptions
{
    /// <summary>"File" (default, needs nothing installed) or "Smtp" (for example the Mailpit container).</summary>
    public string Mode { get; set; } = "File";
    public string From { get; set; } = "clinic-space@example.nhs.uk";
    public string OutputDirectory { get; set; } = "sent-emails";
    public string SmtpHost { get; set; } = "localhost";
    public int SmtpPort { get; set; } = 1025;
}

/// <summary>Writes each email to a text file, so the feature can be shown without a mail server.</summary>
public sealed class FileEmailSender(IOptions<EmailOptions> options, TimeProvider clock, ILogger<FileEmailSender> log) : IEmailSender
{
    public async Task SendAsync(EmailMessage m, CancellationToken ct)
    {
        var o = options.Value;
        Directory.CreateDirectory(o.OutputDirectory);
        // The file name is generated, never built from user input, so there is no path traversal.
        var path = Path.Combine(o.OutputDirectory, $"{clock.GetUtcNow():yyyyMMddTHHmmssfff}-{Guid.NewGuid():N}.txt");
        var text = new StringBuilder()
            .AppendLine($"From: {o.From}").AppendLine($"To: {m.To}").AppendLine($"Subject: {m.Subject}")
            .AppendLine().AppendLine(m.Body).ToString();
        await File.WriteAllTextAsync(path, text, ct);
        log.LogInformation("Email written to {Path}", path);   // the recipient is deliberately not logged (personal data)
    }
}

public sealed class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> log) : IEmailSender
{
    public async Task SendAsync(EmailMessage m, CancellationToken ct)
    {
        var o = options.Value;
        using var client = new SmtpClient(o.SmtpHost, o.SmtpPort);
        // MailMessage rejects CR/LF in headers, which blocks header injection.
        using var msg = new MailMessage(o.From, m.To, m.Subject, m.Body);
        await client.SendMailAsync(msg, ct);
        log.LogInformation("Email sent via SMTP {Host}:{Port}", o.SmtpHost, o.SmtpPort);
    }
}