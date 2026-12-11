using TrueMoon.Aether.Editor.UI;
using TrueMoon.Aether.Editor.UI.Documents;
using TrueMoon.Alloy.Rendering.Skia;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Runtime.Semantics;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Menus;
using TrueMoon.Argentis.Painting;

namespace TrueMoon.ManualTests.EditorUiConsumer;

internal static class HeaderContractProbe
{
    private const string SaveButtonId = "editor.header.save-scene";

    internal static void Run()
    {
        using var original = new HeaderModel("Original", UiSymbol.Save);
        using var replacement = new HeaderModel("Replacement", UiSymbol.File);
        var header = new EditorHeaderView(original);
        using var ui = IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend()).Create(header, new RasterUiTarget(), new UiViewport(1024, 100, 1));
        ui.Update();

        var save = header.SaveButton ?? throw new InvalidOperationException("The file group was not laid out.");
        Require(header.Caption.Value == original.Caption && save.Symbol == original.Save.Icon, "Initial model was not rendered.");
        ClickSave(ui, original);
        Require(original.SaveCommand.Calls == 1, "The original button command did not run once.");

        header.DataContext = replacement;
        ui.Update();
        Require(ReferenceEquals(save, header.SaveButton) && header.Caption.Value == replacement.Caption &&
            save.Symbol == replacement.Save.Icon && save.Tooltip == $"{replacement.Save.Description} · {Gestures.Save}",
            "The same button must display the replacement model's metadata.");
        ClickSave(ui, replacement);
        Require(original.SaveCommand.Calls == 1 && replacement.SaveCommand.Calls == 1,
            "Clicking after replacement must call only the replacement command once.");

        ui.Focus(save);
        SendKey(ui, UiKey.S, control: true);
        SendKey(ui, UiKey.Escape);
        SendKey(ui, UiKey.Enter, control: true);
        Require(original.DocumentShortcut is null && original.CancelCalls == 0 && original.Apply.Calls == 0 &&
            replacement.DocumentShortcut == DocumentCommand.Save && replacement.CancelCalls == 1 && replacement.Apply.Calls == 1,
            "Header input must reach the replacement model's public operations.");

        replacement.SaveCommand.Disable();
        ui.Update();
        Require(ui.FindSemanticTarget(ui.CaptureSemantics(), SaveButtonId).Status == UiSemanticTargetStatus.Disabled,
            "The header did not observe the external command's availability.");
        Console.WriteLine("HEADER_CONTRACT_VERIFIED");
    }

    private static void ClickSave(IUiSession ui, HeaderModel model)
    {
        var snapshot = ui.CaptureSemantics(includeAccessibleNames: true);
        var target = ui.FindSemanticTarget(snapshot, SaveButtonId);
        Require(target.Status == UiSemanticTargetStatus.Ready && target.Node?.AccessibleName == model.Save.Description,
            "The save button did not expose the current model's accessible name.");
        var bounds = target.Node!.VisibleBounds;
        var x = bounds.X + bounds.Width / 2;
        var y = bounds.Y + bounds.Height / 2;
        Require(ui.HandleSemanticInput(snapshot, SaveButtonId, new(InputKind.PointerDown, x, y)).Status == UiSemanticTargetStatus.Routed,
            "The save button did not receive pointer down.");
        ui.Update();
        Require(ui.HandleSemanticInput(ui.CaptureSemantics(), SaveButtonId, new(InputKind.PointerUp, x, y)).Input.Handled,
            "The save button did not handle pointer up.");
        ui.Update();
    }

    private static void SendKey(IUiSession ui, UiKey key, bool control = false) =>
        Require(ui.HandleInput(new(InputKind.KeyDown, Key: key, Control: control)).Handled, $"The header did not handle {key}.");

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class HeaderModel : ViewModel, IEditorHeaderViewModel
    {
        public HeaderModel(string caption, UiSymbol saveIcon)
        {
            Caption = caption;
            Save = new("Save", saveIcon, SaveCommand, Gestures.Save, caption + " save");
            DocumentCommands = new Dictionary<DocumentCommand, IUiCommand> { [DocumentCommand.Save] = SaveCommand };
            MenuGroups = [new("file", "File", [new("file.save", Save.Label, Save.Command, Save.Icon)])];
        }

        private readonly EditorUiAction _otherAction = new("Other", UiSymbol.Info, new CountingCommand());
        public string Caption { get; }
        public string CaptionDescription => Caption;
        public IReadOnlyList<MenuGroup> MenuGroups { get; }
        public IUiCommand RunCommand => Run.Command;
        public IReadOnlyDictionary<EditorCommand, IUiCommand> RuntimeCommands { get; } =
            new Dictionary<EditorCommand, IUiCommand>();
        public IReadOnlyDictionary<DocumentCommand, IUiCommand> DocumentCommands { get; }
        public EditorUiAction Run => _otherAction;
        public EditorUiAction Pause => _otherAction;
        public EditorUiAction Stop => _otherAction;
        public EditorUiAction Open => _otherAction;
        public EditorUiAction Save { get; }
        public EditorUiAction Undo => _otherAction;
        public EditorUiAction Redo => _otherAction;
        public IUiCommand ApplyCommand => Apply;
        public CountingCommand SaveCommand { get; } = new();
        public CountingCommand Apply { get; } = new();
        public int CancelCalls { get; private set; }
        public DocumentCommand? DocumentShortcut { get; private set; }

        public bool TryCancel()
        {
            CancelCalls++;
            return true;
        }

        public bool DispatchDocumentShortcut(DocumentCommand command)
        {
            DocumentShortcut = command;
            return true;
        }

        public void Dispose() { }
    }

    private sealed class CountingCommand : IUiCommand
    {
        public bool CanExecute { get; private set; } = true;
        public event Action? CanExecuteChanged;
        public int Calls { get; private set; }

        public void Execute()
        {
            if (CanExecute) Calls++;
        }

        public void Disable()
        {
            CanExecute = false;
            CanExecuteChanged?.Invoke();
        }
    }
}
