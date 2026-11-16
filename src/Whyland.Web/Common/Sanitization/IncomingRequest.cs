namespace Whyland.Web.Common.Sanitization;

/// <summary>
/// Decides whether a request carries values a browser submitted, which is the only case the request
/// sanitizer has to clean (s7.2.2).
/// </summary>
internal static class IncomingRequest
{
    /// <summary>
    /// True for the methods that carry a submitted body. Reads are left alone: their values are not
    /// stored, and a page that loads an existing record must not have that record's markup rewritten
    /// just because someone opened it.
    /// </summary>
    /// <param name="request">The incoming request.</param>
    public static bool HasUserPayload(HttpRequest request) =>
        HttpMethods.IsPost(request.Method)
        || HttpMethods.IsPut(request.Method)
        || HttpMethods.IsPatch(request.Method);
}
