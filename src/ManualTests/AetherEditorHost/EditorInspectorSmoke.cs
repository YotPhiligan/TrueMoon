using AetherGuiConsumer;
using static AetherGuiConsumer.InspectorUiProbe;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Windows;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Editing;
using TrueMoon.Aether.Editor.Tooling;
using System.Text.Json;
using SkiaSharp;
using TrueMoon.Aether.Editor.Tooling.Documents;
using TrueMoon.Aether.Editor.Tooling.Editing;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Aether.Editor.UI.Hierarchy;
using TrueMoon.Aether.Runtime.Hosting;
using TrueMoon.Aether.Runtime.Sessions;
using TrueMoon.Aether.Runtime.Diagnostics;
using TrueMoon.Aether.Scenes;
using TrueMoon.Aether.Tooling.Documents;
using TrueMoon.Aether.Tooling.Hosting;
using TrueMoon.Aether.Tooling.Preview;
using TrueMoon.Aether.Tooling.Scenes;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis;

namespace TrueMoon.ManualTests.AetherEditorHost;

// Directed acceptance in one owned window and disposable project; no global input/settings.
internal static class EditorInspectorSmoke
{
    internal static async Task RunAsync(string directory, HostedUiWindow window, IUiSession ui, EditorView view,
        EditorWorkspace workspace, EditorDocumentCommands commands, SceneDocumentSession document, ISceneDocumentStore store,
        EditorPreview preview, AetherHost engine, NativeRuntimeFactory runtime)
    {
        const string inspectorIslandId = "editor.inspector.island";
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var token = deadline.Token;
        var panel = view.FindInspector() ?? throw new InvalidOperationException("Inspector is missing.");
        var model = (EditorInspectorViewModel)panel.DataContext!;
        var documentModel = (EditorDocumentViewModel)view.FindDocuments()!.DataContext!;
        var custom = new ComponentId(Guid.Parse("40000000-0000-0000-0000-000000000010"));
        var customType = new ComponentTypeId(Guid.Parse("30000000-0000-0000-0000-000000000010"));
        var cube = new EntityId(Guid.Parse("60000000-0000-0000-0000-000000000001"));
        var empty = "60000000-0000-0000-0000-000000000004";
        var captures = new List<string>(); var owners = new HashSet<int>(); var owner = 0;
        var source = Path.Combine(commands.Read().ScenesDirectory!, "Inspector.aetherscene");
        var originalBytes = await File.ReadAllBytesAsync(source, token);
        await ui.InvokeAsync(() => { owner = Environment.CurrentManagedThreadId; model.PropertyChanged += Changed; }).WaitAsync(token);
        try
        {
            await UiQaProbe.AfterLayoutAsync(window, current =>
                UiQaProbe.Target(current, inspectorIslandId).Status == UiSemanticTargetStatus.Hidden, token);
            await Capture("inspector-hidden-empty.png");
            await Doc(DocumentCommand.Open, "Inspector.aetherscene");
            await UiQaProbe.AfterLayoutAsync(window, current => model.HasSelection && RenderedComponents(panel).Length == 3 &&
                UiQaProbe.Target(current, inspectorIslandId).Node is { IsVisible: true }, token);
            await ui.InvokeAsync(() => Require(view.FindTransform() == null && view.FindPropertiesPanel() == null,
                "Fixed duplicate inspector was composed.")).WaitAsync(token);
            var first = document.Read().Content!;
            var visibleWidth = 0f;
            await CheckViewportAfterLayout(current => visibleWidth = ViewportBounds(current).Canvas.Width);
            await ui.InvokeAsync(() =>
            {
                Require(panel.ActionsPart.Children.All(button => button is IconButton { Width: 26, Height: 26, Value.Length: 0 }),
                    "Inspector actions are not compact icon-only buttons.");
                EditorHeaderSmoke.Move(ui, panel.ApplyPart);
            }).WaitAsync(token);
            await EditorHeaderSmoke.UntilAsync(ui, () => UiQaProbe.VisibleTooltip(ui) != null && !ui.NeedsUpdate, token,
                () => EditorHeaderSmoke.Move(ui, panel.ApplyPart));
            await ui.InvokeAsync(() =>
            {
                Require(view.FindOverlays().Popup == null && UiQaProbe.VisibleTooltip(ui) is Border { Child: Text hint } &&
                    hint.Value == panel.ApplyPart.AccessibleName + " · сейчас недоступно", "Disabled icon did not expose its action tooltip.");
            }).WaitAsync(token);
            await Capture("inspector-tooltip.png");
            await ui.InvokeAsync(() =>
            {
                EditorHeaderSmoke.Move(ui, view.Canvas);
                ui.Focus(((EditorHierarchyView)view.FindHierarchy()!).Tree); ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
            }).WaitAsync(token);
            await UiQaProbe.AfterLayoutAsync(window, current => workspace.SelectedId == null &&
                UiQaProbe.Target(current, inspectorIslandId).Status == UiSemanticTargetStatus.Hidden, token);
            await CheckViewportAfterLayout(current =>
            {
                var canvas = ViewportBounds(current).Canvas;
                Require(canvas.Width == visibleWidth && Math.Abs(canvas.X + canvas.Width - (view.Bounds.X + view.Bounds.Width - 1)) <= 2 &&
                    ReferenceEquals(first, document.Read().Content) && !panel.IsDisposed && view.FindOverlays().Popup == null,
                    "Clearing selection resized the full-area viewport or mutated the document.");
            });
            await Capture("inspector-hidden-selection.png");
            await EditorHierarchySmoke.ClickItemAsync(ui, view, cube.Value.ToString("D"), token);
            await UiQaProbe.AfterLayoutAsync(window, current => RenderedComponents(panel).Length == 3 &&
                UiQaProbe.Target(current, inspectorIslandId).Node is { IsVisible: true }, token);
            var transform = model.Components.Single(c => c.TypeId == BuiltInComponents.TransformId).Id;
            var appearance = model.Components.Single(c => c.TypeId == BuiltInComponents.AppearanceId).Id;
            await ui.InvokeAsync(() =>
            {
                var compact = TransformControl(panel, transform);
                Require(compact.Children.SelectMany(child => child.Children).OfType<Vector3Editor>().Count() == 3 &&
                    compact.Children.Contains(compact.LinkScale) &&
                    ReferenceEquals(compact.Position.First.Editor, Field(panel, (transform, "x")).Input) &&
                    ReferenceEquals(compact.Rotation.First.Editor, Field(panel, (transform, "pitch")).Input) &&
                    ReferenceEquals(compact.Scale.Third.Editor, Field(panel, (transform, "sz")).Input),
                    "Transform did not use the retained three-row numeric editor.");
                Require(!Section(panel, transform).Metadata.IsVisible && !Field(panel, (transform, "x")).Source.IsVisible,
                    "Inspector metadata is not collapsed by default.");
            }).WaitAsync(token);
            await CheckTransformReplacement(transform);
            Element text = null!;
            await ui.InvokeAsync(() =>
            {
                text = Field(panel, (custom, "text")).Input;
                Require(text is RichTextEditor && Field(panel, (custom, "flag")).Input is CheckBox &&
                    Field(panel, (custom, "count")).Input is TextBox, "Schema kinds did not choose actual editor controls.");
            }).WaitAsync(token);
            await Capture("inspector-components-dark.png");
            await ClickSemantic(ComponentAddress(transform));
            await ClickSemantic(ComponentAddress(appearance));
            await SetSemantic(FieldAddress("field", custom, "count"), long.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
            await SetSemantic(FieldAddress("field", custom, "measure"), "2.5");
            await ClickSemantic(FieldAddress("field", custom, "flag"));
            await ClickSemantic(FieldAddress("null", custom, "maybe"));
            await SetSemantic(FieldAddress("field", custom, "maybe"), "");
            await Set(text, "Edited line\nUnicode: Привет 🙂");
            await ui.InvokeAsync(() => ui.SetTheme(Theme.Light with { FontFamily = panel.Theme.FontFamily })).WaitAsync(token);
            await Until(() => !ui.NeedsUpdate);
            await ui.InvokeAsync(() => Require(
                ReferenceEquals(text, Field(panel, (custom, "text")).Input) && model.HasDraft && ((RichTextEditor)text).Text.Contains("Привет"),
                "Theme recreated an editor or lost its multiline draft.")).WaitAsync(token);
            await Capture("inspector-draft-light.png");
            await ui.InvokeAsync(() => ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter, Control: true))).WaitAsync(token);
            await Until(() => !model.HasDraft && document.Read().Content!.UndoCount == 1);
            var properties = document.Read().Content!.Resolved.Entities[cube].Components[custom].Properties;
            Require(properties["count"].Value.GetInteger() == long.MaxValue && !properties["flag"].Value.GetBoolean() &&
                properties["measure"].Value.GetNumber() == 2.5 && properties["maybe"].Value == PropertyValue.From("") &&
                properties["text"].Value.GetString() == "Edited line\nUnicode: Привет 🙂", "Typed Apply lost scalar kind, Int64, null distinction or multiline text.");
            await ClickLazy(() => panel.UndoPart); await Until(() => !document.Read().IsDirty);
            await ClickLazy(() => panel.RedoPart); await Until(() => document.Read().IsDirty);
            await ClickSemantic($"editor.inspector.component.{custom.Value:N}.details");
            await ClickSemantic($"editor.inspector.reset.{custom.Value:N}.count");
            await ClickLazy(() => panel.ApplyPart); await Until(() => !model.HasDraft);
            Require(document.Read().Content!.Resolved.Entities[cube].Components[custom].Properties["count"].Value.GetInteger() == 7,
                "Reset did not restore the schema default of a local occurrence.");
            var unchanged = document.Read().Content;
            await ClickSemantic(ComponentAddress(transform) + ".remove");
            await Until(() => model.ErrorText.Length != 0);
            Require(ReferenceEquals(unchanged, document.Read().Content), "Dependency rejection mutated the scene/history.");
            await Capture("inspector-dependency-error.png");
            await ClickSemantic(ComponentAddress(appearance) + ".remove");
            var restore = $"editor.inspector.component.{appearance.Value:N}.restore";
            await AfterLayout(() => !RenderedComponents(panel).Contains(appearance) && UiQaProbe.Target(ui, restore).Status == UiSemanticTargetStatus.Ready);
            await ui.InvokeAsync(() => Require(ReferenceEquals(text, Field(panel, (custom, "text")).Input),
                "Removing a different component rebuilt scalar controls.")).WaitAsync(token);
            await ClickSemantic(restore);
            await AfterLayout(() => RenderedComponents(panel).Contains(appearance) && UiQaProbe.Target(ui, restore).Status == UiSemanticTargetStatus.NotFound);
            await EditorHierarchySmoke.ClickItemAsync(ui, view, empty, token);
            await Until(() => model.HasSelection && RenderedComponents(panel).Length == 0 && RenderedFieldRows(panel).Count() == 0);
            await ClickSemantic("editor.inspector.add-component"); await Until(() => panel.AddChoicesPart.IsVisible);
            await ClickSemantic($"editor.inspector.add-component.{customType.Value:N}.1");
            await Until(() => RenderedComponents(panel).Length == 1 && RenderedFieldRows(panel).Count() == 5);
            Require(model.Components.Single().TypeId == customType && model.CanEditProperties && !model.CanEdit,
                "An entity without Transform did not expose only its actual custom component.");
            var added = model.Components.Single().Id;
            await ClickLazy(() => panel.UndoPart); await Until(() => RenderedComponents(panel).Length == 0);
            await ClickLazy(() => panel.RedoPart); await Until(() => RenderedComponents(panel).Contains(added));
            await Capture("inspector-empty-entity-component.png");
            await EditorHierarchySmoke.ClickItemAsync(ui, view, cube.Value.ToString("D"), token);
            await Until(() => RenderedComponents(panel).Length == 3);
            await Doc(DocumentCommand.SaveAs, "Inspector-edited.aetherscene");
            var saved = await store.ReadAsync(document.Read().Path!, token);
            await Doc(DocumentCommand.Close);
            await Doc(DocumentCommand.Open, "Inspector-edited.aetherscene");
            await Until(() => model.HasSelection && !ui.NeedsUpdate);
            Require(saved.Document.Id == first.Document.Id && !document.Read().IsDirty && document.Read().Content!.UndoCount == 0 &&
                document.Read().Content!.Resolved.Entities[new(Guid.Parse(empty))].Components.ContainsKey(added),
                "Save/reopen lost component identity or retained ephemeral history.");
            Button previewButton = null!;
            await ui.InvokeAsync(() => previewButton = view.FindStatusBar()!.PreviewButton).WaitAsync(token);
            await Click(previewButton);
            await Until(() =>
            {
                if (view.FindOverlays().Popup is not EditorStatusPopupView popup || ui.NeedsUpdate) return false;
                EditorHeaderSmoke.Click(ui, popup.StartPreview);
                ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Escape));
                return true;
            });
            await Until(() => preview.Read() is { Busy: false, Presented: { } stamp } && stamp.Revision == document.Read().Content!.Document.Revision);
            await Capture("inspector-preview.png", true);
            (Rect Frame, Rect Canvas) viewport = default;
            await CheckViewportAfterLayout(current => viewport = ViewportBounds(current));
            Element retainedText = null!;
            await ui.InvokeAsync(() => retainedText = Field(panel, (custom, "text")).Input).WaitAsync(token);
            foreach (var (theme, name) in new[]
            {
                (Theme.Dark, "islands-preview-dark.png"),
                (Theme.Light, "islands-preview-light.png"),
                (Theme.Dark with { PanelBackdrop = null }, "islands-preview-opaque.png")
            })
            {
                await ui.InvokeAsync(() =>
                {
                    panel.ScrollPart.Offset = 0;
                    ui.SetTheme(theme with { FontFamily = panel.Theme.FontFamily });
                    EditorHeaderSmoke.Move(ui, view.Canvas);
                }).WaitAsync(token);
                await CheckViewportAfterLayout(current =>
                {
                    var tree = view.FindHierarchyIsland().Child!; var inspector = view.FindInspectorIsland().Child!;
                    var geometry = ViewportBounds(current);
                    var frame = geometry.Frame;
                    Require(geometry == viewport && view.FindInspectorIsland().Reveal == 1 &&
                        tree.Bounds.X - frame.X == 16 &&
                        tree.Bounds.Y - frame.Y == 52 &&
                        frame.X + frame.Width - inspector.Bounds.X - inspector.Bounds.Width == 16 &&
                        tree.Bounds.Height < frame.Height / 2 &&
                        inspector.Bounds.Height < frame.Height && tree.CornerRadius == 8 && inspector.CornerRadius == 8,
                        "Floating panel geometry changed the viewport, margin, content height or reveal state.");
                    Require(tree.Backdrop == theme.PanelBackdrop && inspector.Backdrop == theme.PanelBackdrop &&
                        tree.Background == (theme.PanelBackdrop == null ? theme.Surface : Color.Transparent) &&
                        inspector.Background == (theme.PanelBackdrop == null ? theme.Surface : Color.Transparent) &&
                        ReferenceEquals(retainedText, Field(panel, (custom, "text")).Input),
                        "Panel material/fallback or retained property controls changed across themes.");
                });
                await Capture(name, true);
            }
            var titleBar = ((WindowFrame)ui.Root).DefaultTitleBar!;
            await ui.InvokeAsync(() =>
            {
                ui.SetTheme(Theme.Dark with { FontFamily = panel.Theme.FontFamily });
                ui.Focus(((EditorHierarchyView)view.FindHierarchy()!).Tree); EditorHeaderSmoke.Move(ui, view.Canvas);
            }).WaitAsync(token);
            await Until(() => titleBar.OverlayReveal == 0 && !ui.NeedsUpdate);
            await CheckViewportAfterLayout(current =>
                Require(ViewportBounds(current) == viewport && viewport.Canvas.Y < titleBar.Bounds.Y + titleBar.Bounds.Height,
                    "Idle chrome changed the full-area preview."));
            await Capture("viewport-chrome-idle.png", true);
            await ui.InvokeAsync(() => EditorHeaderSmoke.Move(ui, EditorHeaderSmoke.GetHeader(ui).BrandIcon)).WaitAsync(token);
            await Until(() => titleBar.OverlayReveal == 1 && !ui.NeedsUpdate);
            await CheckViewportAfterLayout(current => Require(ViewportBounds(current) == viewport, "Hover reframed the scene."));
            await Capture("viewport-chrome-hover.png", true);
            await ui.InvokeAsync(() => EditorHeaderSmoke.Move(ui, EditorHeaderSmoke.GetHeader(ui).Caption)).WaitAsync(token);
            await EditorHeaderSmoke.UntilAsync(ui, () => UiQaProbe.VisibleTooltip(ui) is Border { Child: Text captionHint } &&
                captionHint.Value.Contains(document.Read().Path!) && !ui.NeedsUpdate, token,
                () => EditorHeaderSmoke.Move(ui, EditorHeaderSmoke.GetHeader(ui).Caption));
            await Capture("viewport-caption-tooltip.png", true);
            await ui.InvokeAsync(() => EditorHeaderSmoke.Move(ui, view.Canvas)).WaitAsync(token);
            var footer = view.FindStatusBar()!;
            await Until(() => footer.Bar.OverlayReveal == 0 && titleBar.OverlayReveal == 0 && !ui.NeedsUpdate);
            await CheckViewportAfterLayout(current => Require(ViewportBounds(current) == viewport, "Idle status bar changed the full-area preview."));
            await Capture("viewport-status-idle.png", true);
            await ui.InvokeAsync(() => EditorHeaderSmoke.Move(ui, footer.Bar)).WaitAsync(token);
            await Until(() => footer.Bar.OverlayReveal == 1 && !ui.NeedsUpdate);
            await CheckViewportAfterLayout(current =>
                Require(ViewportBounds(current) == viewport && footer.Bar.Backdrop == footer.Theme.PanelBackdrop && footer.SummaryButton.Opacity == 1,
                    "Status hover reframed the scene or faded its foreground."));
            await Capture("viewport-status-hover.png", true);
            await Doc(DocumentCommand.Close);
            Require(runtime.Leases.Count == 1 && runtime.Leases.All(c => c.Reaped && c.ResourcesReleased) && engine.Builds.ProcessId == null,
                "Inspector preview retained a child or started a compiler.");
            var currentBytes = await File.ReadAllBytesAsync(source, token);
            Require(originalBytes.SequenceEqual(currentBytes), "Source fixture changed.");
            await ui.InvokeAsync(() => EditorHeaderSmoke.Click(ui, ((WindowFrame)ui.Root).DefaultTitleBar!.CloseButton)).WaitAsync(token);
            await window.Completion.WaitAsync(token);
            Require(owners.SetEquals([owner]), "Inspector notifications escaped its UI owner.");
            File.WriteAllText(Path.Combine(directory, "inspector.json"), JsonSerializer.Serialize(new
            {
                Passed = true, Captures = captures, TypedProperties = true, ActualComponentsOnly = true, ComponentActions = true,
                ResetProvenance = true, SemanticComponentActions = true, SharedHistory = true, DependencyRejection = true, SaveReopen = true, ThemeRetention = true,
                FocusedTransformRebound = true, RemovedTransformFocusedAddComponent = true,
                IconActions = true, Tooltips = true, ContextVisibility = true,
                FloatingIslands = true, StableViewport = true, PanelThemesAndOpaqueFallback = true,
                FullAreaViewport = true, HeaderHoverWithoutReframe = true, CaptionPathTooltip = true, StatusHoverWithoutReframe = true,
                Children = runtime.Leases.Count, CompilerStarted = false, SourceUnchanged = true, OwnerThread = owner, NotificationThreads = owners.ToArray()
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        finally { model.PropertyChanged -= Changed; }
        async Task CheckTransformReplacement(ComponentId transform)
        {
            var id = FieldAddress("transform", transform, "x");
            TextBox input = null!;
            InspectorProperty previousField = null!;
            await AfterLayout(() =>
            {
                input = Target<TextBox>(panel, id);
                previousField = FieldModel(model, transform, "x");
                return true;
            });
            await SetSemantic(id, "14");
            EditorInspectorViewModel? replacement = null;
            try
            {
                await AfterLayout(() =>
                {
                    Require(UiQaProbe.Focused(ui) == id && previousField.Value == "14", "Original X draft did not receive focus and input.");
                    replacement = new EditorInspectorViewModel(commands, preview);
                    replacement.Refresh(workspace.SelectedId);
                    var next = replacement.Fields.Single(field => field.Key == "x");
                    next.Value = "27";
                    panel.DataContext = replacement;
                    previousField.Value = "101";
                    return true;
                });
                await Until(() => !panel.ComponentListPart.IsInputBlocked && !ui.NeedsUpdate);
                await AfterLayout(() =>
                {
                    var next = replacement!.Fields.Single(field => field.Key == "x");
                    Require(ReferenceEquals(input, Target<TextBox>(panel, id)) && UiQaProbe.Focused(ui) == id &&
                        input.Value == "27", "Replacing the inspector lost the X editor, focus or replacement draft.");
                    UiQaProbe.Type(ui, id, "53");
                    Require(input.Value == "53" &&
                        next.Value == "53" && previousField.Value == "101", "Focused input did not edit only the replacement X field.");
                    return true;
                });
                await Capture("inspector-transform-rebound.png");
                await ui.InvokeAsync(() => replacement!.Refresh(empty)).WaitAsync(token);
                await AfterLayout(() => UiQaProbe.Target(ui, id).Status == UiSemanticTargetStatus.NotFound);
                await AfterLayout(() =>
                {
                    Require(input.IsDisposed && UiQaProbe.Focused(ui) == "editor.inspector.add-component",
                        "Removing the focused Transform did not return focus to Add Component.");
                    return true;
                });
                await Capture("inspector-transform-removed.png");
            }
            finally
            {
                await ui.InvokeAsync(() =>
                {
                    panel.DataContext = model;
                    model.Cancel();
                    replacement?.Dispose();
                });
            }
            await Until(() => !panel.ComponentListPart.IsInputBlocked && !ui.NeedsUpdate);
        }

        void Changed(object? sender, System.ComponentModel.PropertyChangedEventArgs args) => owners.Add(Environment.CurrentManagedThreadId);
        async Task Doc(DocumentCommand command, string path = "")
        {
            Trace("Document " + command + " " + path);
            await ui.InvokeAsync(() => documentModel.PathDraft = path).WaitAsync(token);
            await EditorHeaderSmoke.ClickActionAsync(ui, view, "file", "document." + command, token);
            await commands.Pending.WaitAsync(token); Require(commands.Read().Error == null, "Document command failed: " + commands.Read().Error);
            await Until(() => !commands.Read().Busy && ReferenceEquals(documentModel.Document?.Content?.Document, document.Read().Content?.Document));
        }
        // Inspector collections are live projections: resolve them on the UI owner thread, then act on the element.
        async Task ClickLazy(Func<Element> resolve)
        {
            Element element = null!;
            await ui.InvokeAsync(() => element = resolve()).WaitAsync(token);
            await Click(element);
        }
        async Task ClickSemantic(string id)
        {
            Trace("Click " + id);
            await UiQaProbe.ClickAfterLayoutAsync(window, () => panel.ScrollPart, id, token);
        }
        Task AfterLayout(Func<bool> operation) => UiQaProbe.AfterLayoutAsync(window, _ => operation(), token);
        async Task SetSemantic(string id, string value)
        {
            await ClickSemantic(id);
            await AfterLayout(() =>
            {
                UiQaProbe.SelectAll(ui, id);
                UiQaProbe.Route(ui, id, value.Length == 0
                    ? new(InputKind.KeyDown, Key: UiKey.Backspace) : new(InputKind.Text, Text: value));
                return true;
            });
        }
        async Task Click(Element element)
        {
            await ui.InvokeAsync(() =>
            {
                Trace("Click " + (element is Text label ? label.Value : element.AccessibleName) + " " + element.GetType().Name);
                panel.ScrollPart.BringIntoView(element.Bounds);
            }).WaitAsync(token);
            await Until(() => !ui.NeedsUpdate);
            await Until(() => element.IsEffectivelyEnabled && element.Bounds.Width > 0);
            await ui.InvokeAsync(() => EditorHeaderSmoke.Click(ui, element)).WaitAsync(token);
        }
        async Task Set(Element element, string value)
        {
            Trace("Set " + element.AccessibleName);
            await Click(element);
            await ui.InvokeAsync(() =>
            {
                ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.A, Control: true));
                ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Backspace));
                var lines = value.Split('\n');
                for (var index = 0; index < lines.Length; index++)
                {
                    if (index > 0) ui.HandleInput(new(InputKind.KeyDown, Key: UiKey.Enter));
                    if (lines[index].Length != 0) ui.HandleInput(new(InputKind.Text, Text: lines[index]));
                }
            }).WaitAsync(token);
            Require(element is TextBox box ? box.Value == value : ((RichTextEditor)element).Text == value, "Directed scalar text input was not delivered.");
        }
        Task CheckViewportAfterLayout(Action<IUiSession> check) => UiQaProbe.AfterLayoutAsync(window, current =>
        {
            check(current);
            return true;
        }, token);

        static (Rect Frame, Rect Canvas) ViewportBounds(IUiSession session)
        {
            var snapshot = session.CaptureSemantics();
            return (snapshot.Nodes.Single(node => node.Id == "editor.viewport.frame").Bounds,
                snapshot.Nodes.Single(node => node.Id == "editor.viewport.canvas").Bounds);
        }

        async Task Until(Func<bool> condition)
        {
            while (true)
            {
                var ready = false; await ui.InvokeAsync(() => ready = condition()).WaitAsync(token);
                if (ready) return;
                if (preview.Read().Error is { } error) throw new InvalidOperationException("Inspector preview failed.", error);
                await Task.Delay(10, token);
            }
        }
        async Task Capture(string name, bool frame = false)
        {
            Trace("Capture " + name);
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Presented(IUiSession current)
            {
                if (current.NeedsUpdate || frame && (view.Canvas.DrawnFrame is not { } shown || engine.Preview.Describe(shown)?.Document != preview.Read().Presented)) return;
                window.FramePresented -= Presented;
                try
                {
                    using var image = current.ReadbackOpenGLImage();
                    if (frame)
                    {
                        using var bitmap = SKBitmap.FromImage(image); var bounds = view.Canvas.ImageBounds; var count = 0;
                        for (var y = Math.Max(0, (int)(bounds.Y * current.Viewport.Scale)); y < Math.Min(bitmap.Height, (int)((bounds.Y + bounds.Height) * current.Viewport.Scale)) && count <= 50; y++)
                            for (var x = Math.Max(0, (int)(bounds.X * current.Viewport.Scale)); x < Math.Min(bitmap.Width, (int)((bounds.X + bounds.Width) * current.Viewport.Scale)) && count <= 50; x++)
                            { var pixel = bitmap.GetPixel(x, y); if (Math.Abs(pixel.Red - 204) <= 2 && Math.Abs(pixel.Green - 51) <= 2 && Math.Abs(pixel.Blue - 38) <= 2) count++; }
                        Require(count > 50, "The actual inspector preview did not draw the scene cube.");
                    }
                    using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                    using var output = File.Create(Path.Combine(directory, name)); data.SaveTo(output); captures.Add(name); done.TrySetResult();
                }
                catch (Exception error) { done.TrySetException(error); }
            }
            window.FramePresented += Presented; window.RequestFrame();
            try { await done.Task.WaitAsync(token); } finally { window.FramePresented -= Presented; }
        }
        void Trace(string text) => File.AppendAllText(Path.Combine(directory, "progress.log"), text + Environment.NewLine);
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
