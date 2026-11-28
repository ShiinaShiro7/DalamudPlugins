namespace ShiroAutoTreasureMaps.Core.Treasure;

internal readonly record struct TreasureMessage(uint Id, long AtMs, int First, int Second, int Third, byte IntegerMask)
{
	public const int MaxParameters = 3;

	public bool TryGetParameter(int index, out int value)
	{
		value = index switch
		{
			0 => First, 
			1 => Second, 
			2 => Third, 
			_ => 0, 
		};
		if (index >= 0 && index < 3)
		{
			return (IntegerMask & (1 << index)) != 0;
		}
		return false;
	}
}
