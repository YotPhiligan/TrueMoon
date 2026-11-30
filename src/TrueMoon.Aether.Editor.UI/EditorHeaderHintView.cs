using TrueMoon.Argentis.Views;

namespace TrueMoon.Aether.Editor.UI;

// Local tooltip component: its string is display data, not a standalone presentation model.
internal sealed class EditorHeaderHintView : View<string>
{
    internal static readonly IFactory<EditorHeaderHintView, string> Factory =
        new Factory<EditorHeaderHintView, string>(static text => ViewCreation.Prepare(
            new EditorHeaderHintView(text), EditorHeaderHintViewStyle.Default));

    internal EditorHeaderHintView(string text) => Content(text, ui =>
        ui.Text(DataContext ?? "").Wrap().LineSpacing(2).Configure(label =>
        {
            label.MaxWidth = 560;
            label.AttachmentChanged += OnAttachment;

            void Synchronize() => label.Value = DataContext ?? "";
            void OnAttachment()
            {
                if (label.IsAttached)
                {
                    DataContextChanged += Synchronize;
                    Synchronize();
                }
                else DataContextChanged -= Synchronize;
            }
        }));
}
