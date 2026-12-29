using AEI.Domain.Common.Entities;

namespace AEI.Domain.Governance;

/// <summary>
/// Role atribuída a um convite — join entity (padrão InvitationRole do
/// InfraControl): um convite pode conceder várias roles (Admin|Operator|
/// Viewer); a conta criada herda todas.
/// </summary>
public sealed class UserInviteRole : Entity
{
    public Guid UserInviteId { get; private set; }
    public string Role { get; private set; } = "";

    private UserInviteRole() { }

    internal UserInviteRole(Guid userInviteId, string role)
    {
        UserInviteId = userInviteId;
        Role = role;
    }

    public static UserInviteRole Assign(Guid userInviteId, string role)
        => new(userInviteId, role);
}
