using System.Security.Cryptography;

namespace Whyland.Infrastructure.Services;

/// <summary>Generates six-digit one-time codes with a cryptographic random source.</summary>
public class CodeGeneratorService : ICodeGeneratorService
{
    /// <inheritdoc/>
    public string Generate()
    {
        return RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();
    }
}
