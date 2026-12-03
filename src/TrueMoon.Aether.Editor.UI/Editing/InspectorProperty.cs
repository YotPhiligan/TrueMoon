using TrueMoon.Argentis.Bindings;
using System.Globalization;
using TrueMoon.Aether.Scenes;
using TrueMoon.Argentis;

namespace TrueMoon.Aether.Editor.UI.Editing;

/// <summary>Typed scalar draft and provenance, independent of controls, rendering and themes.</summary>
public class InspectorProperty : Bindable
{
    private readonly Action _verifyOwner;
    private string _value = "", _original = "", _error = "", _source = "";
    private bool _null, _originalNull, _reset, _local, _enabled;
    internal InspectorProperty(ComponentId component, ComponentPropertySchema schema, string label, Action verifyOwner)
    { ComponentId = component; Schema = schema; Label = label; _verifyOwner = verifyOwner; }

    /// <summary>Creates a field with an effective value and a clean draft on the current UI owner thread.</summary>
    /// <param name="component">Occurrence displayed by the inspector.</param>
    /// <param name="schema">Scalar type and nullability of the field.</param>
    /// <param name="label">Display label.</param>
    /// <param name="value">Effective value that the draft starts from.</param>
    /// <param name="isEditable">Whether the inspector may edit the field.</param>
    /// <param name="sourceText">Display text for the provenance of the effective value.</param>
    /// <param name="isLocal">Whether the effective value is an explicit local override.</param>
    public InspectorProperty(ComponentId component, ComponentPropertySchema schema, string label, PropertyValue value,
        bool isEditable = true, string sourceText = "", bool isLocal = false)
        : this(component, schema ?? throw new ArgumentNullException(nameof(schema)),
            label ?? throw new ArgumentNullException(nameof(label)), CaptureOwnerThread())
    {
        Initialize(value, isEditable, sourceText, isLocal);
    }

    private protected static Action CaptureOwnerThread()
    {
        var thread = Environment.CurrentManagedThreadId;
        return () =>
        {
            if (Environment.CurrentManagedThreadId != thread)
                throw new InvalidOperationException("The inspector field requires its UI owner thread.");
        };
    }

    private protected void Initialize(PropertyValue value, bool isEditable, string sourceText, bool isLocal)
    {
        ArgumentNullException.ThrowIfNull(sourceText);
        if (value.Kind != Kind && !(IsNullable && value.Kind == PropertyValueKind.Null))
            throw new ArgumentException("The effective value does not satisfy the property schema.", nameof(value));
        SetBaseline(value, sourceText, isLocal);
        _enabled = isEditable;
    }

