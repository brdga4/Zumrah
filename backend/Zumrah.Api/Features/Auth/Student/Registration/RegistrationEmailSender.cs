using Resend;

namespace Zumrah.Api.Features.Auth.Student.Registration;

public sealed class RegistrationEmailSender(
    IWebHostEnvironment environment, IConfiguration configuration, IServiceProvider services)
{
    public async Task<bool> SendAsync(string address, string otp, CancellationToken cancellation)
    {
        var body = $"Your Zumrah verification code is {otp}. It expires in 10 minutes.";
        if (!environment.IsProduction())
        {
            var outbox = configuration["Registration:LocalOutbox"];
            if (string.IsNullOrWhiteSpace(outbox) || !Directory.Exists(outbox))
                return false;

            await File.WriteAllTextAsync(Path.Combine(outbox, $"{Guid.NewGuid():N}.txt"),
                $"To: {address}{Environment.NewLine}{body}", cancellation);
            return true;
        }

        var message = new EmailMessage
        {
            From = "Zumrah <verify@zumrah.tech>",
            Subject = "Your Zumrah verification code",
            TextBody = body
        };
        message.To.Add(address);
        return (await services.GetRequiredService<IResend>().EmailSendAsync(message, cancellation)).Success;
    }
}
