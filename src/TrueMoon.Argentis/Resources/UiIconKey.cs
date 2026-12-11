namespace TrueMoon.Argentis.Resources;

/// <summary>Identifies an icon in a UI resource catalog. Names are case-sensitive.</summary>
public readonly record struct UiIconKey
{
    /// <summary>Creates a key with a nonempty name.</summary>
    public UiIconKey(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }

    /// <summary>The catalog name.</summary>
    public string Name { get; }
}
