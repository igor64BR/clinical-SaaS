namespace Clinical.Identity.Contracts;

/// <summary>Team role of a user in one unit. Patient and super admin are not team roles.</summary>
public enum TeamRole
{
    Secretary,
    Clinician,
    Admin,
}
