namespace GameSync.Launchers;

sealed class KeyValue(string key, string? value = null)
{
    public string Key { get; } = key;
    public string? Value { get; } = value;
    public List<KeyValue> Children { get; } = [];

    public KeyValue? this[string key] => Children.Find(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));

    public string? GetString(string key) => this[key]?.Value;

    public KeyValue? Path(params string[] keys)
    {
        KeyValue? current = this;
        foreach (var k in keys) current = current?[k];
        return current;
    }
}
