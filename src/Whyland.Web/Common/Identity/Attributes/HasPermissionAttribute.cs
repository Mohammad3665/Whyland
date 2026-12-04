namespace Whyland.Web.Common.Identity.Attributes;

/// <summary>Authorizes users based on specific permission requirements.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public class HasPermissionAttribute : AuthorizeAttribute
{
    /// <summary>Creates the attribute and authorizes with the dynamic policy matching the given permission key.</summary>
    /// <param name="permission">The permission key required to access the decorated member.</param>
    /// <returns>The resulting value.</returns>
    public HasPermissionAttribute(string permission) : base(policy: permission)
    {
    }
}
