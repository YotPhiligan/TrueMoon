using TrueMoon.Argentis.Painting;

namespace TrueMoon.Alloy.Runtime;

/// <summary>Optional surface support for catalog icons and images. Called on the session owner thread.</summary>
public interface IUiResourceDecoder
{
    /// <summary>Validates and prepares a contour for this surface. Returns false for an invalid path.</summary>
    bool PrepareIcon(VectorIcon icon);

    /// <summary>Decodes image data or returns null for unrecognized or invalid data.</summary>
    /// <remarks>Each successful call transfers a new owned source to the caller.</remarks>
    IImageSource? DecodeImage(ReadOnlySpan<byte> encoded);
}
