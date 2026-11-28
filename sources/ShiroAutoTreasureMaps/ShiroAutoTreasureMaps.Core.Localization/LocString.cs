namespace ShiroAutoTreasureMaps.Core.Localization;

internal readonly struct LocString(string key, string source)
{
	public readonly string Key = key;

	public readonly string Source = source;
}
