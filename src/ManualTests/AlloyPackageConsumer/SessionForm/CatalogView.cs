using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TrueMoon.Argentis;
using TrueMoon.Argentis.Bindings;
using TrueMoon.Argentis.Input;
using TrueMoon.Argentis.Layout;
using TrueMoon.Argentis.Resources;
using TrueMoon.Argentis.Views;

namespace SessionForm;

public sealed class CatalogViewModel : ViewModel
{
    public static readonly UiImageKey TexturePreview = new("pa6.preview.texture");
    public static readonly UiImageKey MeshPreview = new("pa6.preview.mesh");
    private readonly CatalogEntry[] _entries;
    private string _filter = "";
    private int? _selectedId;

    public CatalogViewModel(int count)
    {
        _entries = Enumerable.Range(0, count).Select(id => new CatalogEntry(id, Select)).ToArray();
        Items = new(_entries);
    }

    public CatalogItems Items { get; }
    public CatalogEntry Entry(int id) => _entries[id];
    public int? SelectedId => _selectedId;
    public string SelectionLabel => _selectedId is { } id ? _entries[id].Name : "No resource selected";
    public UiImageKey? PreviewKey => _selectedId is { } id ? id % 2 == 0 ? TexturePreview : MeshPreview : null;

    public string Filter
    {
        get => _filter;
        set
        {
            if (!SetProperty(ref _filter, value)) return;
            Items.ReplaceWith(_entries.Where(Matches));
        }
    }

    private bool Matches(CatalogEntry entry) => entry.Name.Contains(_filter, StringComparison.OrdinalIgnoreCase);

    private void Select(int id)
    {
        if (!Matches(_entries[id]) || !SetProperty(ref _selectedId, id, nameof(SelectedId))) return;
        OnPropertyChanged(nameof(SelectionLabel));
        OnPropertyChanged(nameof(PreviewKey));
    }
}

public sealed class CatalogItems(IEnumerable<CatalogEntry> entries) : ObservableCollection<CatalogEntry>(entries)
{
    internal void ReplaceWith(IEnumerable<CatalogEntry> entries)
    {
        CheckReentrancy();
        Items.Clear();
        foreach (var entry in entries) Items.Add(entry);
        OnPropertyChanged(new(nameof(Count)));
        OnPropertyChanged(new("Item[]"));
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
    }
}

public sealed class CatalogEntry : ViewModel
{
    private string _name;

    internal CatalogEntry(int id, Action<int> select)
    {
        Id = id;
        _name = FormattableString.Invariant($"{(id % 2 == 0 ? "Texture" : "Mesh")} {id:D4}");
        SemanticId = FormattableString.Invariant($"pa6.entry.{id}");
        Select = new DelegateUiCommand(() => select(id));
    }

    public int Id { get; }
    public string SemanticId { get; }
    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public IUiCommand Select { get; }
}

public sealed class CatalogView : View<CatalogViewModel>
{
    public const float RowHeight = 28;

    public CatalogView(CatalogViewModel model, bool virtualized, Action rowCreated)
    {
        Content(model, ui =>
        {
            Element rows = virtualized
                ? ui.Create<VirtualizingStack>().Spacing(0)
                    .Configure(stack => stack.EstimatedRowHeight = RowHeight)
                    .BindVirtualizedItems(model.Items, CreateRow, static entry => entry.Id, Rebind).Element
                : ui.VStack().Spacing(0)
                    .BindItems(model.Items, CreateRow, static entry => entry.Id, Rebind).Element;

            return ui.Grid().WithRows("Auto, *").WithColumns("*, 200")
                .Cell(0, 0, ui.VStack(ui.Text("Filter resources"),
                    ui.TextBox().BindValueTwoWay(static data => data.Filter)
                        .AccessibleName("Filter resources").SemanticId("pa6.filter").Named("Filter")))
                .Cell(1, 0, ui.ScrollViewer(rows).Height(392).Named("CatalogScroll"))
                .Cell(1, 1, ui.VStack(
                    ui.Text().BindText(static data => data.SelectionLabel),
                    ui.Image().BindImageKey(static data => data.PreviewKey).Width(96).Height(96).Named("CatalogPreview")))
                .Element;
        });

        Element CreateRow(CatalogEntry entry)
        {
            rowCreated();
            return new CatalogRowView(entry);
        }

        static void Rebind(Element row, CatalogEntry entry) => ((CatalogRowView)row).DataContext = entry;
    }

    private sealed class CatalogRowView : View<CatalogEntry>
    {
        internal CatalogRowView(CatalogEntry entry)
        {
            Content(entry, ui => ui.Button()
                .Bind(Text.ValueProperty, static data => data.Name)
                .Bind(UiProperties.SemanticId, static data => data.SemanticId)
                .WithCommand(static data => data.Select)
                .Height(RowHeight).Element);
        }
    }
}
