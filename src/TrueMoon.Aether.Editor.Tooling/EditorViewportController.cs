using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Views;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Preview;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Preview;
using TrueMoon.Aether.Tooling.Documents;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.Tooling;

/// <summary>Viewport-owned camera and input controller. Borrows App data and preview services.</summary>
public sealed partial class EditorViewportController : TrueMoon.Aether.Editor.UI.IEditorViewportController
{
    private readonly IEditorView _view;
    private readonly Element _element;
    private readonly EditorViewportState _state;
    private readonly EditorWorkspace _workspace;
    private readonly EditorDocumentCommands _documents;
    private readonly EditorSceneEditing? _editing;
    private readonly EditorPreview _coordinator;
    private readonly ScenePreview _preview;
    private IUiViewportGeometry? _geometry;
    private Element? _outerRoot;
    private IInputContext? _capture;
    private PreviewPresentedView? _start;
    private PreviewCamera? _original;
    private UiViewport _viewport;
    private ulong _selection;
    private float _x,_y;
    private Gesture _gesture;
    private bool _disposed;
    private enum Gesture { None, Click, Orbit, Pan, Translate }
    /// <summary>Creates a caller-owned controller through the registered factory, on the UI owner.</summary>
    /// <param name="arguments">Caller-owned view.</param><param name="state">Borrowed App-owned camera/binding state.</param>
    /// <param name="workspace">Borrowed selection/content owner.</param><param name="documents">Borrowed document admission.</param>
    /// <param name="editing">Borrowed scene editing service, or null for camera and picking only.</param>
    /// <param name="coordinator">Borrowed preview drain owner.</param>
    /// <param name="preview">Borrowed camera transport and actual receipts.</param>
    public EditorViewportController(EditorViewportArguments arguments, EditorViewportState state, EditorWorkspace workspace,
        EditorDocumentCommands documents, EditorSceneEditing? editing, EditorPreview coordinator, ScenePreview preview)
    {
        ArgumentNullException.ThrowIfNull(arguments); ArgumentNullException.ThrowIfNull(arguments.View);
        ArgumentNullException.ThrowIfNull(state);ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(coordinator);ArgumentNullException.ThrowIfNull(preview);
        _element = arguments.View as Element ?? throw new ArgumentException("Expected an Argentis View.", nameof(arguments));
        _view=arguments.View;_state=state;_workspace=workspace;_documents=documents;_editing=editing;_coordinator=coordinator;_preview=preview;
        _element.VerifyAccess();
        editing?.FollowSelection(workspace);
        _view.Canvas.AttachController(this);
        _view.Canvas.AttachmentChanged+=Attachment;
        try { Attachment(); }
        catch (Exception failure)
        {
            try { Dispose(); }
            catch (Exception cleanup) { throw new AggregateException("Viewport controller initialization and cleanup failed.", failure, cleanup); }
            throw;
        }
    }
    /// <summary>Fresh identity of this UI factory product.</summary>
    public Guid ViewId { get; } = Guid.NewGuid();
    /// <summary>Whether this attached view has the exclusive viewport binding.</summary>
    public bool IsActive => !_disposed && _view.Canvas.IsAttached && _state.ActiveView==ViewId;
    public bool CanPresent => IsActive && _state.IsVisible;
    /// <summary>Whether this product owns a pointer gesture.</summary>
    public bool IsGesturing => _gesture!=Gesture.None;
    public bool Activate() => !_disposed && _view.Canvas.IsAttached && _state.TryAcquire(ViewId);
    public void ObserveGeometry(IUiViewportGeometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        if (_disposed || !_view.Canvas.IsAttached) return;
        _element.VerifyAccess();
        Activate();
        if (ReferenceEquals(_geometry, geometry))
        {
            ObserveVisibility();
            return;
        }
        End(false);
        DisconnectGeometry();
        _geometry = geometry;
        geometry.ViewportChanged += GeometryChanged;
        GeometryChanged(geometry.Viewport);
    }

