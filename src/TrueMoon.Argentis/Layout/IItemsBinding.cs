namespace TrueMoon.Argentis.Layout;

internal interface IItemsBinding : IDisposable
{
    bool BlocksInput => false;
    void Refresh();
}
