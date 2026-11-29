using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Argentis;

namespace TrueMoon.ManualTests.KtonVisual;

internal interface IVisualViewModel : IViewModel
{
    string Status { get; set; }
}

internal sealed class VisualViewModel : ViewModel, IVisualViewModel
{
    private string _status = "Paused — press Enter to play";
    public string Status { get => _status; set => SetProperty(ref _status, value); }
}

internal interface IVisualView : IView<IVisualViewModel>
{
    VisualCanvas Canvas { get; }
}

internal sealed class VisualCanvas(Controls controls):Element
{
    private SkiaImageSource? _image;
    private long _version;
    private Size _size;
    internal long Drawn {get;private set;}
    public override bool Focusable=>true;
    internal void Upload(SkiaImageSource image,long version)
    {
        VerifyAccess();_size=image.Size;var old=_image;_image=image;_version=version;Drawn=0;old?.Dispose();Invalidate();
    }
    internal Rect DrawBounds
    {
        get{var scale=Math.Min(Bounds.Width/_size.Width,Bounds.Height/_size.Height);return new(Bounds.X,Bounds.Y,_size.Width*scale,_size.Height*scale);}
    }
    internal void Clear(){VerifyAccess();_image?.Dispose();_image=null;Drawn=0;Invalidate();}
    protected override Size MeasureCore(Size available,ITextLayoutService text)=>new(Math.Min(960,available.Width),540);
    internal IImageSource? Image => _image;
    internal long ImageVersion => _version;
    internal void ReportDrawn(long version) => Drawn = version;
    public override bool HandleInput(UiInput input,IInputContext context)
    {
        if(input.Kind==InputKind.PointerDown){context.Focus(this);return true;}
        return input.Kind switch{InputKind.KeyDown=>controls.Key(input.Key,true),InputKind.KeyUp=>controls.Key(input.Key,false),_=>false};
    }
    public override void OnInputCancelled()=>controls.Release();
    public override void Dispose(){VerifyAccess();_image?.Dispose();_image=null;base.Dispose();}
}

internal sealed class VisualView : View<IVisualViewModel>, IVisualView
{
    public VisualCanvas Canvas { get; }
    internal VStack Stack { get; }

    public VisualView(IVisualViewModel model, Controls controls)
    {
        Canvas = new(controls);
        Stack = new VStack().WithChildren(new Text("Kton physics playground — slope, platform, contacts"),
            new Text("Click image | WASD move | Space jump | Enter play/pause | F step | Home reset | End stop"),
            new Text().BindText(model, static data => data.Status), Canvas);
        DataContext = model;
        SetContent(Stack);
    }
}
internal sealed class VisualStyle:IViewStyle<VisualView>
{
    public void Configure(IViewStyleBuilder<VisualView> style)
    {style.Root().Background(theme=>theme.Surface);style.Part(view=>view.Stack).Padding(12).Spacing(6);}
}