    private void GeometryChanged(UiViewport _)
    {
        // Earlier resize listeners may have detached or rebound the viewport.
        if (_geometry is not { } current) return;
        _view.Canvas.ObserveViewport(current.Viewport);
        ObserveVisibility();
        ValidateGesture();
    }

    public void ValidateGesture()
    {
        if (IsGesturing && !GestureCurrent()) End(true);
    }

    private void DisconnectGeometry()
    {
        if (_geometry != null) _geometry.ViewportChanged -= GeometryChanged;
        _geometry = null;
    }

    private void Attachment()
    {
        if (!_view.Canvas.IsAttached) { Disconnect(); return; }
        Activate();
        _outerRoot = Root();
        _outerRoot.Invalidated += VisibilityChanged;
        _workspace.SceneChanged += SceneChanged;
        _view.Canvas.FocusChanged += FocusChanged;
    }

    private void Disconnect()
    {
        DisconnectGeometry();
        if (_outerRoot != null) _outerRoot.Invalidated -= VisibilityChanged;
        _outerRoot = null;
        _workspace.SceneChanged -= SceneChanged;
        _view.Canvas.FocusChanged -= FocusChanged;
        try { End(false); }
        finally { if (_state.Release(ViewId)) _ = _coordinator.StopAsync(); }
    }
    private void FocusChanged(Element _) { if(!_view.Canvas.IsFocused)End(true); }
    private void VisibilityChanged(Invalidation _) => ObserveVisibility();
    private void ObserveVisibility()
    {
        if(!IsActive||_geometry==null)return;
        var visible=!_geometry.Viewport.IsEmpty&&_view.Canvas.Bounds.Width>0&&_view.Canvas.Bounds.Height>0;
        for(Element? e=_view.Canvas;e!=null;e=e.Parent)visible&=e.IsVisible&&e.Opacity>0;
        var changed=_state.IsVisible!=visible;
        _state.SetVisible(ViewId,visible);
        if(changed)_view.Canvas.InvalidatePresentedGeometry();
    }
    private void SceneChanged() { if(IsGesturing)End(false); }
    private bool DocumentReady()
    {
        var d=_documents.Read();
        return !d.Busy&&!d.Exiting&&!d.Closed&&d.ProjectReady&&d.RuntimeIdle&&d.Document is {IsClosed:false,Operation:DocumentOperation.None,Content:{} content} &&
            d.Document.OpeningId==_workspace.DocumentEpoch && ReferenceEquals(content.Document,_workspace.Document?.Document) &&
            (d.Project==null||ReferenceEquals(d.Project,_workspace.Project));
    }
    private Element Root() { Element root=_element;while(root.Parent!=null)root=root.Parent;return root; }
    internal bool MatchesPreview(PreviewFrameStamp stamp) => CanPresent && _state.Matches(ViewId, stamp);
    internal bool MatchesPreview(PreviewViewContext context) => CanPresent && _state.Matches(ViewId, context);

