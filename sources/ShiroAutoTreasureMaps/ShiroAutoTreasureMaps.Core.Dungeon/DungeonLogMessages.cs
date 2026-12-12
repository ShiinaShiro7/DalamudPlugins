using System;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal static class DungeonLogMessages
{
	public const uint LureTied = 6965u;

	public const uint LureRound = 6966u;

	public const uint LureSprung = 6967u;

	public const uint LureDeclined = 6968u;

	public const uint LureDisarmed = 6969u;

	public const uint LureStopped = 6970u;

	public const uint LureAllDisarmed = 6971u;

	public const uint LureFailed = 6972u;

	public const uint LureTemptedAnother = 6973u;

	public const uint GateGlowsOfThree = 6975u;

	public const uint GateGlows = 6976u;

	public const uint GateLocked = 6978u;

	public const uint GateShut = 6979u;

	public const uint GateHandPlaced = 6997u;

	public const uint GateOpenedOfSeven = 6998u;

	public const uint GateTrapExpelled = 6999u;

	public const uint DrawnInExpelled = 9354u;

	public const uint WipedExpelled = 9355u;

	public const uint SummonSaved = 9352u;

	public const uint SummonResult = 9353u;

	public const uint SummonCircleStarted = 9356u;

	public const uint GymnasionEnemiesDefeated = 9366u;

	public const uint GateOpenedOfFive = 9365u;

	public const uint VaultExpelled = 11260u;

	public const uint VaultWipedExpelled = 11261u;

	public const uint BonusRoundStarted = 11262u;

	public const uint BonusRoundEnded = 11265u;

	public const uint SlotGlows = 11266u;

	public const uint SlotOperated = 11267u;

	public const uint SlotSpinning = 11268u;

	public const uint SlotEnvisions = 11269u;

	public const uint AllEnemiesDefeated = 11270u;

	public const uint BonusRoundCoffer = 11274u;

	public static ReadOnlySpan<uint> GateOpened => new uint[2] { 6998u, 9365u };

	public static ReadOnlySpan<uint> GateGlowHints => new uint[2] { 6975u, 6976u };

	public static ReadOnlySpan<uint> Expelled => new uint[5] { 6999u, 9354u, 9355u, 11260u, 11261u };

	public static string? NameOf(uint logMessageId)
	{
		return logMessageId switch
		{
			6965u => "LureTied", 
			6966u => "LureRound", 
			6967u => "LureSprung", 
			6968u => "LureDeclined", 
			6969u => "LureDisarmed", 
			6970u => "LureStopped", 
			6971u => "LureAllDisarmed", 
			6972u => "LureFailed", 
			6973u => "LureTemptedAnother", 
			6975u => "GateGlowsOfThree", 
			6976u => "GateGlows", 
			6978u => "GateLocked", 
			6979u => "GateShut", 
			6997u => "GateHandPlaced", 
			6998u => "GateOpenedOfSeven", 
			6999u => "GateTrapExpelled", 
			9354u => "DrawnInExpelled", 
			9355u => "WipedExpelled", 
			9352u => "SummonSaved", 
						9353u => "SummonResult", 
						9356u => "SummonCircleStarted", 
						9366u => "GymnasionEnemiesDefeated", 
						9365u => "GateOpenedOfFive", 
			11260u => "VaultExpelled", 
			11261u => "VaultWipedExpelled", 
			11262u => "BonusRoundStarted", 
			11265u => "BonusRoundEnded", 
			11266u => "SlotGlows", 
			11267u => "SlotOperated", 
			11268u => "SlotSpinning", 
			11269u => "SlotEnvisions", 
			11270u => "AllEnemiesDefeated", 
			11274u => "BonusRoundCoffer", 
			_ => null, 
		};
	}
}
