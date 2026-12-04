using TrueMoon.Argentis.Views;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Specifies how the editor creates a panel owned by its content tree.</summary>
public sealed class EditorPanelSource<TView> where TView : class, IView
{
    private readonly IFactory<TView>? _factory;

    /// <summary>Creates the panel from the Argentis catalog for the current UI session.</summary>
    public static EditorPanelSource<TView> Registered { get; } = new();

    private EditorPanelSource() { }

    /// <summary>Creates the panel with the specified factory when the editor prepares its content.</summary>
    public EditorPanelSource(IFactory<TView> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    internal UiView<TView> Create(IUiBuildContext<IEditorViewModel> ui) =>
        _factory is { } factory ? ui.AdoptView(factory.Create()!) : ui.View<TView>();
}
