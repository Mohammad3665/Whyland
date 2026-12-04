namespace Whyland.Application.Common.Interfaces.Localization;

/// <summary>Turns an error code and its arguments into the text a user is shown.</summary>
public interface IErrorLocalizer
{
    /// <summary>Returns a copy of <paramref name="error"/> with <see cref="Error.Description"/> filled in, including the nested errors an aggregated validation failure carries. Never returns the code as the text.</summary>
    /// <param name="error">The failure to describe; its code selects the message.</param>
    /// <returns>The resulting value.</returns>
    Error Localize(Error error);
}
