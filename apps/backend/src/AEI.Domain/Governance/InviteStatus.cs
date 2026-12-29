namespace AEI.Domain.Governance;

/// <summary>
/// Estados do convite de acesso — porta fiel do InvitationStatus do
/// InfraControl: Pending → Accepted → Activated (definição de password)
/// | Rejected | Expired | Cancelled. Activated é terminal.
/// </summary>
public enum InviteStatus
{
    Pending = 1,
    Accepted = 2,
    Rejected = 3,
    Expired = 4,
    Cancelled = 5,
    Activated = 6,
}
