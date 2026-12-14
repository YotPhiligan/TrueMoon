namespace TrueMoon.Alloy.Runtime;

/// <summary>The catalog key kind associated with a resolution issue.</summary>
public enum UiResourceKind
{
    /// <summary>An icon key.</summary>
    Icon,
    /// <summary>An image key.</summary>
    Image
}

/// <summary>The reason the session used a fallback for a catalog resource.</summary>
public enum UiResourceFailure
{
    /// <summary>The catalog has no eligible definition for the key.</summary>
    Missing,
    /// <summary>The renderer cannot prepare this kind of resource.</summary>
    Unsupported,
    /// <summary>The renderer rejected the registered data.</summary>
    InvalidData
}

/// <summary>A resource resolution issue reported once per key and kind in a session.</summary>
public readonly record struct UiResourceIssue(UiResourceKind Kind, string Key, UiResourceFailure Failure);
