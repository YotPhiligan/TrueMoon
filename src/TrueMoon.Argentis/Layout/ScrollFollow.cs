namespace TrueMoon.Argentis.Layout;

/// <summary>Edge to follow when the content extent or arranged viewport height changes.</summary>
public enum ScrollFollow
{
    /// <summary>Keep the current offset within the available range.</summary>
    None,
    /// <summary>Show the beginning of the content.</summary>
    Start,
    /// <summary>Show the end of the content.</summary>
    End
}
