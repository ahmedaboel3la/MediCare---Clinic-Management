namespace MediCare.Data.Enums;

/// <summary>
/// Approval state of an account. Patients start Active; doctors start Pending
/// until an admin approves them (T27).
/// </summary>
public enum AccountStatus
{
    Pending = 0,
    Active = 1,
    Rejected = 2
}
