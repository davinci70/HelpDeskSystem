namespace HelpDesk.Domain.Entities.Users;

/// <summary>
/// What an account is allowed to do: a customer works with their own tickets, an agent with the
/// queue and the tickets assigned to them, an admin with everything.
/// </summary>
public enum UserRole
{
    Customer = 1,
    Agent = 2,
    Admin = 3
}