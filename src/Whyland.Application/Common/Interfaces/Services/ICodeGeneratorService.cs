namespace Whyland.Application.Common.Interfaces.Services;

/// <summary>Defines a service for generating secure email verification codes.</summary>
public interface ICodeGeneratorService
{
    /// <summary>Generates a secure alphanumeric verification code for email-based authentication.</summary>
    /// <returns>
    /// A cryptographically secure string containing the generated verification code.
    /// </returns>
    string Generate();
}
