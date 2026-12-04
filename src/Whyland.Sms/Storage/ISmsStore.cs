namespace Whyland.Sms.Storage;

/// <summary>Process-lifetime store for SMS traffic and template definitions. Deliberately not persistent: restarting the simulator clears requests and messages.</summary>
public interface ISmsStore
{
    /// <summary>Records a produced message, evicting the oldest when the cap is reached.</summary>
    /// <param name="message">The message.</param>
    void AddMessage(SmsMessageRecord message);

    /// <summary>Records an inbound API call, evicting the oldest when the cap is reached.</summary>
    /// <param name="request">The request record to store.</param>
    void AddRequest(SmsRequestRecord request);

    /// <summary>Looks up one message by its public id.</summary>
    /// <param name="messageId">The message id.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    SmsMessageRecord? FindMessage(string messageId);

    /// <summary>Looks up one request by its correlation id.</summary>
    /// <param name="requestId">The request id.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    SmsRequestRecord? FindRequest(Guid requestId);

    /// <summary>Newest-first message list, optionally narrowed by recipient, status or template.</summary>
    /// <param name="recipient">The recipient.</param>
    /// <param name="status">The delivery status to filter by.</param>
    /// <param name="templateCode">The template code.</param>
    /// <param name="limit">The limit.</param>
    /// <returns>The stored messages matching the filter.</returns>
    IReadOnlyList<SmsMessageRecord> ListMessages(
        string? recipient = null,
        string? status = null,
        string? templateCode = null,
        int limit = 100);

    /// <summary>Newest-first request list, optionally narrowed by recipient or status.</summary>
    /// <param name="recipient">The recipient.</param>
    /// <param name="status">The status to filter by.</param>
    /// <param name="limit">The limit.</param>
    /// <returns>The stored requests matching the filter.</returns>
    IReadOnlyList<SmsRequestRecord> ListRequests(
        string? recipient = null,
        string? status = null,
        int limit = 100);

    /// <summary>Reads a template by its case-insensitive code.</summary>
    /// <param name="code">The code.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    SmsTemplateRecord? FindTemplate(string code);

    /// <summary>All templates, ordered by code.</summary>
    /// <returns>Every stored template.</returns>
    IReadOnlyList<SmsTemplateRecord> ListTemplates();

    /// <summary>Stores a new template; false when the code is already taken.</summary>
    /// <param name="template">The template.</param>
    /// <returns>True when the template was stored.</returns>
    bool TryAddTemplate(SmsTemplateRecord template);

    /// <summary>Replaces an existing template's editable fields; false when the code is unknown.</summary>
    /// <param name="code">The code.</param>
    /// <param name="updated">The updated.</param>
    /// <returns>True when the template existed and was updated.</returns>
    bool TryUpdateTemplate(string code, SmsTemplateRecord updated);

    /// <summary>Removes a template; false when the code is unknown.</summary>
    /// <param name="code">The code.</param>
    /// <returns>True when the template existed and was removed.</returns>
    bool TryDeleteTemplate(string code);
}