    /// <summary>Gets the component occurrence addressed by this field.</summary>
    public ComponentId ComponentId { get; internal set; }
    /// <summary>Gets the exact property contract.</summary>
    public ComponentPropertySchema Schema { get; }
    /// <summary>Gets the persistent property key.</summary>
    public string Key => Schema.Id;
    /// <summary>Gets the presentation label.</summary>
    public string Label { get; }
    internal bool IsRenderReference { get; init; }
    internal bool IsLayerMask { get; init; }
    internal bool DisplayNumberInDegrees { get; init; }
    /// <summary>Gets the scalar kind, independent of an explicit null value.</summary>
    public PropertyValueKind Kind => Schema.Kind;
    /// <summary>Gets whether explicit null is accepted.</summary>
    public bool IsNullable => Schema.IsNullable;
    /// <summary>Gets/sets a draft. Strings use LF for presentation; untouched committed text is never rewritten.</summary>
    public string Value
    {
        get => _value;
        set
        {
            ArgumentNullException.ThrowIfNull(value); _verifyOwner();
            if (_value == value && !_reset) return;
            _value = value; _reset = false; OnPropertyChanged(nameof(Value)); OnPropertyChanged(nameof(BooleanValue)); DraftChanged();
        }
    }
    /// <summary>Gets/sets a Boolean without parsing localized labels.</summary>
    public bool BooleanValue
    {
        get => _value == "true";
        set { if (Kind != PropertyValueKind.Boolean) throw new InvalidOperationException("This property is not Boolean."); Value = value ? "true" : "false"; }
    }
    /// <summary>Gets/sets explicit null, distinct from inheritance or the empty string.</summary>
    public bool IsNull
    {
        get => _null;
        set
        {
            _verifyOwner(); if (value && !IsNullable) throw new InvalidOperationException("The property is not nullable.");
            if (_null == value && !_reset) return;
            _null = value; _reset = false; OnPropertyChanged(nameof(IsNull)); DraftChanged();
        }
    }
    /// <summary>Gets whether this field is a changed draft or pending inheritance reset.</summary>
    public bool HasDraft => _reset || _value != _original || _null != _originalNull;
    /// <summary>Gets whether applying will remove the instance value.</summary>
    public bool IsReset => _reset;
    /// <summary>Gets whether an explicit local value or pending draft can be reset.</summary>
    public bool CanReset => _enabled && (_local || HasDraft);
    /// <summary>Gets whether an editor can accept input now.</summary>
    public bool CanWrite => _enabled && !_null && !_reset;
    /// <summary>Gets whether nullable controls are currently editable.</summary>
    public bool CanChangeNull => _enabled && !_reset;
    /// <summary>Gets effective-value provenance or a pending reset description.</summary>
    public string SourceText => _reset ? "Будет сброшено к наследуемому значению" : _source;
    /// <summary>Gets the field-local validation diagnostic.</summary>
    public string Error => _error;
    /// <summary>Gets whether a diagnostic is present.</summary>
    public bool HasError => _error.Length != 0;
    internal event Action<InspectorProperty>? Changed;
    internal readonly record struct DraftState(string Value, bool IsNull, bool IsReset);
    internal DraftState CaptureDraft() => new(_value, _null, _reset);
    internal void RestoreDraft(DraftState state)
    {
        _verifyOwner(); _value = state.Value; _null = state.IsNull; _reset = state.IsReset;
        OnPropertyChanged(nameof(Value)); OnPropertyChanged(nameof(BooleanValue)); OnPropertyChanged(nameof(IsNull)); DraftChanged();
    }
    internal void Enable(bool enabled)
    { if (_enabled == enabled) return; _enabled = enabled; OnPropertyChanged(nameof(CanWrite)); OnPropertyChanged(nameof(CanChangeNull)); OnPropertyChanged(nameof(CanReset)); }
    internal void Load(PropertyValue value, string source, bool local)
    {
        var oldValue = Value; var oldBoolean = BooleanValue; var oldNull = IsNull;
        var oldDraft = HasDraft; var oldReset = IsReset; var oldSource = SourceText;
        var oldWrite = CanWrite; var oldChangeNull = CanChangeNull; var oldCanReset = CanReset;
        SetBaseline(value, source, local);
        // Reusing fields across selection/history must not enqueue reads for unchanged presentation values.
        if (oldValue != Value) OnPropertyChanged(nameof(Value));
        if (oldBoolean != BooleanValue) OnPropertyChanged(nameof(BooleanValue));
        if (oldNull != IsNull) OnPropertyChanged(nameof(IsNull));
        if (oldDraft != HasDraft) OnPropertyChanged(nameof(HasDraft));
        if (oldReset != IsReset) OnPropertyChanged(nameof(IsReset));
        if (oldSource != SourceText) OnPropertyChanged(nameof(SourceText));
        if (oldWrite != CanWrite) OnPropertyChanged(nameof(CanWrite));
        if (oldChangeNull != CanChangeNull) OnPropertyChanged(nameof(CanChangeNull));
        if (oldCanReset != CanReset) OnPropertyChanged(nameof(CanReset));
        SetError("");
    }
    private void SetBaseline(PropertyValue value, string source, bool local)
    {
        _value = _original = DisplayNumberInDegrees
            ? TransformField.ToDegrees(value.GetNumber()).ToString("G15", CultureInfo.InvariantCulture)
            : Format(value).ReplaceLineEndings("\n");
        _null = _originalNull = value.Kind == PropertyValueKind.Null; _reset = false; _source = source; _local = local;
    }
    internal void Reset()
    { _verifyOwner(); if (!CanReset) return; _reset = true; OnPropertyChanged(nameof(IsReset)); DraftChanged(); }
    private void DraftChanged()
    {
        OnPropertyChanged(nameof(HasDraft)); OnPropertyChanged(nameof(IsReset)); OnPropertyChanged(nameof(SourceText)); OnPropertyChanged(nameof(CanWrite)); OnPropertyChanged(nameof(CanChangeNull)); OnPropertyChanged(nameof(CanReset)); Changed?.Invoke(this);
    }
    internal bool TryValue(out PropertyValue value)
    {
        value = default; string error = "";
        if (_reset) { SetError(""); return true; }
        if (_null) { if (!IsNullable) error = "Null недопустим"; }
        else switch (Kind)
        {
            case PropertyValueKind.Boolean:
                if (bool.TryParse(Value, out var boolean)) value = PropertyValue.From(boolean); else error = "Выберите true или false";
                break;
            case PropertyValueKind.Integer when IsLayerMask:
                if (uint.TryParse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var mask)) value = PropertyValue.From((long)mask);
                else error = "Введите маску слоёв от 0 до 4294967295";
                break;
            case PropertyValueKind.Integer:
                if (long.TryParse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer)) value = PropertyValue.From(integer);
                else error = "Введите целое Int64"; break;
            case PropertyValueKind.Number:
                if (double.TryParse(Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number))
                {
                    value = PropertyValue.From(DisplayNumberInDegrees ? TransformField.ToRadians(number) : number);
                    if (this is TransformField transform && !transform.AcceptsNumber(number))
                        error = transform.IsScale ? "Масштаб должен быть > 0" : "Введите конечное число с точкой";
                }
                else error = "Введите конечное число с точкой"; break;
            case PropertyValueKind.String:
                if (Value.Length > PropertyValue.MaximumStringLength) error = "Не более 4096 символов";
                else if (!ValidUtf16(Value)) error = "Некорректная Unicode-строка";
                else value = PropertyValue.From(Value);
                break;
            default: error = "Нет редактора для этого типа"; break;
        }
        SetError(error); return error.Length == 0;
    }
    internal void SetError(string value)
    { if (_error == value) return; _error = value; OnPropertyChanged(nameof(Error)); OnPropertyChanged(nameof(HasError)); }
    internal static string Format(PropertyValue value) => value.Kind switch
    {
        PropertyValueKind.Boolean => value.GetBoolean() ? "true" : "false",
        PropertyValueKind.Integer => value.GetInteger().ToString(CultureInfo.InvariantCulture),
        PropertyValueKind.Number => value.GetNumber().ToString("R", CultureInfo.InvariantCulture),
        PropertyValueKind.String => value.GetString(), _ => ""
    };
    private static bool ValidUtf16(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i])) { if (++i >= text.Length || !char.IsLowSurrogate(text[i])) return false; }
            else if (char.IsLowSurrogate(text[i])) return false;
        }
        return true;
    }
}
