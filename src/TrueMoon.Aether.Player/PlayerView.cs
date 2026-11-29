using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Player;

/// <summary>Presentation state shared with the Player view.</summary>
public interface IPlayerViewModel : IViewModel
{
    /// <summary>Gets the configured Player window title.</summary>
    string Title { get; }
}

/// <summary>Player presentation state; independent of controls and renderer.</summary>
/// <param name="title">The configured Player window title.</param>
public sealed class PlayerViewModel(string title) : ViewModel, IPlayerViewModel
{
    /// <inheritdoc />
    public string Title { get; } = title;
}

/// <summary>The Player window's view and its prepared viewport.</summary>
public interface IPlayerView : IView<IPlayerViewModel>
{
    /// <summary>Gets the viewport after content preparation.</summary>
    PlayerCanvas Canvas { get; }
}

/// <summary>Minimal typed Player view; canvas composition is independent from Editor/Tooling.</summary>
public sealed class PlayerView : View<IPlayerViewModel>, IPlayerView, IUiInputObserver
{
    private readonly PlayerInput _input;
    /// <summary>Gets the viewport from the prepared UI tree.</summary>
    /// <exception cref="InvalidOperationException">The viewport has not been prepared or is no longer part of the view.</exception>
    public PlayerCanvas Canvas => Child as PlayerCanvas
        ?? throw new InvalidOperationException("PlayerCanvas is available only after PlayerView content is prepared.");

    /// <summary>Declares the Player viewport; the UI session creates it from the registered factory.</summary>
    /// <param name="model">Borrowed Player view model.</param>
    /// <param name="input">Borrowed input state shared with the viewport and window.</param>
    public PlayerView(IPlayerViewModel model, PlayerInput input)
    {
        _input = input;
        Content(model, static ui => ui.Create<PlayerCanvas>());
    }

    /// <inheritdoc />
    public bool PreviewInput(UiInput input,IInputContext context)
    {
        if(input.Kind==InputKind.FocusLost||input.Kind==InputKind.KeyDown&&input.Key==UiKey.Escape)
        {_input.Release();context.ReleaseCapture(Canvas);return input.Kind!=InputKind.FocusLost;}
        return false;
    }
}

/// <summary>Default viewport and HUD text style, separately replaceable from view composition.</summary>
public sealed class PlayerViewStyle:IViewStyle<PlayerView>
{
    /// <inheritdoc />
    public void Configure(IViewStyleBuilder<PlayerView> styles)
    {styles.Root().Padding(0).Background(theme=>theme.Surface);styles.Part(view=>view.Canvas).Padding(0).Set(UiProperties.CornerRadius,6f);}
}
