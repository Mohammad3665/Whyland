namespace Whyland.Web.Common.Identity.Constants;

/// <summary>Defines custom claim types used throughout the application for authentication and authorization purposes.</summary>
public static class CustomClaimTypes
{
    /// <summary>Claim type that holds a single permission key granted to the user.</summary>
    public const string Permissions = "permissions";

    /// <summary>Claim holding the UTC moment, in Unix seconds, when the permission claims above were read from the database.</summary>
    public const string PermissionsCheckedAt = "permissionsCheckedAt";
}
