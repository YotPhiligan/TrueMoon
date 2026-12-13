namespace TrueMoon.Argentis.Localization;

/// <summary>Identifies a message in a UI localization catalog. Names are case-sensitive.</summary>
public readonly record struct UiTextKey
{
    /// <summary>Creates a key with a nonempty name.</summary>
    public UiTextKey(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }

    /// <summary>The catalog name.</summary>
    public string Name { get; }
}
