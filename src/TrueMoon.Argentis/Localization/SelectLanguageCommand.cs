using TrueMoon.Argentis.Input;

namespace TrueMoon.Argentis.Localization;

internal sealed class SelectLanguageCommand(Element owner, string cultureName) : IUiCommand
{
    public bool CanExecute => owner.AttachedLanguage != null;

    public event Action? CanExecuteChanged
    {
        add => owner.AttachmentChanged += value;
        remove => owner.AttachmentChanged -= value;
    }

    public void Execute() => owner.AttachedLanguage?.Select(cultureName);

    internal Func<bool>? AsShortcut() => CanExecute ? Select : null;

    private bool Select()
    {
        Execute();
        return true;
    }
}
