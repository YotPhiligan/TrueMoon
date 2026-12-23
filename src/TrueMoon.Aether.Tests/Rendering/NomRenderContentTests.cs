using TrueMoon.Aether.Nom;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Builds;
using TrueMoon.Dependencies;
using TrueMoon.Nom;
using Xunit;

namespace TrueMoon.Aether.Tests.Rendering;

public sealed class NomRenderContentTests
{
    [Fact]
    public async Task PreparedCatalogRetainsOldRevisionsAcrossBatchesAndReopen()
    {
        var root = Path.Combine(Path.GetTempPath(), "aether-nom-" + Guid.NewGuid().ToString("N"));
        var project = Guid.NewGuid();
        var storeId = Guid.NewGuid();
        var source = Guid.NewGuid();
        await using var app = App.Build(context =>
        {
            context.UseNom();
            context.UseAetherNomContent();
        });
        await app.StartAsync();
        try
        {
            var factory = app.Services.Resolve<IFactory<IProjectAssetStore, OpenAssetStoreArguments>>()!;
            var bridge = app.Services.Resolve<NomModelContent>()!;
            var entries = Enumerable.Range(0, 257).Select(i => Entry(Guid.NewGuid(), (byte)i)).ToArray();
            var pixels = Enumerable.Repeat((byte)255, 64 * 64 * 4).ToArray();
            var normals = new NormalTextureDefinition(64, 64, pixels);
            var surface = new SurfaceTextureDefinition(64, 64, pixels);
            entries[1] = new(normals.CreateKey(project, entries[1].Key.AssetId), normals);
            entries[2] = new(surface.CreateKey(project, entries[2].Key.AssetId), surface);
            var first = new GameBuildRenderContent(project, entries);
            string[] old;
            await using (var store = factory.Create(new(root, project, storeId, AssetStoreOpenMode.Create))!)
            {
                old = (await bridge.PublishRenderContentAsync(store, source, first, store.ContentGeneration)).ToArray();
                Assert.Equal(2, old.Length);
                var generation = store.ContentGeneration;
                var again = await bridge.PublishRenderContentAsync(store, source, first, generation);
                Assert.Equal(old, again.ToArray());
                Assert.Equal(generation, store.ContentGeneration);
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    bridge.PublishRenderContentAsync(store, source, first, generation - 1));
                await Assert.ThrowsAsync<InvalidDataException>(() =>
                    bridge.PublishRenderContentAsync(store, Guid.NewGuid(), first, generation));
                var other = Guid.NewGuid();
                var texture = new BaseColorTextureDefinition(1, 1, [1, 2, 3, 255]);
                var foreign = new GameBuildRenderContent(other, [new(texture.CreateKey(other, Guid.NewGuid()), texture)]);
                await Assert.ThrowsAsync<InvalidDataException>(() =>
                    bridge.PublishRenderContentAsync(store, source, foreign, generation));
                Assert.Equal(generation, store.ContentGeneration);
            }
            await using (var store = factory.Create(new(root, project, storeId, AssetStoreOpenMode.Open))!)
            {
                entries[0] = Entry(entries[0].Key.AssetId, 42);
                var next = new GameBuildRenderContent(project, entries);
                var updated = await bridge.PublishRenderContentAsync(store, source, next, store.ContentGeneration);
                Assert.Equal(first.AssetKeys.ToArray(), (await bridge.CaptureSnapshotsAsync(store, old)).AssetKeys.ToArray());
                Assert.Equal(next.AssetKeys.ToArray(), (await bridge.CaptureSnapshotsAsync(store, updated)).AssetKeys.ToArray());
                await Assert.ThrowsAsync<InvalidDataException>(() => bridge.CaptureSnapshotsAsync(store, [.. old, .. updated]));
            }
        }
        finally
        {
            await app.StopAsync();
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        RenderAssetEntry Entry(Guid id, byte value)
        {
            var texture = new BaseColorTextureDefinition(1, 1, [value, 1, 2, 255]);
            return new(texture.CreateKey(project, id), texture);
        }
    }
}
