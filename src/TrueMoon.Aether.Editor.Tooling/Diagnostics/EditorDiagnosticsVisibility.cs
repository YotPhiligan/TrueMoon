using TrueMoon.Aether.Editor.UI.Diagnostics;
using TrueMoon.Argentis.Bindings;

namespace TrueMoon.Aether.Editor.Tooling.Diagnostics;

internal sealed class EditorDiagnosticsVisibility : Bindable, IEditorDiagnosticsVisibility
{
    private bool _isOpen;

    public bool IsOpen
    {
        get => _isOpen;
        set => SetProperty(ref _isOpen, value);
    }

    public void Toggle() => IsOpen = !IsOpen;
}
