using System.Collections.Immutable;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Builds;
using TrueMoon.Nom;
using TrueMoon.Nom.Catalog;
using TrueMoon.Nom.Resources;

namespace TrueMoon.Aether.Nom;

public sealed partial class NomModelContent
{
    /// <summary>Publishes a complete prepared render catalog and retains its exact snapshot set.</summary>
    /// <remarks>Each changed batch commits independently. Publish the set to consumers only after success.
    /// On failure retry against the current generation. Existing snapshots remain owned by the caller.
    /// Use a dedicated source for generated entries. References remain in the canonical definitions.</remarks>
    /// <param name="store">Borrowed open authoring store.</param>
    /// <param name="sourceId">Stable owner for these asset IDs.</param>
    /// <param name="content">Previously validated complete build input.</param>
    /// <param name="expectedGeneration">Expected store generation before the first write.</param>
    /// <param name="token">Cancellation between transactions and during reads.</param>
    /// <param name="batchSize">At most the configured Nom row limit.</param>
    /// <returns>Pass all IDs together to CaptureSnapshotsAsync.</returns>
    public async Task<ImmutableArray<string>> PublishRenderContentAsync(IProjectAssetStore store, Guid sourceId,
        GameBuildRenderContent content, long expectedGeneration, CancellationToken token = default, int batchSize = MaximumRoots)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(content);
        if (sourceId == Guid.Empty) throw new ArgumentException("Specify a source identity.", nameof(sourceId));
        if (batchSize is < 1 or > MaximumRoots) throw new ArgumentOutOfRangeException(nameof(batchSize));
        if (content.AssetKeys[0].ProjectId != store.ProjectId)
            throw new InvalidDataException("Render content belongs to another project.");
        token.ThrowIfCancellationRequested();
        CheckGeneration();
        // ReadAsync is for small catalogs. Eight maximum-sized records fit one detached query page.
        var requested = content.AssetKeys.Select(k => k.AssetId).ToHashSet();
        var owners = new Dictionary<Guid, AssetRecord>();
        AssetPageCursor? cursor = null;
        do
        {
            var page = await store.QueryAssetsAsync(new(IncludeDeleted: true), cursor, 8, token).ConfigureAwait(false);
            foreach (var item in page.Items)
                if (requested.Contains(item.Id)) owners.Add(item.Id, item);
            cursor = page.Next;
        } while (cursor != null && owners.Count < requested.Count);
        var versions = new Dictionary<Guid, AssetResourceVersion>();
        var pending = new List<RenderAssetEntry>();
        foreach (var entry in content.Entries)
        {
            token.ThrowIfCancellationRequested();
            var key = entry.Key;
            if (owners.TryGetValue(key.AssetId, out var owner))
            {
                if (owner.Source != sourceId || owner.Kind != key.KindId)
                    throw new InvalidDataException($"Render asset {key.AssetId:D} belongs to another source or kind.");
                var current = await store.FindResourceAsync(key.AssetId).ConfigureAwait(false);
                if (current != null && current.Digest == key.Revision.ToString())
                {
                    versions.Add(key.AssetId, current);
                    continue;
                }
            }
            pending.Add(entry);
        }
        foreach (var batch in pending.Chunk(batchSize))
        {
            token.ThrowIfCancellationRequested();
            var specs = new List<AssetResourceWrite>(batch.Length);
            var streams = new Dictionary<Guid, Stream>();
            try
            {
                foreach (var entry in batch)
                {
                    var bytes = RenderContentCodec.Encode(entry.Definition);
                    var key = entry.Key;
                    var asset = new AssetRecord(key.AssetId, sourceId, key.KindId, $"render/{key.AssetId:N}", []);
                    specs.Add(new(asset, bytes.Length, key.Revision.ToString(), bytes.Length));
                    streams.Add(key.AssetId, new MemoryStream(bytes, writable: false));
                }
                var ticket = await store.ReserveResourcesAsync(expectedGeneration, specs,
                    GameBuildRenderContent.MaximumBytes, token).ConfigureAwait(false);
                var receipt = await store.PublishResourcesAsync(ticket, streams, token).ConfigureAwait(false);
                expectedGeneration = receipt.Generation;
                foreach (var version in receipt.Resources) versions.Add(version.AssetId, version);
            }
            finally
            {
                foreach (var stream in streams.Values) stream.Dispose();
            }
        }

        // Freeze after the last write. Canonical grouping is independent of which heads changed.
        var ids = ImmutableArray.CreateBuilder<string>();
        foreach (var group in content.AssetKeys.Chunk(MaximumRoots))
        {
            CheckGeneration();
            var roots = group.Select(k => versions[k.AssetId]).ToArray();
            var manifest = await store.CreateSnapshotAsync(roots, MaximumRoots, token).ConfigureAwait(false);
            ids.Add(manifest.Id);
        }
        CheckGeneration();
        return ids.ToImmutable();

        void CheckGeneration()
        {
            if (store.ContentGeneration != expectedGeneration)
                throw new InvalidOperationException("Nom content generation changed during render publication.");
        }
    }
}
