namespace TrueMoon.Argentis.Bindings;

/// <summary>Coalesces pending refreshes on the UI thread across attachments of its owner.</summary>
public interface IUiRefreshQueue : IDisposable
{
    /// <summary>Posts a refresh from any thread, replacing any still-pending refresh.</summary>
    /// <remarks>Detached owners retain the refresh until the next attachment. Disposal drops pending refreshes.</remarks>
    void Post(Action refresh);
}
