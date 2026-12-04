using TrueMoon.Argentis;
using Xunit;

namespace TrueMoon.Alloy.Tests;

public sealed class UiSemanticIdTests
{
    [Fact]
    public void CreatePreservesReadableAddressesAtTheLengthLimit()
    {
        var key = new string('x', 122);
        Assert.Equal("editor.scene.entity.green-cube", UiSemanticId.Create("editor.scene.entity", "green-cube"));
        Assert.Equal("items." + key, UiSemanticId.Create("items", key));
    }

    [Fact]
    public void CreatePreservesLegacyHashesForUnicodeLongKeysAndRepeatedNames()
    {
        Assert.Equal("items-encoded.4860A52A4D037A426E6DC09E20CCA20381236767811979652BBC3A767FAA4DF8",
            UiSemanticId.Create("items", new string('x', 123)));
        Assert.Equal("editor.properties.value-encoded.B44091B709EE650087E64A4ADEEF9135D5250DC0604DFDA8312ACF19FBFBBE0A",
            UiSemanticId.Create("editor.properties.value", "0.масса"));
        Assert.Equal("editor.properties.value-encoded.A362A0B1E33778D21B75F0FD522F030B9180FC2CAB6004A0BD4BF4B4BB0ACA8F",
            UiSemanticId.Create("editor.properties.value", "1.масса"));
    }

    [Fact]
    public void CreateRejectsPrefixesThatCannotProduceAValidAddress()
    {
        Assert.Throws<ArgumentException>("prefix", () => UiSemanticId.Create("bad prefix", "key"));
        Assert.Throws<ArgumentException>("prefix", () => UiSemanticId.Create(new string('p', 56), "ключ"));
        var prefix = new string('p', 55);
        using var element = new Text { SemanticId = UiSemanticId.Create(prefix, "ключ") };
        Assert.Equal(128, element.SemanticId!.Length);
    }
}
