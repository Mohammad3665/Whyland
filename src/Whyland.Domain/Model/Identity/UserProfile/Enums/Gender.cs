namespace Whyland.Domain.Model.Identity.UserProfile.Enums;

/// <summary>Optional gender information collected in the user profile. Only information strictly necessary for business requirements must be collected.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Gender
{
    /// <summary>Male.</summary>
    Male = 0,

    /// <summary>Female.</summary>
    Female = 1
}
