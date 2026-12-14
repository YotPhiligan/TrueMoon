using TrueMoon.Argentis.Localization;

namespace TrueMoon.Aether.Editor.UI;

/// <summary>Resource catalogs supplied by the Aether editor UI.</summary>
public static class EditorUiResources
{
    internal static readonly UiTextKey File = new("editor.menu.file");
    internal static readonly UiTextKey View = new("editor.menu.view");
    internal static readonly UiTextKey NewScene = new("editor.document.new");
    internal static readonly UiTextKey OpenScene = new("editor.document.open");
    internal static readonly UiTextKey SaveScene = new("editor.document.save");
    internal static readonly UiTextKey SaveSceneAs = new("editor.document.saveAs");
    internal static readonly UiTextKey CloseScene = new("editor.document.close");
    internal static readonly UiTextKey CancelFileOperation = new("editor.menu.file.cancel");
    internal static readonly UiTextKey Exit = new("editor.menu.file.exit");
    internal static readonly UiTextKey SaveHint = new("editor.document.save.hint");
    internal static readonly UiTextKey SaveDisabledHint = new("editor.document.save.disabledHint");

    /// <summary>The editor's English and Russian translations, with Russian as the initial and fallback culture.</summary>
    public static UiLocalizationCatalog Localization { get; } =
        UiLocalizationCatalog.FromJson("ru", ("en", ReadCatalog("en")), ("ru", ReadCatalog("ru")));

    /// <summary>The standard editor window's combined Argentis and Aether translations.</summary>
    public static UiLocalizationCatalog WindowLocalization { get; } = UiLocalizationCatalog.Compose("ru",
        ("Argentis", UiTextResources.Framework), ("Aether.Editor", Localization));

    private static string ReadCatalog(string language)
    {
        using var stream = typeof(EditorUiResources).Assembly.GetManifestResourceStream($"AetherEditor.Catalog.{language}.json")
            ?? throw new InvalidOperationException($"Missing editor translation catalog '{language}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
