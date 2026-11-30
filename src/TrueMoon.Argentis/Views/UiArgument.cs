namespace TrueMoon.Argentis.Views;

/// <summary>An explicit constructor argument identified by its parameter name.</summary>
public readonly struct UiArgument
{
    private UiArgument(string name, object? value)
    {
        Name = name;
        Value = value;
    }

    /// <summary>The case-sensitive constructor parameter name.</summary>
    public string Name { get; }

    /// <summary>The supplied value, including an explicit null.</summary>
    public object? Value { get; }

    /// <summary>Supplies a value for the named constructor parameter.</summary>
    public static UiArgument Named(string name, object? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new(name, value);
    }
}
