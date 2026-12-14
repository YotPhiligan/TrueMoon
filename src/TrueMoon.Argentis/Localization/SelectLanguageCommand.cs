using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;

namespace TrueMoon.Argentis.Localization;

internal sealed class SelectLanguageCommand(Element? owner, string cultureName) : IMenuSessionCommand
{
    public bool CanExecute => owner?.AttachedLanguage != null;

    public event Action? CanExecuteChanged
    {
        add { if (owner != null) owner.AttachmentChanged += value; }
        remove { if (owner != null) owner.AttachmentChanged -= value; }
    }

    public void Execute() => owner?.AttachedLanguage?.Select(cultureName);

    IUiCommand IMenuSessionCommand.Bind(Element element) => new SelectLanguageCommand(element, cultureName);

    Action? IMenuSessionCommand.Prepare()
    {
        if (owner?.AttachedLanguage is not { } language) return null;
        var root = owner.TreeRoot;
        return () =>
        {
            if (ReferenceEquals(root.AttachedLanguage, language)) language.Select(cultureName);
        };
    }

    internal Func<bool>? AsShortcut() => CanExecute ? Select : null;

    private bool Select()
    {
        Execute();
        return true;
    }
}
