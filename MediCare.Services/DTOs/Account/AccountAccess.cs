namespace MediCare.Services.DTOs.Account;

/// <summary>Whether an account may sign in, and if not, why.</summary>
public enum AccountAccess
{
    Allowed,
    Deactivated,      // ApplicationUser.IsActive = false (admin locked it)
    PendingApproval,  // Doctor.ApprovalStatus = Pending
    Rejected          // Doctor.ApprovalStatus = Rejected
}
