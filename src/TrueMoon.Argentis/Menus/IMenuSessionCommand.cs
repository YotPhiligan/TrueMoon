using TrueMoon.Argentis.Input;

namespace TrueMoon.Argentis.Menus;

internal interface IMenuSessionCommand : IUiCommand
{
    IUiCommand Bind(Element owner);
    // Capture the current window before the popup disposes the command's owner.
    Action? Prepare();
}
