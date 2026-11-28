namespace ShiroAutoTreasureMaps.Core.Treasure;

internal readonly record struct GamePatch(byte Major, byte Minor)
{
	public bool IsKnown => Major != 0;

	public override string ToString()
	{
		return $"{Major}.{Minor}";
	}
}
