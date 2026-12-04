using Whyland.Shared.Dtos.Identity;

namespace Whyland.Web.Common.Identity;

/// <summary>Builds the ClaimsPrincipal for the auth cookie from a successful login result. Each effective permission becomes one "permissions" claim, exactly what PermissionAuthorizationHandler checks.</summary>
public static class ClaimsPrincipalFactory
{
    /// <summary>Creates an authenticated principal carrying identity + permission claims.</summary>
    /// <param name="user">The login result (id, name, permissions).</param>
    /// <returns>The principal carrying the identity and permission claims.</returns>
    public static ClaimsPrincipal Create(AuthenticatedUserDto user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            // When these keys were read: PermissionClaimRefresh refreshes a live session once this
            // moment goes past its age, so a permission granted later does not need a new sign-in.
            new(CustomClaimTypes.PermissionsCheckedAt,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()),
        };

        // One claim per permission key — read by PermissionAuthorizationHandler.
        claims.AddRange(user.Permissions.Select(p => new Claim(CustomClaimTypes.Permissions, p)));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}
