namespace ShiroAutoTreasureMaps.Core;

internal static class AtmConstants
{
	internal static class ThrottleKeys
	{
		public const string Save = "ShiroAutoTreasureMaps.Save";
	}

	public const string PrimaryCommand = "/atm";

	public const string AliasCommand = "/treasuremaps";

	public const string LogPrefix = "[ATM]";

	public const int SaveThrottleMs = 500;
}
