using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Creates styled headers with an owned model and notification queue for each window.</summary>
public sealed class EditorHeaderViewFactory : IFactory<EditorHeaderView, EditorHeaderArguments>
{
    private readonly IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments> _models;
    private readonly IViewStyle<EditorHeaderView> _style;

    /// <summary>Uses a borrowed style and a factory that returns a fresh, caller-owned model.</summary>
    public EditorHeaderViewFactory(IFactory<IEditorHeaderViewModel, EditorHeaderModelArguments> models,
        IViewStyle<EditorHeaderView> style)
    {
        ArgumentNullException.ThrowIfNull(models);
        ArgumentNullException.ThrowIfNull(style);
        _models = models;
        _style = style;
    }

    /// <summary>Creates a detached header and connects its model to the window's notification dispatcher.</summary>
    public EditorHeaderView Create(EditorHeaderArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(arguments.Window);
        IUiRefreshQueue? queue = arguments.Window.CreateRefreshQueue();
        IEditorHeaderViewModel? model = null;
        EditorHeaderView? view = null;
        try
        {
            model = _models.Create(new(arguments.Title, arguments.RequestClose) { Post = queue.Post })
                ?? throw new InvalidOperationException("The header factory must return a model.");
            view = new EditorHeaderView(model);
            view.Own(queue);
            queue = null;
            view.Own(model);
            model = null;
            return ViewCreation.Prepare(view, _style);
        }
        catch (Exception error)
        {
            UiCleanup.Complete(error, () => view?.Dispose(), () => queue?.Dispose(), () => model?.Dispose());
            throw;
        }
    }
}
