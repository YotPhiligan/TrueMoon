using System.Runtime.CompilerServices;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using SkiaSharp;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Argentis;
using Xunit;
using Image = TrueMoon.Argentis.Image;

namespace TrueMoon.Alloy.Tests;

public sealed class ControlInteractionTests
{
    private static IUiSession Create(Element root) => IUiSessionFactory.Attach(root, new Surface(), new UiViewport(240, 140));

    [Fact]
    public void RefreshQueuePostsOnlyTheLatestWorkToTheCurrentAttachment()
    {
        var firstRoot = new Panel();
        var secondRoot = new Panel();
        var owner = new Panel();
        using var first = IUiSessionFactory.Attach(firstRoot, new Surface(), new(240, 140), null, new() { Capacity = 1 });
        using var second = IUiSessionFactory.Attach(secondRoot, new Surface(), new(240, 140), null, new() { Capacity = 1 });
        using var queue = owner.CreateRefreshQueue();
        var calls = new List<string>();

        queue.Post(() => calls.Add("before attach"));
        firstRoot.Add(owner);
        queue.Post(() => calls.Add("first window"));
        Assert.True(firstRoot.Items.Remove(owner));
        queue.Post(() => calls.Add("between attachments"));
        secondRoot.Add(owner);
        queue.Post(() => calls.Add("second window"));

        first.Update();
        Assert.Empty(calls);
        second.Update();
        Assert.Equal("second window", Assert.Single(calls));

        queue.Post(() => calls.Add("pending at disposal"));
        queue.Dispose();
        queue.Post(() => calls.Add("after disposal"));
        second.Update();
        Assert.True(secondRoot.Items.Remove(owner));
        firstRoot.Add(owner);
        first.Update();
        Assert.Equal("second window", Assert.Single(calls));
    }

    [Fact]
    public void DisposedRefreshQueueUnsubscribesFromItsLivingOwner()
    {
        var owner = new Panel();
        using var session = Create(owner);
        var reference = DisposeQueue(owner);
        GC.Collect();
        Assert.False(reference.IsAlive);
        GC.KeepAlive(owner);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference DisposeQueue(Element owner)
        {
            using var queue = owner.CreateRefreshQueue();
            return new WeakReference(queue);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UndoAndRedoAliasesUseLocalEditorHistory(bool richText)
    {
        Element editor = richText ? new RichTextEditor() : new TextBox { UndoLimit = 5 };
        using var session = IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend()).Create(editor, new RasterUiTarget(), new(240, 140));
        session.Update();
        session.Focus(editor);
        Assert.True(session.HandleInput(new(InputKind.Text, Text: "draft")).Handled);

        foreach (var (redoKey, shift) in new[] { (UiKey.Y, false), (UiKey.Y, true), (UiKey.Z, true) })
        {
            Assert.True(session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Z, Control: true)).Handled);
            Assert.Empty(ReadText());
            Assert.True(session.HandleInput(new(InputKind.KeyDown, Key: redoKey, Control: true, Shift: shift)).Handled);
            Assert.Equal("draft", ReadText());
        }

