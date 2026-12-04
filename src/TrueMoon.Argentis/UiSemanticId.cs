using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace TrueMoon.Argentis;

/// <summary>Creates stable semantic addresses from an application prefix and a data key.</summary>
public static class UiSemanticId
{
    private const int MaximumLength = 128;
    private const string EncodedSeparator = "-encoded.";

    /// <summary>Returns a readable address when possible, or a SHA-256 address for an oversized or non-ASCII key.</summary>
    /// <param name="prefix">A stable prefix made from ASCII letters, digits, dots, underscores or hyphens.</param>
    /// <param name="key">The application's stable data key.</param>
    /// <exception cref="ArgumentException">The prefix is invalid or too long for the resulting address.</exception>
    public static string Create(string prefix, string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(prefix);
        ArgumentNullException.ThrowIfNull(key);
        if (!IsValid(prefix))
            throw new ArgumentException("The prefix must be a valid semantic ID.", nameof(prefix));

        if (key.Length <= MaximumLength - prefix.Length - 1 && HasIdCharacters(key))
            return prefix + "." + key;

        if (prefix.Length > MaximumLength - EncodedSeparator.Length - 2 * SHA256.HashSizeInBytes)
            throw new ArgumentException("The prefix is too long for an encoded semantic address.", nameof(prefix));

        // Hash the UTF-16 code-unit bytes, preserving the original editor address format.
        var hash = SHA256.HashData(MemoryMarshal.AsBytes(key.AsSpan()));
        return prefix + EncodedSeparator + Convert.ToHexString(hash);
    }

    internal static bool IsValid(string value) => value.Length is > 0 and <= MaximumLength && HasIdCharacters(value);

    private static bool HasIdCharacters(string value) =>
        value.All(static character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '_');
}
