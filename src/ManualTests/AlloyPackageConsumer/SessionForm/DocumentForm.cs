using System.ComponentModel;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Views;

namespace SessionForm;

public sealed class DocumentModel : INotifyPropertyChanged
{
    private string _name = "Untitled";
    public string Name
    {
        get => _name;
        set
        {
            if (_name == value) return;
            _name = value;
            PropertyChanged?.Invoke(this, new(nameof(Name)));
        }
    }

    public string? SavedName { get; private set; }
    public bool ConfirmClose { get; private set; }
    public void ShowConfirmation(bool visible)
    {
        ConfirmClose = visible;
        PropertyChanged?.Invoke(this, new(nameof(ConfirmClose)));
    }
    public DocumentModel() => Save = new DelegateUiCommand(() => SavedName = Name);
    public IUiCommand Save { get; }
    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class DocumentForm : View<DocumentModel>
{
    public DocumentForm(DocumentModel model) => Content(model, ui => ui.VStack(
        ui.Text("Document name"),
        ui.TextBox().Named("NameEditor").BindValueTwoWay(data => data.Name),
        ui.Button("Close").Named("CloseButton").OnClick(() => DataContext?.ShowConfirmation(true)),
        ui.Button("Save").Named("SaveButton").Tooltip("Save the document name")
            .WithCommand(data => data.Save),
        ui.HStack(ui.Button("Discard").Named("Discard").OnClick(() =>
            {
                if (DataContext is { } data) { data.Name = data.SavedName ?? ""; data.ShowConfirmation(false); }
            }),
            ui.Button("Cancel").Named("Cancel").OnClick(() => DataContext?.ShowConfirmation(false)))
            .Bind(UiProperties.Visible, data => data.ConfirmClose)
            .WithDialogFocus(() => this.GetRequiredPart<Button>("Cancel"), () => DataContext?.ShowConfirmation(false))));
}
