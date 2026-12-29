using AEI.Application.Identity.Ports;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Auth;

/// <summary>
/// Adapter de logging do sender de e-mail (mesmo estágio do InfraControl:
/// "adaptador de logging hoje; provider real troca sem tocar Application").
/// O link de aceite do convite fica no log até haver SMTP configurado.
/// </summary>
public sealed class LoggingIdentityEmailSender(ILogger<LoggingIdentityEmailSender> logger)
    : IIdentityEmailSender
{
    public Task SendInvitationAsync(string email, string acceptUrl, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Invitation email to {Email}: {AcceptUrl} (logging adapter — SMTP pendente)",
            email, acceptUrl);
        return Task.CompletedTask;
    }
}