        string ReadText() => editor is RichTextEditor rich ? rich.Text : ((TextBox)editor).Value;
    }

    [Fact]
    public void FluentInputUsesCurrentContextAndOnlyRoutesWithinItsAttachedWindow()
    {
        var calls = new List<string>();
        var view = new InputView();
        view.Content("first", ui => ui.VStack(ui.TextBox().Named("Field"))
            .OnWindowInput((input, _, data) =>
            {
                if (input is not { Kind: InputKind.KeyDown, Key: UiKey.S, Control: true }) return false;
                calls.Add($"window:{data}");
                return true;
            })
            .OnInput((input, _, data) =>
            {
                calls.Add($"route:{data}");
                return true;
            }));
        var panel = new Panel();
        panel.Add(view);
        using var session = Create(panel);
        using var other = Create(new Panel());
        session.Update();
        other.Update();
        var save = new UiInput(InputKind.KeyDown, Key: UiKey.S, Control: true);

        Assert.Null(session.FocusedElement);
        Assert.False(other.HandleInput(save).Handled);
        Assert.True(session.HandleInput(save).Handled);
        var field = view.GetRequiredPart<TextBox>("Field");
        session.Focus(field);
        Assert.True(session.HandleInput(new(InputKind.Text, Text: "local")).Handled);
        Assert.Equal("local", field.Value);
        view.DataContext = "second";
        Assert.True(session.HandleInput(new(InputKind.KeyDown, Key: UiKey.F2)).Handled);
        Assert.True(session.HandleInput(save).Handled);
        panel.Items.Remove(view);
        Assert.False(session.HandleInput(save).Handled);
        panel.Add(view);
        view.DataContext = null;
        Assert.True(session.HandleInput(save).Handled);
        Assert.Equal(new[] { "window:first", "route:second", "window:second", "window:" }, calls);
    }

    [Fact]
    public void WindowShortcutsMatchExactGesturesAndResolveTheCurrentContextBeforeRouting()
    {
        var calls = new List<string>();
        var view = new InputView();
        view.Content("first", ui => ui.VStack(ui.TextBox().Named("Field"))
            .WithWindowShortcut(Gestures.Save, data => data == "rename" ? null : () => Record($"save:{data}"))
            .WithWindowShortcut(Gestures.SaveAs, data => () => Record($"save-as:{data}"))
            .OnInput((input, _, data) => Gestures.Save.Matches(input) && Record($"field:{data}")));
        using var session = Create(view);
        session.Update();
        var save = new UiInput(InputKind.KeyDown, Key: UiKey.S, Control: true);

        Assert.Null(session.FocusedElement);
        Assert.False(session.HandleInput(save with { Kind = InputKind.KeyUp }).Handled);
        Assert.True(session.HandleInput(save).Handled);
        view.DataContext = "second";
        Assert.True(session.HandleInput(save with { Shift = true }).Handled);
        view.DataContext = null;
        Assert.False(session.HandleInput(save).Handled);
        view.DataContext = "rename";
        session.Focus(view.GetRequiredPart<TextBox>("Field"));
        Assert.True(session.HandleInput(save).Handled);
        Assert.Equal(new[] { "save:first", "save-as:second", "field:rename" }, calls);

        bool Record(string action)
        {
            calls.Add(action);
            return true;
        }
    }

    [Fact]
    public void FocusedInputCanHandleAKeyBeforeWindowShortcutsAndFallBackWhenUnhandled()
    {
        var calls = new List<string>();
        var view = new InputView();
        var close = new UiKeyGesture(UiKey.W, Control: true);
        view.Content("document", ui => ui.VStack(
                ui.TextBox().Named("Name").PreferFocusedInput()
                    .OnInput((input, _) => Gestures.Save.Matches(input) && Record("field")),
                ui.Button("Other").Named("Other"))
            .OnWindowInput((input, _) =>
            {
                if (Gestures.Save.Matches(input)) calls.Add("preview");
                return false;
            })
            .WithWindowShortcut(Gestures.Save, _ => () => Record("save"))
            .WithWindowShortcut(close, _ => () => Record("close")));
        using var session = Create(view);
        session.Update();
        var save = new UiInput(InputKind.KeyDown, Key: UiKey.S, Control: true);

        session.Focus(view.GetRequiredPart<TextBox>("Name"));
        Assert.True(session.HandleInput(save).Handled);
        Assert.True(session.HandleInput(new(InputKind.KeyDown, Key: UiKey.W, Control: true)).Handled);
        session.Focus(view.GetRequiredPart<Button>("Other"));
        Assert.True(session.HandleInput(save).Handled);

        Assert.Equal(new[] { "preview", "field", "close", "preview", "save" }, calls);

        bool Record(string call)
        {
            calls.Add(call);
            return true;
        }
    }

    [Fact]
    public void WindowInputCannotConsumeFocusLossOrModalEscape()
    {
        var escapes = 0;
        var focusLosses = 0;
        var cancellations = 0;
        var view = new InputView();
        view.Content(null, ui => ui.VStack(ui.Button("Cancel").Named("Cancel"))
            .WithDialogFocus(() => view.GetRequiredPart<Button>("Cancel"), () => cancellations++)
            .OnWindowInput((input, _) =>
            {
                if (input.Kind == InputKind.FocusLost) focusLosses++;
                if (input is { Kind: InputKind.KeyDown, Key: UiKey.Escape }) escapes++;
                return true;
            }));
        using var session = Create(view);
        session.Update();
        Assert.True(view.GetRequiredPart<Button>("Cancel").IsFocused);
        Assert.True(session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)).Handled);
        Assert.Equal(1, cancellations);
        Assert.Equal(0, escapes);
        Assert.False(session.HandleInput(new(InputKind.FocusLost)).Handled);
        Assert.Equal(1, focusLosses);
        Assert.Null(session.FocusedElement);
    }

    private sealed class InputView : View<string>;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ClosingDialogUsesAvailableFallbackAndRespectsLaterFocus(bool focusMoved)
    {
        var view = new CommandContext();
        view.Content(null, ui => ui.VStack(
            ui.Button("Open").Named("Open"), ui.Button("Fallback").Named("Fallback"), ui.Button("Other").Named("Other"),
            ui.VStack(ui.Button("Disabled").SetValue(UiProperties.Enabled, false),
                    ui.Button("Cancel").Named("Cancel"))
                .Named("Dialog").SetValue(UiProperties.Visible, false)
                .WithDialogFocus(() => view.GetRequiredPart<Button>("Cancel"),
                    () => view.GetRequiredPart<VStack>("Dialog").IsVisible = false,
                    () => view.GetRequiredPart<Button>("Fallback"))));
        using var session = Create(view);
        session.Update();
        var opener = view.GetRequiredPart<Button>("Open");
        var cancel = view.GetRequiredPart<Button>("Cancel");
        var other = view.GetRequiredPart<Button>("Other");
        var fallback = view.GetRequiredPart<Button>("Fallback");
        session.Focus(opener);
        view.GetRequiredPart<VStack>("Dialog").IsVisible = true;
        session.Update();
        Assert.Same(cancel, session.FocusedElement);
        opener.IsEnabled = false;
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Tab, Shift: true));
        Assert.Same(cancel, session.FocusedElement);
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
        if (focusMoved) session.Focus(other);
        session.Update();
        Assert.Same(focusMoved ? other : fallback, session.FocusedElement);
    }

    [Theory]
    [InlineData("replace")]
    [InlineData("tab")]
    [InlineData("detach-target")]
    [InlineData("change-model-on-focus")]
    public void DeferredFocusHonorsLaterIntentAndSelectsOnlyTheCurrentEditor(string action)
    {
        var view = new CommandContext();
        view.Content(null, ui => ui.VStack(ui.Button("Open").Named("Open"),
            ui.Button("Next").Named("Next"), ui.TextBox().Named("First"), ui.TextBox().Named("Last")).Named("Form"));
        using var session = Create(view);
        session.Update();
        var open = view.GetRequiredPart<Button>("Open");
        var first = view.GetRequiredPart<TextBox>("First");
        var last = view.GetRequiredPart<TextBox>("Last");
        first.Value = "first";
        last.Value = "last";
        session.Focus(open);
        view.RequestEditor(first);
        Element expected;
        switch (action)
        {
            case "replace":
                view.RequestEditor(last);
                expected = last;
                break;
            case "tab":
                session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Tab));
                expected = view.GetRequiredPart<Button>("Next");
                break;
            case "detach-target":
                var form = view.GetRequiredPart<VStack>("Form");
                form.Items.Remove(first);
                form.Add(first);
                expected = open;
                break;
            default:
                first.FocusChanged += element =>
                {
                    if (element.IsFocused) view.DataContext = new CommandData(new DelegateUiCommand(() => { }));
                };
                expected = first;
                break;
        }
        session.Update();
        Assert.Same(expected, session.FocusedElement);
        Assert.Equal(0, first.SelectionLength);
        Assert.Equal(action == "replace" ? last.Value.Length : 0, last.SelectionLength);
    }

    [Fact]
    public void TreeUpdateRestoresKeyboardBySemanticIdAndUsesFallbackAfterRemoval()
    {
        var view = new CommandContext();
        view.Content(null, ui => ui.VStack(
            ui.Button("Add").Named("Add"),
            ui.VStack(ui.TextBox().SemanticId("position.x")).Named("Fields")
                .WithFocusRecovery(() => view.GetRequiredPart<Button>("Add"))));
        using var session = Create(view);
        session.Update();
        var fields = view.GetRequiredPart<VStack>("Fields");
        var original = Assert.IsType<TextBox>(Assert.Single(fields.Items));
        session.Focus(original);
        fields.Items.Remove(original);
        original.Dispose();
        fields.Add(new TextBox().SemanticId("position.y"));
        var replacement = new TextBox().SemanticId("position.x");
        fields.Add(replacement);
        session.Update();
        Assert.Same(replacement, session.FocusedElement);
        Assert.True(session.HandleInput(new(InputKind.Text, Text: "31")).Handled);
        Assert.Equal("31", replacement.Value);

        fields.Items.Remove(replacement);
        replacement.Dispose();
        session.Update();
        Assert.Same(view.GetRequiredPart<Button>("Add"), session.FocusedElement);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PendingFocusRecoveryRespectsWindowFocusLossAndExplicitNavigation(bool leaveWindow)
    {
        var view = new CommandContext();
        view.Content(null, ui => ui.VStack(
            ui.Button("Other").Named("Other"),
            ui.VStack(ui.Button("Field").Named("Field").SemanticId("field")).Named("Fields")
                .WithFocusRecovery(() => view.GetRequiredPart<Button>("Other"))));
        using var session = Create(view);
        session.Update();
        var fields = view.GetRequiredPart<VStack>("Fields");
        var other = view.GetRequiredPart<Button>("Other");
        session.Focus(view.GetRequiredPart<Button>("Field"));
        fields.IsInputBlocked = true;
        if (leaveWindow) session.HandleInput(new(InputKind.FocusLost));
        else session.Focus(other);
        fields.IsInputBlocked = false;
        session.Update();
        Assert.Same(leaveWindow ? null : other, session.FocusedElement);
    }

    [Fact]
    public void DetachingRecoveryScopeCancelsItsFocusEvenIfReattachedBeforeUpdate()
    {
        var view = new CommandContext();
        view.Content(null, ui => ui.VStack(
            ui.Button("Add").Named("Add"),
            ui.VStack(ui.Button("Field").Named("Field").SemanticId("field")).Named("Fields")
                .WithFocusRecovery(() => view.GetRequiredPart<Button>("Add"))).Named("Form"));
        using var session = Create(view);
        session.Update();
        var fields = view.GetRequiredPart<VStack>("Fields");
        var form = view.GetRequiredPart<VStack>("Form");
        session.Focus(view.GetRequiredPart<Button>("Field"));
        form.Items.Remove(fields);
        form.Add(fields);
        session.Update();
        Assert.Null(session.FocusedElement);
    }

    [Fact]
    public void NestedDialogsReturnFocusToEachInvokerInOrder()
    {
        var view = new CommandContext();
        view.Content(null, ui => ui.VStack(
            ui.Button("Open").Named("Open"),
            ui.VStack(ui.Button("Inner opener").Named("InnerOpener"),
                    ui.VStack(ui.Button("Inner cancel").Named("InnerCancel"))
                        .Named("Inner").SetValue(UiProperties.Visible, false)
                        .WithDialogFocus(() => view.GetRequiredPart<Button>("InnerCancel"),
                            () => view.GetRequiredPart<VStack>("Inner").IsVisible = false))
                .Named("Outer").SetValue(UiProperties.Visible, false)
                .WithDialogFocus(() => view.GetRequiredPart<Button>("InnerOpener"),
                    () => view.GetRequiredPart<VStack>("Outer").IsVisible = false)));
        using var session = Create(view);
        session.Update();
        var opener = view.GetRequiredPart<Button>("Open");
        var innerOpener = view.GetRequiredPart<Button>("InnerOpener");
        session.Focus(opener);
        view.GetRequiredPart<VStack>("Outer").IsVisible = true;
        session.Update();
        Assert.Same(innerOpener, session.FocusedElement);
        view.GetRequiredPart<VStack>("Inner").IsVisible = true;
        session.Update();
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Tab));
        Assert.Same(view.GetRequiredPart<Button>("InnerCancel"), session.FocusedElement);
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
        session.Update();
        Assert.Same(innerOpener, session.FocusedElement);
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
        session.Update();
        Assert.Same(opener, session.FocusedElement);
    }

    [Fact]
    public void TryFocus_UnavailableTargetsDoNotStealFocusAndReenabledTargetsReceiveKeyboardInput()
    {
        var current = new Button("Current");
        var clicks = 0;
        var candidate = new Button("Candidate").OnClick(() => clicks++);
        var group = new Panel().WithChildren(candidate);
        using var ui = Create(new HStack().WithChildren(current, group));
        using var detached = new Button("Detached");
        var foreign = new Button("Foreign");
        using var other = Create(foreign);
        ui.Update(); other.Update();

        IInputContext input = ui;
        Assert.Null(input.FocusedElement);
        Assert.True(input.TryFocus(current));
        group.IsVisible = false;
        Assert.False(input.TryFocus(candidate));
        group.IsVisible = true; group.IsEnabled = false;
        Assert.False(input.TryFocus(candidate));
        group.IsEnabled = true; group.IsInputBlocked = true;
        Assert.False(input.TryFocus(candidate));
        Assert.False(input.TryFocus(detached));
        Assert.False(input.TryFocus(foreign));
        Assert.Same(current, input.FocusedElement);
        Assert.Throws<ArgumentException>(() => input.Focus(candidate));

        group.IsInputBlocked = false;
        Assert.False(input.TryFocus(group));
        Assert.Same(current, input.FocusedElement);
        Assert.True(input.TryFocus(candidate));
        Assert.Same(candidate, input.FocusedElement);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Space));
        ui.HandleInput(new(InputKind.KeyUp, Key: UiKey.Space));
        Assert.Equal(1, clicks);
        group.IsVisible = false;
        Assert.Null(input.FocusedElement);
        ui.Update();
        Assert.False(candidate.IsFocused);
    }

    [Theory]
    [InlineData(UiKey.Enter)]
    [InlineData(UiKey.Space)]
    public void Button_KeyboardRepeatActivatesOnceAndFocusLossCancelsRelease(UiKey key)
    {
        var clicks = 0;
        var activations = new List<(Button Sender, IInputContext Context)>();
        var button = new Button("action")
            .OnClick(() => clicks++)
            .OnActivated((sender, context) => activations.Add((sender, context)));
        using var ui = Create(button);
        ui.Update();
        ui.Focus(button);
        ui.HandleInput(new(InputKind.KeyDown, Key: key));
        ui.HandleInput(new(InputKind.KeyDown, Key: key));
        Assert.True(button.IsPressed);
        Assert.Empty(activations);
        Assert.Equal(0, clicks);

        Assert.True(ui.HandleInput(new(InputKind.KeyUp, Key: key)).Handled);
        Assert.False(button.IsPressed);
        var activation = Assert.Single(activations);
        Assert.Same(button, activation.Sender);
        Assert.Same(ui, activation.Context);
        Assert.Equal(1, clicks);

        Assert.False(ui.HandleInput(new(InputKind.KeyUp, Key: key)).Handled);
        ui.HandleInput(new(InputKind.KeyDown, Key: key));
        ui.HandleInput(new(InputKind.FocusLost));
        Assert.False(button.IsPressed);
        Assert.False(button.IsFocused);
        ui.HandleInput(new(InputKind.KeyUp, Key: key));
        Assert.Single(activations);
        Assert.Equal(1, clicks);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Button_PointerAndSemanticRoutesPassTheSessionToActivationOnce(bool semantic)
    {
        const string id = "test.action";
        var activations = new List<(Button Sender, IInputContext Context, Element? Focus)>();
        var clicks = 0;
        var button = new ActivationProbe();
        button.SemanticId = id;
        button.Click += () => clicks++;
        button.Activated += (sender, context) => activations.Add((sender, context, context.FocusedElement));
        using var ui = Create(new Panel().WithChildren(button));
        ui.Update();
        var bounds = button.Bounds;
        var x = bounds.X + bounds.Width / 2;
        var y = bounds.Y + bounds.Height / 2;

        Assert.True(Route(InputKind.PointerDown).PointerCaptured);
        Assert.True(button.IsPressed);
        Assert.Empty(activations);
        Assert.Empty(button.Contexts);
        Assert.Equal(0, clicks);
        var released = Route(InputKind.PointerUp);
        Assert.False(released.PointerCaptured);
        Assert.False(button.IsPressed);
        var activation = Assert.Single(activations);
        Assert.Same(ui, Assert.Single(button.Contexts));
        Assert.Same(ui, activation.Context);
        Assert.Same(button, activation.Sender);
        Assert.Same(button, activation.Focus);
        Assert.Equal(1, clicks);

        UiInputResult Route(InputKind kind)
        {
            var input = new UiInput(kind, x, y);
            if (!semantic)
            {
                var routed = ui.HandleInput(input);
                Assert.True(routed.Handled);
                return routed;
            }
            var result = ui.HandleSemanticInput(ui.CaptureSemantics(), id, input);
            Assert.Equal(UiSemanticTargetStatus.Routed, result.Status);
            Assert.Equal(id, result.HitTargetId);
            Assert.True(result.Input.Handled);
            return result.Input;
        }
    }

    private sealed class ActivationProbe : Button
    {
        public List<IInputContext> Contexts { get; } = [];

        protected override void Activate(IInputContext context)
        {
            Contexts.Add(context);
            base.Activate(context);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ButtonAndCheckBox_DisablingDuringPressCancelsInputWithoutActivation(bool checkBox)
    {
        var calls = 0; Button button = checkBox ? new CheckBox("toggle") : new Button("action"); button.Click += () => calls++;
        const string id = "test.disabled-action";
        var activations = 0;
        button.Activated += (_, _) => activations++;
        button.SemanticId = id;
        var root = new Panel().WithChildren(button); using var ui = Create(root); ui.Update();
        Assert.True(ui.HandleInput(new UiInput(InputKind.PointerDown, 20, 20)).PointerCaptured); Assert.True(button.IsPressed);
        root.IsEnabled = false; ui.Update(); Assert.False(button.IsPressed); Assert.False(button.IsFocused);
        var released = ui.HandleInput(new UiInput(InputKind.PointerUp, 20, 20)); Assert.False(released.PointerCaptured); Assert.False(released.KeyboardFocused); Assert.Equal(0, calls);
        Assert.Equal(0, activations);
        var disabled = ui.HandleSemanticInput(ui.CaptureSemantics(), id, new(InputKind.PointerDown, 20, 20));
        Assert.Equal(UiSemanticTargetStatus.Disabled, disabled.Status);
        Assert.False(disabled.Input.Handled);
        if (button is CheckBox check) Assert.False(check.IsChecked);
        root.IsEnabled = true; ui.Update(); ui.HandleInput(new UiInput(InputKind.PointerUp, 20, 20)); Assert.Equal(0, calls);
        Assert.Equal(0, activations);
    }

    [Fact]
    public void BlockingSubtreeInput_CancelsCaptureAndSkipsFocusWithoutChangingEnablement()
    {
        var clicks = 0;
        const string id = "test.action";
        var action = new Button("Action").SemanticId(id).OnClick(() => clicks++);
        var group = new Panel().Fill().WithChildren(action);
        var sibling = new Button("Other").Fill();
        using var ui = Create(new HStack().WithChildren(group, sibling));
        ui.Update();
        var bounds = action.Bounds;
        var x = bounds.X + bounds.Width / 2;
        var y = bounds.Y + bounds.Height / 2;
        Assert.True(ui.HandleInput(new(InputKind.PointerDown, x, y)).PointerCaptured);
        Assert.True(action.IsPressed);

        var snapshot = ui.CaptureSemantics();
        group.IsInputBlocked = true;
        Assert.True(action.IsEffectivelyEnabled);
        Assert.Equal(UiSemanticTargetStatus.Disabled, ui.FindSemanticTarget(snapshot, id).Status);
        var release = ui.HandleInput(new(InputKind.PointerUp, x, y));
        Assert.False(release.PointerCaptured);
        Assert.False(action.IsPressed);
        Assert.False(action.IsFocused);
        Assert.Equal(0, clicks);
        ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Tab));
        Assert.True(sibling.IsFocused);

        group.IsInputBlocked = false;
        ui.Update();
        Assert.Equal(UiSemanticTargetStatus.Ready, ui.FindSemanticTarget(ui.CaptureSemantics(), id).Status);
        Click(ui, x, y);
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void ButtonCommand_RechecksAdmissionAndReconnectsWithoutLeakingTheBorrowedCommand()
    {
        var command = new CountingCommand();
        var button = new Button("command").WithCommand(command);
        Assert.False(button.IsEnabled);
        Assert.Equal(0, command.Subscribers);
        Assert.Throws<InvalidOperationException>(() => button.WithCommand(command));

        var root = new Panel().WithChildren(button);
        using var ui = Create(root);
        ui.Update();
        Assert.Equal(1, command.Subscribers);
        command.SetAvailable(true);
        ui.Update();
        Assert.True(button.IsEnabled);

        ui.HandleInput(new UiInput(InputKind.PointerDown, 20, 20));
        command.SetAvailable(false);
        // Availability was queued for the next update. Releasing now must still check the command.
        ui.HandleInput(new UiInput(InputKind.PointerUp, 20, 20));
        Assert.Equal(0, command.Executions);
        ui.Update();
        Assert.False(button.IsEnabled);

        command.SetAvailable(true);
        Assert.True(root.Items.Remove(button));
        Assert.Equal(0, command.Subscribers);
        ui.Update();
        Assert.False(button.IsEnabled);
        root.Items.Add(button);
        ui.Update();
        Assert.True(button.IsEnabled);
        Assert.Equal(1, command.Subscribers);
        ui.Focus(button);
        ui.HandleInput(new UiInput(InputKind.KeyDown, Key: UiKey.Enter));
        ui.HandleInput(new UiInput(InputKind.KeyUp, Key: UiKey.Enter));
        ui.HandleInput(new UiInput(InputKind.PointerDown, 20, 20));
        ui.HandleInput(new UiInput(InputKind.PointerUp, 20, 20));
        Assert.Equal(2, command.Executions);

        ui.Dispose();
        Assert.Equal(0, command.Subscribers);
        command.Execute();
        Assert.Equal(3, command.Executions);
    }

    [Fact]
    public void ButtonCommand_FollowsCurrentContextAndDiscardsOldAvailabilityNotifications()
    {
        var old = new CountingCommand();
        var next = new CountingCommand();
        old.SetAvailable(true);
        next.SetAvailable(true);
        var first = new CommandData(old);
        var context = new CommandContext { DataContext = first };
        var button = new Button("command").WithCommand(context, data => data.Command);
        context.SetContent(button);
        using var ui = Create(context);
        ui.Update();
        Assert.True(button.IsEnabled);
        Assert.Equal(1, old.Subscribers);

        var inFlight = old.CaptureNotification();
        old.SetAvailable(false);
        context.DataContext = new CommandData(next);
        Assert.Equal(0, old.Subscribers);
        Assert.Equal(1, next.Subscribers);
        Assert.True(button.IsEnabled);
        ui.Focus(button);
        ui.HandleInput(new UiInput(InputKind.KeyDown, Key: UiKey.Enter));
        ui.HandleInput(new UiInput(InputKind.KeyUp, Key: UiKey.Enter));
        Assert.Equal(0, old.Executions);
        Assert.Equal(1, next.Executions);

        old.SetAvailable(true);
        context.DataContext = first;
        var reads = old.AvailabilityReads;
        inFlight();
        ui.Update();
        Assert.Equal(reads, old.AvailabilityReads);
        Assert.Equal(0, next.Subscribers);
        Assert.True(button.IsEnabled);

        context.DataContext = null;
        Assert.False(button.IsEnabled);
        Assert.Equal(0, old.Subscribers);
        context.SetContent(null);
        context.DataContext = new CommandData(next);
        Assert.Equal(0, next.Subscribers);
        context.SetContent(button);
        ui.Update();
        Assert.Equal(1, next.Subscribers);
        Assert.True(button.IsEnabled);
        ui.Dispose();
        Assert.Equal(0, next.Subscribers);
    }

    [Fact]
    public void FocusShortcutUsesNearestAvailableCommandAndCurrentContext()
    {
        var outer = new CountingCommand();
        var first = new CountingCommand();
        var next = new CountingCommand();
        outer.SetAvailable(true);
        first.SetAvailable(true);
        var gesture = new UiKeyGesture(UiKey.S, Control: true);
        var view = new CommandContext();
        view.Content(new CommandData(first), ui => ui.VStack(
            ui.Button("Inside").Named("Inside").WithFocusShortcut(gesture, data => data.Command))
            .WithFocusShortcut(gesture, outer));
        using var session = Create(view);
        session.Update();
        session.Focus(view.GetRequiredPart<Button>("Inside"));
        var down = new UiInput(InputKind.KeyDown, Key: UiKey.S, Control: true);
        Assert.False(session.HandleInput(down with { Shift = true }).Handled);
        Assert.True(session.HandleInput(down).Handled);
        Assert.False(session.HandleInput(down with { Kind = InputKind.KeyUp }).Handled);
        Assert.Equal(1, first.Executions);
        Assert.Equal(0, outer.Executions);

        view.DataContext = new CommandData(next);
        Assert.True(session.HandleInput(down).Handled);
        Assert.Equal(1, outer.Executions);
        Assert.Equal(0, next.Executions);
        next.SetAvailable(true);
        Assert.True(session.HandleInput(down).Handled);
        Assert.Equal(1, next.Executions);
        Assert.Equal(1, first.Executions);
        Assert.Equal(1, outer.Executions);
    }

    [Fact]
    public void FocusShortcutAfterInputRunsOnlyAfterTheUnhandledRouteWithTheCurrentContext()
    {
        var calls = new List<string>();
        var first = new DelegateUiCommand(() => calls.Add("first"));
        var next = new DelegateUiCommand(() => calls.Add("next"));
        var gesture = new UiKeyGesture(UiKey.S, Control: true);
        var view = new CommandContext();
        var handleLocally = true;
        view.Content(new CommandData(first), ui => ui.VStack(ui.Button("Inside").Named("Inside"))
            .OnInput((input, _) =>
            {
                if (!gesture.Matches(input)) return false;
                calls.Add("local");
                return handleLocally;
            })
            .WithFocusShortcutAfterInput(gesture, data => data.Command));
        using var session = Create(view);
        session.Update();
        session.Focus(view.GetRequiredPart<Button>("Inside"));
        var down = new UiInput(InputKind.KeyDown, Key: UiKey.S, Control: true);

        Assert.True(session.HandleInput(down).Handled);
        Assert.Equal(["local"], calls);

        handleLocally = false;
        view.DataContext = new CommandData(next);
        Assert.True(session.HandleInput(down).Handled);
        Assert.False(session.HandleInput(down with { Kind = InputKind.KeyUp }).Handled);
        Assert.Equal(["local", "local", "next"], calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FocusShortcutAfterInputCanConsumeDisabledCommandWithoutExecutingIt(bool consumeWhenDisabled)
    {
        var gesture = new UiKeyGesture(UiKey.Delete);
        var disabled = new CountingCommand();
        var fallback = new CountingCommand();
        fallback.SetAvailable(true);
        var view = new CommandContext();
        view.Content(new CommandData(disabled), ui => ui.VStack(ui.Button("Inside").Named("Inside")
                .WithFocusShortcutAfterInput(gesture, static data => data.Command, consumeWhenDisabled))
            .WithFocusShortcutAfterInput(gesture, fallback, consumeWhenDisabled: true));
        using var session = Create(view);
        session.Update();
        session.Focus(view.GetRequiredPart<Button>("Inside"));
        var input = new UiInput(InputKind.KeyDown, Key: UiKey.Delete);

        Assert.True(session.HandleInput(input).Handled);
        Assert.Equal(0, disabled.Executions);
        var fallbackExecutions = consumeWhenDisabled ? 0 : 1;
        Assert.Equal(fallbackExecutions, fallback.Executions);

        view.DataContext = null;
        Assert.True(session.HandleInput(input).Handled);
        Assert.Equal(fallbackExecutions + 1, fallback.Executions);

        fallback.SetAvailable(false);
        Assert.True(session.HandleInput(input).Handled);
        Assert.Equal(fallbackExecutions + 1, fallback.Executions);
    }

    [Fact]
    public void FocusShortcutOutsideModalDoesNotConsumeDialogInput()
    {
        var commands = 0;
        var clicks = 0;
        var view = new CommandContext();
        view.Content(null, ui => ui.VStack(
                ui.VStack(ui.Button("Cancel").Named("Cancel").OnClick(() => clicks++))
                    .WithDialogFocus(() => view.GetRequiredPart<Button>("Cancel"), () => { }))
            .WithFocusShortcut(new(UiKey.Enter, Control: true), new DelegateUiCommand(() => commands++)));
        using var session = Create(view);
        session.Update();
        Assert.Same(view.GetRequiredPart<Button>("Cancel"), session.FocusedElement);
        session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter, Control: true));
        session.HandleInput(new(InputKind.KeyUp, Key: UiKey.Enter, Control: true));
        Assert.Equal(0, commands);
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void InlineEditDiscardsFocusRequestWhenEditKeyChangesBeforeLayout()
    {
        var model = new InlineEditData();
        using var view = new InlineEditContext();
        const string originName = "Invoker";
        const string editorName = "Editor";
        var cancels = 0;
        view.Content(model, ui => ui.VStack(ui.Button("Edit").Named(originName),
            ui.TextBox().SetValue(TextBox.ValueProperty, "draft").Named(editorName)
                .WithInlineEdit(static data => data.Key, static _ => false,
                    data => { cancels++; data.Key = null; }, () => view.GetRequiredPart<Button>(originName))));
        using var session = Create(view);
        session.Update();
        var invoker = view.GetRequiredPart<Button>(originName);
        var editor = view.GetRequiredPart<TextBox>(editorName);
        session.Focus(invoker);

        Assert.True(editor.TryBeginInlineEdit(new DelegateUiCommand(() => model.Key = "first")));
        model.Key = "second";
        session.Update();
        Assert.Same(invoker, session.FocusedElement);
        Assert.Equal(0, editor.SelectionLength);

        Assert.True(editor.TryBeginInlineEdit(new DelegateUiCommand(() => model.Key = "second")));
        session.Update();
        Assert.Same(editor, session.FocusedElement);
        Assert.Equal(editor.Value.Length, editor.SelectionLength);
        Assert.True(session.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape)).Handled);
        Assert.Same(invoker, session.FocusedElement);
        Assert.Null(model.Key);
        Assert.Equal(1, cancels);
    }

    private sealed class InlineEditData { public string? Key { get; set; } }
    private sealed class InlineEditContext : View<InlineEditData>;

    private sealed record CommandData(IUiCommand Command);
    private sealed class CommandContext : View<CommandData>
    {
        internal void RequestEditor(TextBox editor) => RequestFocusAfterLayout(editor, onFocused: static box => box.SelectAll());
    }

    private sealed class CountingCommand : IUiCommand
    {
        private bool _available;
        public bool CanExecute { get { AvailabilityReads++; return _available; } }
        public int AvailabilityReads { get; private set; }
        public int Executions { get; private set; }
        public int Subscribers => CanExecuteChanged?.GetInvocationList().Length ?? 0;
        public event Action? CanExecuteChanged;
        public void Execute() => Executions++;
        public Action CaptureNotification() => CanExecuteChanged ?? (() => { });
        public void SetAvailable(bool value)
        {
            _available = value;
            CanExecuteChanged?.Invoke();
        }
    }

    [Fact]
    public void Button_NonprimaryPointerAndHalfOpenReleaseEdgeDoNotActivate()
    {
        var clicks = 0; var button = new Button("action").Width(100).Height(40).OnClick(() => clicks++);
        using var ui = Create(button); ui.Update();
        Assert.False(ui.HandleInput(new UiInput(InputKind.PointerDown, 20, 20, Button: 1)).PointerCaptured); Assert.False(button.IsPressed);
        ui.HandleInput(new UiInput(InputKind.PointerDown, 20, 20)); ui.HandleInput(new UiInput(InputKind.PointerUp, 100, 20));
        Assert.Equal(0, clicks); Assert.False(button.IsPressed);
        ui.HandleInput(new UiInput(InputKind.PointerDown, 20, 20)); ui.HandleInput(new UiInput(InputKind.PointerUp, 99.99f, 20)); Assert.Equal(1, clicks);
    }

    [Fact]
    public void Slider_DragOutsideBoundsClampsAndNonprimaryButtonsCannotChangeOrEndGesture()
    {
        var slider = new Slider().Width(100).Height(28); using var ui = Create(slider); ui.Update();
        Assert.False(ui.HandleInput(new UiInput(InputKind.PointerDown, 30, 10, Button: 1)).PointerCaptured); Assert.Equal(0, slider.Value);
        Assert.True(ui.HandleInput(new UiInput(InputKind.PointerDown, 30, 10)).PointerCaptured); Assert.Equal(.3f, slider.Value, 4);
        var secondary = ui.HandleInput(new UiInput(InputKind.PointerDown, 90, 10, Button: 1)); Assert.False(secondary.Handled); Assert.True(secondary.PointerCaptured); Assert.Equal(.3f, slider.Value, 4);
        secondary = ui.HandleInput(new UiInput(InputKind.PointerUp, 90, 10, Button: 1)); Assert.False(secondary.Handled); Assert.True(secondary.PointerCaptured); Assert.Equal(.3f, slider.Value, 4);
        ui.HandleInput(new UiInput(InputKind.PointerMove, -50, 10)); Assert.Equal(0, slider.Value);
        ui.HandleInput(new UiInput(InputKind.PointerMove, 500, 10)); Assert.Equal(1, slider.Value);
        Assert.False(ui.HandleInput(new UiInput(InputKind.PointerUp, 500, 10)).PointerCaptured); Assert.Equal(1, slider.Value);
        ui.HandleInput(new UiInput(InputKind.PointerMove, 0, 10)); Assert.Equal(1, slider.Value);
    }

    [Theory]
    [InlineData(UiKey.Left, 0f)]
    [InlineData(UiKey.Right, 1f)]
    public void Slider_ArrowAtEndpointDoesNotChangeValueOrRedrawAndCancelledDragStaysStopped(UiKey key, float endpoint)
    {
        var slider = new Slider { Value = endpoint }; using var ui = Create(slider); ui.Update(); ui.Focus(slider); ui.Update();
        Assert.True(ui.HandleInput(new UiInput(InputKind.KeyDown, Key: key)).Handled); Assert.Equal(endpoint, slider.Value); Assert.False(ui.Update());
        ui.HandleInput(new UiInput(InputKind.PointerDown, 60, 20)); var beforeCancel = slider.Value; ui.HandleInput(new UiInput(InputKind.FocusLost));
        var moved = ui.HandleInput(new UiInput(InputKind.PointerMove, 230, 20)); Assert.False(moved.PointerCaptured); Assert.False(moved.KeyboardFocused); Assert.Equal(beforeCancel, slider.Value);
    }

    [Fact]
    public void Slider_DisabledAncestorCancelsCapturedDragBeforeFurtherValueChanges()
    {
        var slider = new Slider(); var root = new Panel().WithChildren(slider); using var ui = Create(root); ui.Update();
        ui.HandleInput(new UiInput(InputKind.PointerDown, 60, 20)); var value = slider.Value; root.IsEnabled = false; ui.Update();
        var result = ui.HandleInput(new UiInput(InputKind.PointerMove, 220, 20)); Assert.False(result.PointerCaptured); Assert.False(result.KeyboardFocused); Assert.Equal(value, slider.Value);
        root.IsEnabled = true; ui.Update(); ui.HandleInput(new UiInput(InputKind.PointerMove, 220, 20)); Assert.Equal(value, slider.Value);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(.5f, 99f)]
    [InlineData(1f, 198f)]
    public void ProgressBar_DrawsExactNormalizedExtentAndDoesNotTakeKeyboardFocus(float value, float width)
    {
        using var progress = new ProgressBar { Value = value, Width = 200, Height = 20 };
        progress.Measure(new Size(240, 140), new FixedTextLayout()); progress.Arrange(new Rect(10, 15, 200, 20)); var drawing = new Drawing(); TrueMoon.Alloy.Runtime.UiTreeRenderer.Draw(progress, drawing);
        Assert.False(progress.Focusable); Assert.Equal(2, drawing.Fills.Count); Assert.Equal(new Rect(10, 15, 200, 20), drawing.Fills[0].Bounds);
        Assert.Equal(new Rect(11, 16, width, 18), drawing.Fills[1].Bounds); Assert.Equal(Theme.Dark.Control, drawing.Fills[0].Color); Assert.Equal(Theme.Dark.Accent, drawing.Fills[1].Color);
        Assert.Equal(drawing.Saves, drawing.Restores);
    }

    [Theory]
    [InlineData(-.001f)]
    [InlineData(1.001f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void ProgressBarAndSlider_InvalidValuesPreservePriorValueAndDoNotInvalidate(float invalid)
    {
        using var progress = new ProgressBar { Value = .5f }; using var slider = new Slider { Value = .5f }; var changes = 0;
        progress.Invalidated += _ => changes++; slider.Invalidated += _ => changes++;
        Assert.Throws<ArgumentOutOfRangeException>(() => progress.Value = invalid); Assert.Throws<ArgumentOutOfRangeException>(() => slider.Value = invalid);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Style().With(ProgressBar.ValueProperty, invalid));
        Assert.Equal(.5f, progress.Value); Assert.Equal(.5f, slider.Value); Assert.Equal(0, changes);
    }

    [Fact]
    public void DisabledControls_DrawDisabledTextCheckedMarkAndProgressFill()
    {
        var check = new CheckBox("checked") { IsChecked = true }; var progress = new ProgressBar { Value = .5f, Height = 20 }; var slider = new Slider { Value = .5f, Height = 28 };
        var root = new VStack { IsEnabled = false }.WithChildren(check, progress, slider, new Text("label")); using var ui = Create(root); ui.Update();
        var drawing = new Drawing(); TrueMoon.Alloy.Runtime.UiTreeRenderer.Draw(root, drawing);
        Assert.All(drawing.Texts, text => Assert.Equal(Theme.Dark.Disabled, text.Color));
        Assert.Contains(drawing.Fills, fill => fill.Bounds.Width == 16 && fill.Bounds.Height == 16 && fill.Color == Theme.Dark.Disabled);
        Assert.Contains(drawing.Strokes, stroke => stroke.Bounds.Width == 13 && stroke.Color == Theme.Dark.Disabled);
        Assert.Contains(drawing.Fills, fill => fill.Bounds == new Rect(progress.Bounds.X + 1, progress.Bounds.Y + 1, (progress.Bounds.Width - 2) / 2, progress.Bounds.Height - 2) && fill.Color == Theme.Dark.Disabled);
        Assert.Contains(drawing.Fills, fill => fill.Bounds == new Rect(slider.Bounds.X + 8, slider.Bounds.Y + 12, (slider.Bounds.Width - 16) / 2, 4) && fill.Color == Theme.Dark.Disabled);
    }

    [Fact]
    public void TextBoxHistoryRestoresSelectionAndStartsFreshAfterExternalValue()
    {
        var editor = new TextBox { Value = "abc", UndoLimit = 2 };
        using var ui = Create(editor);
        ui.Update();
        ui.Focus(editor);
        Key(UiKey.A);
        Key(UiKey.X);
        Assert.Equal("", editor.Value);
        Key(UiKey.Z);
        Assert.Equal(("abc", 0, 3), (editor.Value, editor.SelectionStart, editor.SelectionLength));
        Key(UiKey.Z, shift: true);
        Assert.Equal("", editor.Value);

        Key(UiKey.Z);
        Assert.True(ui.HandleInput(new(InputKind.Text, Text: "new")).Handled);
        Key(UiKey.Y);
        Assert.Equal("new", editor.Value);
        editor.IsReadOnly = true;
        Key(UiKey.Z);
        Assert.Equal("new", editor.Value);
        editor.IsReadOnly = false;
        editor.Value = "from binding";
        Key(UiKey.Z);
        Key(UiKey.Y);
        Assert.Equal("from binding", editor.Value);

        void Key(UiKey key, bool shift = false) =>
            Assert.True(ui.HandleInput(new(InputKind.KeyDown, Key: key, Control: true, Shift: shift)).Handled);
    }

    [Fact]
    public void TextBoxUndoLimitBoundsHistoryAndZeroReleasesShortcuts()
    {
        var editor = new TextBox { UndoLimit = 1 };
        using var ui = Create(editor);
        ui.Update();
        ui.Focus(editor);
        ui.HandleInput(new(InputKind.Text, Text: "a"));
        ui.HandleInput(new(InputKind.Text, Text: "b"));
        var undo = new UiInput(InputKind.KeyDown, Key: UiKey.Z, Control: true);
        Assert.True(ui.HandleInput(undo).Handled);
        Assert.Equal("a", editor.Value);
        Assert.True(ui.HandleInput(undo).Handled);
        Assert.Equal("a", editor.Value);
        editor.UndoLimit = 0;
        Assert.False(ui.HandleInput(undo with { Key = UiKey.Y }).Handled);
        editor.UndoLimit = 1;
        Assert.True(ui.HandleInput(undo with { Key = UiKey.Y }).Handled);
        Assert.Equal("a", editor.Value);
    }

    [Fact]
    public void TextBox_SelectionAndCaretUseDistinctDrawingGeometryAndDisabledInputCannotEdit()
    {
        var editor = new TextBox { Value = "AB", Width = 200, Height = 32 }; using var ui = Create(editor); ui.Update(); ui.Focus(editor);
        ui.HandleInput(new UiInput(InputKind.KeyDown, Key: UiKey.A, Control: true)); var drawing = new Drawing(); TrueMoon.Alloy.Runtime.UiTreeRenderer.Draw(editor, drawing);
        Assert.Contains(drawing.Fills, fill => fill.Bounds == new Rect(8, 8, 16, 16) && fill.Color == Theme.Dark.Accent with { A = 100 });
        Assert.Contains(drawing.Fills, fill => fill.Bounds == new Rect(24, 8, 1, 16) && fill.Color == Theme.Dark.Foreground);
        Assert.Equal(2, editor.SelectionLength); Assert.Equal(2, editor.CaretIndex);
        editor.IsEnabled = false; ui.Update(); Assert.False(ui.HandleInput(new UiInput(InputKind.Text, Text: "replacement")).Handled); Assert.Equal("AB", editor.Value);
        drawing = new Drawing(); TrueMoon.Alloy.Runtime.UiTreeRenderer.Draw(editor, drawing); Assert.DoesNotContain(drawing.Fills, fill => fill.Color == Theme.Dark.Accent with { A = 100 });
        Assert.Equal(Theme.Dark.Disabled, Assert.Single(drawing.Texts).Color); Assert.False(editor.IsFocused);
    }

    [Fact]
    public void TabAndShiftTab_WrapEligibleInteractiveNodesAndSkipHiddenDisabledAndPassiveNodes()
    {
        var first = new Button("first"); var check = new CheckBox("check"); var slider = new Slider(); var editor = new TextBox();
        var disabled = new Button("disabled") { IsEnabled = false }; var hidden = new Panel { IsVisible = false }.WithChildren(new Button("hidden"));
        var root = new VStack().WithChildren(first, new Text("passive"), disabled, hidden, new ProgressBar(), new Image(), check, slider, editor);
        using var ui = Create(root); ui.Update();
        ui.HandleInput(new UiInput(InputKind.KeyDown, Key: UiKey.Tab, Shift: true)); Assert.True(editor.IsFocused);
        foreach (var expected in new Element[] { first, check, slider, editor, first })
        {
            Assert.True(ui.HandleInput(new UiInput(InputKind.KeyDown, Key: UiKey.Tab)).Handled); Assert.True(expected.IsFocused);
            Assert.Equal(1, new Element[] { first, check, slider, editor }.Count(control => control.IsFocused));
        }
        ui.HandleInput(new UiInput(InputKind.KeyDown, Key: UiKey.Tab, Shift: true)); Assert.True(editor.IsFocused); Assert.False(disabled.IsFocused); Assert.False(hidden.Items[0].IsFocused);
    }

    [Fact]
    public void NestedScroll_WheelBubblesFromChildAndThenFromInnerBoundaryToOuter()
    {
        var inner = new ScrollViewer().Height(80).Content(new VStack().WithChildren(new Button("wheel through").Height(40), new SizedElement(100, 300)));
        var outer = new ScrollViewer().Content(new VStack().WithChildren(inner, new SizedElement(100, 300))); using var ui = Create(outer); ui.Update();
        Assert.True(ui.HandleInput(new UiInput(InputKind.Wheel, 20, 20, WheelDelta: -1)).Handled); ui.Update(); Assert.Equal(36, inner.Offset); Assert.Equal(0, outer.Offset);
        inner.Offset = 1000; ui.Update(); Assert.Equal(260, inner.Offset);
        Assert.True(ui.HandleInput(new UiInput(InputKind.Wheel, 20, 20, WheelDelta: -1)).Handled); ui.Update(); Assert.Equal(260, inner.Offset); Assert.Equal(36, outer.Offset);
        Assert.True(ui.HandleInput(new UiInput(InputKind.Wheel, 20, 100, WheelDelta: -1)).Handled); ui.Update(); Assert.Equal(260, inner.Offset); Assert.Equal(72, outer.Offset);
        outer.Offset = 1000; ui.Update(); Assert.Equal(240, outer.Offset);
        Assert.False(ui.HandleInput(new UiInput(InputKind.Wheel, 20, 100, WheelDelta: -1)).Handled); Assert.Equal(240, outer.Offset);
    }

    [Fact]
    public void ScrollClipping_PreventsOverflowingButtonFromStealingSiblingHits()
    {
        var innerClicks = 0; var siblingClicks = 0;
        var overflow = new Button("tall").Height(200).OnClick(() => innerClicks++);
        var scroll = new ScrollViewer().Height(80).Content(overflow);
        var sibling = new Button("below").Width(100).Height(30).Configure(x => { x.Margin = new Thickness(0, 90, 0, 0); x.HorizontalAlignment = LayoutAlignment.Start; x.VerticalAlignment = LayoutAlignment.Start; }).OnClick(() => siblingClicks++);
        var root = new Panel().WithChildren(sibling, scroll); using var ui = Create(root); ui.Update();
        Click(ui, 20, 20); Assert.Equal(1, innerClicks); Assert.Equal(0, siblingClicks);
        Click(ui, 20, 100); Assert.Equal(1, innerClicks); Assert.Equal(1, siblingClicks); Assert.True(sibling.IsFocused); Assert.False(overflow.IsFocused);
        Assert.Equal(200, scroll.Extent); Assert.Equal(80, scroll.Bounds.Height);
    }

    [Fact]
    public void ScrollExtentShrinkAndHiddenContent_ClampCurrentOffsetAtEveryRemainingRange()
    {
        var first = new SizedElement(100, 200); var second = new SizedElement(100, 200); var removed = new SizedElement(100, 200);
        var content = new VStack().WithChildren(first, second, removed); var scroll = new ScrollViewer().Content(content); using var ui = Create(scroll); ui.Update();
        scroll.Offset = 450; ui.Update(); Assert.Equal(450, scroll.Offset); Assert.Equal(600, scroll.Extent);
        content.Items.Remove(removed); removed.Dispose(); ui.Update(); Assert.Equal(260, scroll.Offset); Assert.Equal(400, scroll.Extent);
        second.IsVisible = false; ui.Update(); Assert.Equal(60, scroll.Offset); Assert.Equal(200, scroll.Extent);
        first.IsVisible = false; ui.Update(); Assert.Equal(0, scroll.Offset); Assert.Equal(0, scroll.Extent); Assert.Same(first, content.Items[0]);
    }

    [Fact]
    public void Image_SourceReplacementAndControlDisposalKeepBorrowedImagesAlive()
    {
        var first = new BorrowedImage(new Size(16, 12)); var second = new BorrowedImage(new Size(8, 4));
        var image = new Image { Source = first, Padding = new Thickness(2) }; using var ui = Create(image); ui.Update();
        Assert.Equal(new Size(20, 16), image.DesiredSize); var drawing = new Drawing(); TrueMoon.Alloy.Runtime.UiTreeRenderer.Draw(image, drawing);
        Assert.Same(first, Assert.Single(drawing.Images).Source); Assert.Equal(new Rect(2, 2, 236, 136), drawing.Images[0].Bounds);
        image.Source = second; ui.Update(); Assert.Equal(new Size(12, 8), image.DesiredSize); Assert.Equal(0, first.Disposals);
        image.Source = null; ui.Update(); drawing = new Drawing(); TrueMoon.Alloy.Runtime.UiTreeRenderer.Draw(image, drawing); Assert.Empty(drawing.Images); Assert.Equal(new Size(4, 4), image.DesiredSize);
        ui.Dispose(); Assert.Equal(0, first.Disposals); Assert.Equal(0, second.Disposals);
        first.Dispose(); second.Dispose(); Assert.Equal(1, first.Disposals); Assert.Equal(1, second.Disposals);
    }

    [Fact]
    public void Image_RealSkiaDecodeDrawAndBorrowedReuseProduceExactPixels()
    {
        SkiaNativeLibrary.Initialize(); var path = Path.Combine(Path.GetTempPath(), $"alloy-image-test-{Guid.NewGuid():N}.png");
        try
        {
            using (var bitmap = new SKBitmap(2, 2))
            {
                bitmap.Erase(new SKColor(20, 200, 60)); using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100); using var stream = File.Create(path); encoded.SaveTo(stream);
            }
            using var source = new SkiaImageSource(path); var image = new Image { Source = source, Width = 20, Height = 20, Padding = new Thickness(2), Margin = new Thickness(10), HorizontalAlignment = LayoutAlignment.Start, VerticalAlignment = LayoutAlignment.Start };
            using var ui = IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend()).Create(image, new RasterUiTarget(), new UiViewport(50, 50)); ui.Update();
            using var snapshot = ui.SnapshotRasterImage(); using var pixels = SKBitmap.FromImage(snapshot);
            Assert.Equal(new SKColor(20, 200, 60), pixels.GetPixel(20, 20)); Assert.Equal(new SKColor(0, 0, 0, 0), pixels.GetPixel(10, 10)); Assert.Equal(new SKColor(0, 0, 0, 0), pixels.GetPixel(35, 20));
            ui.Dispose(); Assert.Equal(new Size(2, 2), source.Size);
            using var reuse = IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend()).Create(new Image { Source = source }, new RasterUiTarget(), new UiViewport(20, 20)); reuse.Update();
            using var again = reuse.SnapshotRasterImage(); using var againPixels = SKBitmap.FromImage(again); Assert.Equal(new SKColor(20, 200, 60), againPixels.GetPixel(10, 10));
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(5f, 20f, 95f)]
    [InlineData(10f, 20f, 100f)]
    [InlineData(50f, 20f, 100f)]
    [InlineData(120f, 20f, 110f)]
    [InlineData(30f, 200f, 120f)]
    [InlineData(-1000f, 20f, 0f)]
    [InlineData(1000f, 20f, 380f)]
    [InlineData(10f, 0f, 100f)]
    public void BringIntoView_UsesPaddedViewportMinimalDeltaAndExtentClamp(float y, float height, float expectedOffset)
    {
        var scroll = new ScrollViewer { Padding = new Thickness(10) }.Content(new SizedElement(100, 500)); using var ui = Create(scroll); ui.Update(); scroll.Offset = 100; ui.Update();
        Assert.Equal(new Rect(10, 10, 210, 120), scroll.ChildClipBounds);
        scroll.BringIntoView(new Rect(10, y, 20, height)); Assert.Equal(expectedOffset, scroll.Offset); ui.Update();
        Assert.Equal(expectedOffset, scroll.Offset); Assert.Equal(500, scroll.Extent);
    }

    [Theory]
    [InlineData(float.NaN, 10f, 20f, 20f)]
    [InlineData(10f, float.PositiveInfinity, 20f, 20f)]
    [InlineData(10f, 10f, float.NegativeInfinity, 20f)]
    [InlineData(10f, 10f, 20f, float.NaN)]
    [InlineData(10f, 10f, -1f, 20f)]
    [InlineData(10f, 10f, 20f, -1f)]
    public void BringIntoView_InvalidRectanglePreservesOffsetAndDoesNotRedraw(float x, float y, float width, float height)
    {
        var scroll = new ScrollViewer().Content(new SizedElement(100, 500)); using var ui = Create(scroll); ui.Update(); scroll.Offset = 80; ui.Update();
        Assert.Throws<ArgumentOutOfRangeException>(() => scroll.BringIntoView(new Rect(x, y, width, height)));
        Assert.Equal(80, scroll.Offset); Assert.False(ui.Update());
    }

    [Fact]
    public void FocusNestedOffscreenControl_RevealsItFromInnerToOuterUsingActualScrollDelta()
    {
        var first = new Button("first").Height(40); var last = new Button("target").Height(40);
        var inner = new ScrollViewer().Height(80).Content(new VStack().WithChildren(first, new SizedElement(100, 110), last, new SizedElement(100, 110)));
        var outer = new ScrollViewer().Content(new VStack().WithChildren(new SizedElement(100, 150), inner, new SizedElement(100, 150)));
        using var ui = Create(outer); ui.Update(); Assert.Equal(300, last.Bounds.Y);
        ui.Focus(last); Assert.Equal(110, inner.Offset); Assert.Equal(90, outer.Offset); ui.Update();
        Assert.True(last.IsFocused); Assert.Equal(new Rect(0, 100, 220, 40), last.Bounds);
        Assert.True(inner.ChildClipBounds.Contains(last.Bounds.X, last.Bounds.Y)); Assert.True(outer.ChildClipBounds.Contains(last.Bounds.X, last.Bounds.Y));
        ui.Focus(first); ui.Update(); Assert.True(first.IsFocused); Assert.False(last.IsFocused); Assert.Equal(0, inner.Offset); Assert.Equal(90, outer.Offset); Assert.Equal(60, first.Bounds.Y);
    }

    [Fact]
    public void PaddedScroll_ClipsDrawingAndHitTestingToSameInnerViewport()
    {
        var clicks = 0; var button = new Button("") { Height = 200, Background = new Color(255, 0, 0) }.OnClick(() => clicks++);
        var scroll = new ScrollViewer { Padding = new Thickness(10) }.Content(button); using var ui = Create(scroll); ui.Update();
        Click(ui, 5, 20); Assert.Equal(0, clicks); Click(ui, 20, 135); Assert.Equal(0, clicks); Click(ui, 20, 20); Assert.Equal(1, clicks);
        var fill = new SizedElement(100, 300) { Background = new Color(255, 0, 0) }; var rasterScroll = new ScrollViewer { Padding = new Thickness(10) }.Content(fill);
        using var raster = IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend()).Create(rasterScroll, new RasterUiTarget(), new UiViewport(240, 140)); raster.Update();
        using var image = raster.SnapshotRasterImage(); using var bitmap = SKBitmap.FromImage(image);
        Assert.Equal(SKColors.Red, bitmap.GetPixel(20, 20)); Assert.Equal(new SKColor(0, 0, 0, 0), bitmap.GetPixel(5, 20));
        Assert.Equal(new SKColor(0, 0, 0, 0), bitmap.GetPixel(20, 5)); Assert.Equal(new SKColor(0, 0, 0, 0), bitmap.GetPixel(20, 135));
    }

    private static void Click(IUiSession ui, float x, float y) { ui.HandleInput(new UiInput(InputKind.PointerDown, x, y)); ui.HandleInput(new UiInput(InputKind.PointerUp, x, y)); }
    private sealed class BorrowedImage(Size size) : IImageSource { public int Disposals { get; private set; } public Size Size => size; public void Dispose() => Disposals++; }
    private sealed class Surface : IUiRenderSurface
    {
        public ITextLayoutService TextLayout { get; } = new FixedTextLayout();
        public void VerifyAvailable() { }
        public void Resize(UiViewport viewport) { }
        public void Render(Element root, UiViewport viewport, UiPresenters? presenters = null) => TrueMoon.Alloy.Runtime.UiTreeRenderer.Draw(root, new RecordingDrawingContext(), presenters);
        public void Dispose() { }
    }
    private sealed class Drawing : IDrawingContext
    {
        public int Saves { get; private set; } public int Restores { get; private set; }
        public List<(Rect Bounds, Color Color)> Fills { get; } = []; public List<(Rect Bounds, Color Color)> Strokes { get; } = [];
        public List<(string Value, Color Color)> Texts { get; } = []; public List<(IImageSource Source, Rect Bounds)> Images { get; } = [];
        public void Save() => Saves++; public void Restore() => Restores++; public void Clip(Rect rectangle) { } public void Translate(float x, float y) { }
        public void Fill(Rect rectangle, Color color, float radius = 0) => Fills.Add((rectangle, color));
        public void Stroke(Rect rectangle, Color color, float width = 1, float radius = 0) => Strokes.Add((rectangle, color));
        public void Text(string text, float x, float y, Color color, float fontSize, string fontFamily) => Texts.Add((text, color));
        public void Image(IImageSource source, Rect destination) => Images.Add((source, destination));
    }
}