    private PreviewPresentedView? Ready()
    {
        if(!CanPresent||_geometry==null||_geometry.Viewport.IsEmpty||!DocumentReady())return null;
        var receipt=_preview.PresentedView;
        return receipt!=null&&MatchesPreview(receipt.State.Context)&&_preview.IsCurrent(receipt)&&
            _view.Canvas.DrawnFrame?.Metadata.PreviewView==receipt.State.Stamp&&
            ReferenceEquals(_view.Canvas.DrawnFrame?.Presentation,receipt.Frame.Presentation)&&
            _view.Canvas.MatchesPresentedLayout(receipt.ImageBounds,receipt.ClipBounds,receipt.LayoutRevision)?receipt:null;
    }
    private bool GestureCurrent()
    {
        var receipt=_start;
        if(receipt==null||!IsActive||_geometry==null||_geometry.Viewport!=_viewport||!DocumentReady()||
            !_state.Matches(ViewId,receipt.State.Context)||_preview.Document?.Runtime!=receipt.Frame.Presentation.Surface.Identity||
            !ReferenceEquals(_preview.PresentedView?.Frame.Presentation,receipt.Frame.Presentation)||
            !_view.Canvas.MatchesPresentedLayout(receipt.ImageBounds,receipt.ClipBounds,receipt.LayoutRevision))return false;
        if (_gesture == Gesture.Translate) return TranslationCurrent(receipt);
        return _gesture==Gesture.Click ? _workspace.SelectionRevision==_selection&&_preview.IsCurrent(receipt) :
            _preview.DesiredView?.Camera==_state.Camera;
    }
    public bool PreviewInput(UiInput input,IInputContext context)
    {
        if(!IsGesturing)return false;
        if(!GestureCurrent()){End(false);return false;}
        if(input.Kind==InputKind.FocusLost){End(true);return false;}
        if(input.Kind==InputKind.KeyDown){End(true);return input.Key==UiKey.Escape;}
        if(input.Kind==InputKind.PointerDown){End(true);return false;}
        return false;
    }
    public bool HandleInput(UiInput input,IInputContext context)
    {
        if(_disposed)return false;
        if(IsGesturing)
        {
            if(!GestureCurrent()){End(false);return false;}
            if (_gesture == Gesture.Translate) return HandleTranslation(input);
            if(input is { Kind: InputKind.KeyDown, Key: UiKey.Escape }){End(true);return true;}
            if(input.Kind==InputKind.PointerMove)
            {
                if(_gesture==Gesture.Click)
                { if(DistanceSquared(input.X,input.Y)>16)End(false); }
                else Move(input.X,input.Y);
                return true;
            }
            var button=_gesture switch
            {
                Gesture.Click => 0,
                Gesture.Orbit => 1,
                _ => 2
            };
            if(input.Kind==InputKind.PointerUp&&input.Button==button)
            {
                if(_gesture==Gesture.Click)Pick(input.X,input.Y);
                else {try{Move(input.X,input.Y);}finally{End(false);}}
                return true;
            }
            return input.Kind==InputKind.Wheel;
        }
        var receipt=Ready();if(receipt==null)return false;
        try
        {
            if(input is { Kind: InputKind.KeyDown, Key: UiKey.F, Control: false, Shift: false } && _view.Canvas.IsFocused)
            {
                var selected=receipt.Picks.Primitives.FirstOrDefault(p=>p.Entity.Value.ToString("D")==_workspace.SelectedId);
                if(selected.Entity.Value==Guid.Empty)return false;
                if(EditorCameraNavigation.TryFrame(_state.Camera,selected.World,receipt.Projection.Width,receipt.Projection.Height,out var framed))Publish(receipt,framed);
                return true;
            }
            if(!Inside(receipt,input.X,input.Y)||!ReferenceEquals(Hit(Root(),input.X,input.Y),_view.Canvas))return false;
            if(input.Kind==InputKind.Wheel)
            {
                if(EditorCameraNavigation.TryDolly(_state.Camera,input.WheelDelta,out var dolly))Publish(receipt,dolly);
                return true;
            }
            if(input.Kind!=InputKind.PointerDown||input.Button is <0 or >2)return false;
            if (input.Button == 0 && BeginTranslation(receipt, input, context)) return true;
            context.Focus(_view.Canvas);
            _gesture=input.Button==0?Gesture.Click:input.Button==1?Gesture.Orbit:Gesture.Pan;
            _workspace.ViewportGestureOwner=ViewId;
            _start=receipt;_original=_state.Camera;_viewport=_geometry!.Viewport;_selection=_workspace.SelectionRevision;_x=input.X;_y=input.Y;_capture=context;
            try{context.Capture(_view.Canvas);}catch{End(false);throw;}
            return true;
        }
        catch(OverflowException){End(false);_ = _coordinator.StopAsync();return true;}
    }
    private void Move(float x,float y)
    {
        if(!float.IsFinite(x)||!float.IsFinite(y)||_start==null||_original==null)return;
        try
        {
            PreviewCamera camera; var valid=_gesture==Gesture.Orbit?
                EditorCameraNavigation.TryOrbit(_original,_state.Camera,(double)x-_x,(double)y-_y,out camera):
                EditorCameraNavigation.TryPan(_original,_state.Camera,(double)x-_x,(double)y-_y,_start.ImageBounds.Height,out camera);
            if(valid)Publish(_start,camera);
        }
        catch(OverflowException){End(false);_ = _coordinator.StopAsync();}
    }
    private void Publish(PreviewPresentedView receipt,PreviewCamera camera)
    {
        try{_state.Queue(ViewId,receipt.State.Context,camera);}
        catch(RenderContentException) { } // Reject an unrepresentable candidate without changing the last valid camera.
    }
    private double DistanceSquared(float x,float y) {var dx=(double)x-_x;var dy=(double)y-_y;return dx*dx+dy*dy;}
    private void Pick(float x,float y)
    {
        var receipt=_start!;var selection=_selection;var viewport=_viewport;
        var valid=GestureCurrent()&&DistanceSquared(x,y)<=16&&Inside(receipt,x,y);
        var result=valid?receipt.Picks.Pick(receipt.Projection,receipt.ImageBounds,x,y):default;
        End(false); // Release capture before any selection callbacks, then repeat admission.
        if(!valid||_geometry?.Viewport!=viewport||_workspace.SelectionRevision!=selection||Ready() is not {} current||
            current.State!=receipt.State||current.LayoutRevision!=receipt.LayoutRevision||!_preview.IsCurrent(receipt))return;
        if(result.Kind==PreviewPickKind.Hit&&result.Entity is {} id&&_workspace.EntityIds.Contains(id.Value.ToString("D")))_workspace.Select(id.Value.ToString("D"));
        else if(result.Kind==PreviewPickKind.Miss)_workspace.ClearSelection();
    }
    public void CancelInput()=>End(true);
    private void End(bool rollback)
    {
        if(_gesture==Gesture.None)return;
        var translating = _gesture == Gesture.Translate;
        var restore=rollback&&(_gesture is Gesture.Orbit or Gesture.Pan)&&GestureCurrent();var original=_original;var receipt=_start;var capture=_capture;
        _gesture=Gesture.None;_capture=null;_start=null;_original=null;
        if(_workspace.ViewportGestureOwner==ViewId)_workspace.ViewportGestureOwner=Guid.Empty;
        ClearTranslation();
        try{capture?.ReleaseCapture(_view.Canvas);}
        finally
        {
            if (translating) _view.Canvas.Invalidate();
            if(restore&&original!=null&&receipt!=null&&DocumentReady()&&_state.Matches(ViewId,receipt.State.Context))
                try{Publish(receipt,_state.Camera.WithView(original.World,original.Projection,original.Pivot,original.Distance));}
                catch(OverflowException){_ = _coordinator.StopAsync();}
        }
    }
    private static bool Inside(PreviewPresentedView receipt,float x,float y)=>
        receipt.ImageBounds.TryMapPixel(x,y,receipt.Projection.Width,receipt.Projection.Height,out _,out _)&&
        receipt.ClipBounds.TryMapPixel(x,y,1,1,out _,out _);
    private static Element? Hit(Element element,float x,float y)
    {
        var b=element.Bounds;
        if(!element.IsVisible||!element.IsEffectivelyEnabled||element.IsDisposed||x<b.X||y<b.Y||x>=b.X+b.Width||y>=b.Y+b.Height)return null;
        if(element.ChildClipBounds.Contains(x,y))for(var i=element.Children.Count-1;i>=0;i--){var hit=Hit(element.Children[i],x,y);if(hit!=null)return hit;}
        return element;
    }
    /// <summary>Releases capture/subscriptions immediately. App-owned coordinator retains and drains asynchronous stop work.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _view.Canvas.AttachmentChanged -= Attachment;
        try { Disconnect(); }
        finally { _view.Canvas.DetachController(this); }
    }
}
