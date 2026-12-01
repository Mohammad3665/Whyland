namespace Whyland.Application.Common.Options;

/// <summary>
/// Controls optional development/demo JSON data seeding executed on application startup.
/// </summary>
/// <remarks>
/// Bound from the <c>"DataSeeding"</c> section in configuration (<c>appsettings.json</c>).
/// When <see cref="Enabled"/> is <c>false</c>, startup seeding skips sample business data
/// completely while leaving core system roles, permissions and site settings unaffected.
/// </remarks>
public sealed class DataSeedingOptions
{
    /// <summary>Configuration section key in <c>appsettings.json</c>.</summary>
    public const string SectionName = "DataSeeding";

    /// <summary>
    /// Gets or sets whether full JSON business data seeding runs during database initialization.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the relative (to <c>AppContext.BaseDirectory</c> or content root) or absolute
    /// path of the JSON file holding the sample seed dataset.
    /// </summary>
    public string JsonFilePath { get; set; } = "Persistence/Seeders/Data/seed-data.json";
}
