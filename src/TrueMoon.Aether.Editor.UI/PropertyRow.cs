using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Painting;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>A clipped two-column inspector row; values are selectable read-only fields.</summary>
public sealed class PropertyRow : ElementList
{
    private readonly Grid _layout = new();
    internal TextBox ValueEditor { get; }

    public PropertyRow(string name, string value)
    {
        ValueEditor = new TextBox { Value = value, IsReadOnly = true, MinWidth = 0, AccessibleName = name };
        _layout.AddRow(GridLength.Star());
        _layout.AddColumn(GridLength.Star(45), maximum: 116);
        _layout.AddColumn(GridLength.Star(55));
        _layout.Cell(0, 0, new Text(name).WithRole(EditorViewStyle.PropertyName))
            .Cell(0, 1, ValueEditor);
        Add(_layout);
    }

    protected override Size MeasureCore(Size available, ITextLayoutService text)
    {
        _layout.Measure(available, text);
        return new(260, 36);
    }

    protected override void ArrangeCore(Rect area) => _layout.Arrange(area);
}
