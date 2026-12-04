namespace Whyland.Web.Common.Sanitization;

/// <summary>Decides whether a request carries values a browser submitted, which is the only case the request sanitizer has to clean.</summary>
internal static class IncomingRequest
{
    /// <summary>True for the methods that carry a submitted body.</summary>
    /// <param name="request">The incoming request.</param>
    /// <returns>True when the method carries a submitted body.</returns>
    public static bool HasUserPayload(HttpRequest request) =>
        HttpMethods.IsPost(request.Method)
        || HttpMethods.IsPut(request.Method)
        || HttpMethods.IsPatch(request.Method);
}
