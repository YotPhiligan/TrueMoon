namespace TrueMoon.Configuration;

// Each operation sees one published generation. Decode copies so callers cannot mutate the snapshot.
internal sealed class ProfileSection(string name, Func<BoundConfigurationSnapshot> current) : IConfigurationSection
{
    private readonly Dictionary<string, (ConfigurationKey Field, int Index)> _keys = new(StringComparer.OrdinalIgnoreCase);
    public string Name => name;
    internal void Add(string key, ConfigurationKey field, int index) => _keys.Add(key, (field, index));
    internal bool Contains(string key) => _keys.ContainsKey(key);
    public bool Exist(string key) => _keys.TryGetValue(key, out var entry) &&
        current().Observations[entry.Index].State != ConfigurationReadState.Missing;

    public void Set<T>(string key, T? value) =>
        throw new InvalidOperationException("Profile settings are read-only. Use IConfigurationWriter and reload.");

    private static object? Decode(ConfigurationKey key, System.Text.Json.JsonElement value)
    {
        try { return key.Codec is { } codec ? codec.Read(value) : ConfigurationCodecs.Read(key.ValueType, value); }
        catch (Exception) { throw ConfigurationMetadata.Error("InvalidValue", key.Path); }
    }

    public bool TryGetValue<T>(string key, out T? value)
    {
        value = default;
        if (!_keys.TryGetValue(key, out var entry) || current().Observations[entry.Index].Value is not { } raw)
            return false;
        if (typeof(T) != typeof(object) && typeof(T) != entry.Field.ValueType) return false;
        value = (T?)Decode(entry.Field, raw);
        return true;
    }

    public T? Get<T>(string key)
    {
        if (TryGetValue<T>(key, out var value)) return value;
        if (Exist(key)) throw ConfigurationMetadata.Error("TypeMismatch", _keys[key].Field.Path);
        return default;
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Get<T>(key));
    }

    public IReadOnlyList<(string key, object? value)> GetList()
    {
        var snapshot = current();
        var result = new List<(string, object?)>();
        foreach (var (key, entry) in _keys)
            if (snapshot.Observations[entry.Index].Value is { } raw)
                result.Add((key, Decode(entry.Field, raw)));
        return result;
    }

    public IReadOnlyList<string> GetKeys() => GetList().Select(item => item.key).ToArray();
    public IReadOnlyList<object?> GetValues() => GetList().Select(item => item.value).ToArray();
}
