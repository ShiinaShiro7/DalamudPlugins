using System;
using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Changelog;
using ShiroAutoTreasureMaps.Core.Travel;
using Dalamud.Configuration;
using ECommons.Throttlers;
using Newtonsoft.Json;

namespace ShiroAutoTreasureMaps;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
	public const int CurrentVersion = 1;

	[JsonIgnore]
	private bool savePending;

	public bool AutoDiscard { get; set; }

	public int AutoDiscardMaxQuantity { get; set; } = 99;

	public bool AutoDiscardKeepNotable { get; set; } = true;

	public List<uint> AutoDiscardKeep { get; set; } = new List<uint>();

	public List<uint> AutoDiscardRare { get; set; } = new List<uint>();

	public int Version { get; set; }

	public bool AutoShowOnLogin { get; set; }

	public bool DragWindowFromAnywhere { get; set; }

	public string Language { get; set; } = "";

	public string Theme { get; set; } = "grindless";

	public bool LightTheme { get; set; }

	public int BundledCombatPresetRevision { get; set; }

	public AfterRunAction AfterRun { get; set; }

	public string PostRunCommands { get; set; } = string.Empty;

	public string ExtraGlyphText { get; set; } = string.Empty;

	public bool DynamicGlyphs { get; set; } = true;

	public bool AutoPauseInContent { get; set; } = true;

	public string LastSeenChangelogVersion { get; set; } = string.Empty;

	[JsonIgnore]
	public bool HasUnseenChangelog => !string.Equals(LastSeenChangelogVersion, ChangelogData.LatestVersion, StringComparison.Ordinal);

	public bool DungeonEnterPortal { get; set; }

	public bool PartyEnterPortal { get; set; }

	public bool ShareDigSpotWithParty { get; set; }

	public GatePolicy DungeonGatePolicy { get; set; }

	public Dictionary<string, GatePolicy> DungeonGatePolicyOverrides { get; set; } = new Dictionary<string, GatePolicy>();

	public bool DungeonFollowGateHint { get; set; } = true;

	public LurePolicy DungeonLurePolicy { get; set; }

	public bool DungeonPreferBonusEnemies { get; set; }

	public Dictionary<string, bool> DungeonPreferBonusOverrides { get; set; } = new Dictionary<string, bool>();

	public bool DungeonMandragorasInOrder { get; set; }

	public bool VaultSpoiler { get; set; } = true;

	public bool VaultFeverSacks { get; set; } = true;

	public bool VaultPauseOnFever { get; set; }

	public bool GatherDailyMap { get; set; }

	public DailyMapGatherer DailyMapGatherer { get; set; }

	public int DailyMapNodeVisits { get; set; } = 8;

	public bool ReactionDelaysEnabled { get; set; } = true;

	public float MoveOffDelayMinSeconds { get; set; } = 1f;

	public float MoveOffDelayMaxSeconds { get; set; } = 3f;

	public float TeleportDelayMinSeconds { get; set; } = 0.3f;

	public float TeleportDelayMaxSeconds { get; set; } = 1.5f;

	public float DigDelayMinSeconds { get; set; } = 0.5f;

	public float DigDelayMaxSeconds { get; set; } = 2f;

	public float OpenCofferDelayMinSeconds { get; set; } = 0.5f;

	public float OpenCofferDelayMaxSeconds { get; set; } = 2f;

	public float EngageDelayMinSeconds { get; set; } = 0.5f;

	public float EngageDelayMaxSeconds { get; set; } = 2f;

	[JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
	public HashSet<byte> DisabledMapRanks { get; set; } = new HashSet<byte>();

	public MapOrder MapOrder { get; set; }

	public bool SaddlebagMaps { get; set; }

	public bool BuyMysteriousMaps { get; set; }

	public LootRoll LootRoll { get; set; }

	public LootRoll WorkLootRoll { get; set; } = LootRoll.Need;

	public bool MarketBuyingEnabled { get; set; }

	[JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
	public Dictionary<byte, int> MarketPriceCaps { get; set; } = new Dictionary<byte, int>();

	public int MarketRunBudget { get; set; } = 100000;

	public int MarketKeepGil { get; set; } = 100000;

	public MarketBoardChoice MarketBoard { get; set; }

	public bool LootPriceEstimates { get; set; }

	public bool MarketCrossWorld { get; set; }

	public int MarketCrossWorldMinSavings { get; set; } = 5000;

	public bool MarketBuyAhead { get; set; }

	public bool MarketSaddlebagStore { get; set; }

	public bool MarketSpareFirst { get; set; }

	public int RunMapLimit { get; set; }

	public int RunMinuteLimit { get; set; }

	public int RunFailureLimit { get; set; } = 3;

	public bool AutoRepair { get; set; }

	public int AutoRepairThresholdPercent { get; set; } = 20;

	public RepairMode RepairMode { get; set; }

	public RepairNpc? PreferredRepairNpc { get; set; }

	public bool TankbusterMitigation { get; set; }

	public bool AutoConsume { get; set; }

	public int AutoConsumeMinMinutes { get; set; } = 3;

	public List<ConsumableEntry> AutoConsumeItems { get; set; } = new List<ConsumableEntry>();

	public bool CityBreaksEnabled { get; set; }

	public int HumanizerMapsBeforeBreak { get; set; } = 10;

	public int HumanizerBreakMinMinutes { get; set; } = 5;

	public int HumanizerBreakMaxMinutes { get; set; } = 10;

	public int HumanizerPauseMinSeconds { get; set; } = 3;

	public int HumanizerPauseMaxSeconds { get; set; } = 8;

	public int HumanizerWanderMinMeters { get; set; } = 25;

	public int HumanizerWanderMaxMeters { get; set; } = 80;

	[JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
	public HashSet<uint> HumanizerCities { get; set; } = BreakCities.NewDefaultSelection();

	public bool DeclinePartyInvites { get; set; }

	public int DeclineInviteDelayMinSeconds { get; set; } = 2;

	public int DeclineInviteDelayMaxSeconds { get; set; } = 6;

	public bool DeclineInviteReply { get; set; }

	public PartyInviteReplyChannel DeclineInviteReplyChannel { get; set; }

	public string DeclineInviteReplyMessage { get; set; } = "";

	public bool GmAlertStopRun { get; set; } = true;

	public bool GmAlertToast { get; set; }

	public bool GmAlertChat { get; set; }

	public bool GmAlertSound { get; set; }

	public int GmAlertBeepCount { get; set; } = 3;

	public int GmAlertBeepDurationMs { get; set; } = 250;

	public int GmAlertBeepFrequencyHz { get; set; } = 900;

	public bool GmAlertKillGame { get; set; }

	public List<string> GmAlertCommands { get; set; } = new List<string>();

	public bool AutoResumeOnFault { get; set; } = true;

	public static Configuration CreateFresh()
	{
		return new Configuration
		{
			Version = 1
		};
	}

	public bool Migrate()
	{
		if (Version >= 1)
		{
			return false;
		}
		Version = 1;
		return true;
	}

	public void MarkChangelogSeen()
	{
		if (HasUnseenChangelog)
		{
			LastSeenChangelogVersion = ChangelogData.LatestVersion;
			Save();
		}
	}

	public void Save()
	{
		savePending = false;
		Plugin.PluginInterface.SavePluginConfig(this);
	}

	public void SaveDebounced()
	{
		savePending = true;
		FlushPendingSave();
	}

	public void FlushPendingSave()
	{
		if (savePending && EzThrottler.Throttle("ShiroAutoTreasureMaps.Save"))
		{
			Save();
		}
	}

	public void SaveIfPending()
	{
		if (savePending)
		{
			Save();
		}
	}

	public GatePolicy GatePolicyFor(string dungeonKey)
	{
		if (!DungeonGatePolicyOverrides.TryGetValue(dungeonKey, out var value) || value == GatePolicy.Default)
		{
			return DungeonGatePolicy;
		}
		return value;
	}

	public bool PreferBonusFor(string dungeonKey)
	{
		bool value;
		if (DungeonPreferBonusEnemies)
		{
			return !DungeonPreferBonusOverrides.TryGetValue(dungeonKey, out value) | value;
		}
		return false;
	}

	public DelayRange DelayFor(HumanAction action)
	{
		return action switch
		{
			HumanAction.MoveOff => new DelayRange(MoveOffDelayMinSeconds, MoveOffDelayMaxSeconds), 
			HumanAction.Teleport => new DelayRange(TeleportDelayMinSeconds, TeleportDelayMaxSeconds), 
			HumanAction.Dig => new DelayRange(DigDelayMinSeconds, DigDelayMaxSeconds), 
			HumanAction.OpenCoffer => new DelayRange(OpenCofferDelayMinSeconds, OpenCofferDelayMaxSeconds), 
			_ => new DelayRange(EngageDelayMinSeconds, EngageDelayMaxSeconds), 
		};
	}

	public void SetDelay(HumanAction action, DelayRange range)
	{
		float MinSeconds;
		float MaxSeconds;
		switch (action)
		{
		case HumanAction.MoveOff:
		{
			DelayRange delayRange = range;
			delayRange.Deconstruct(out MinSeconds, out MaxSeconds);
			MoveOffDelayMinSeconds = MinSeconds;
			MoveOffDelayMaxSeconds = MaxSeconds;
			break;
		}
		case HumanAction.Teleport:
		{
			DelayRange delayRange = range;
			delayRange.Deconstruct(out MaxSeconds, out MinSeconds);
			TeleportDelayMinSeconds = MaxSeconds;
			TeleportDelayMaxSeconds = MinSeconds;
			break;
		}
		case HumanAction.Dig:
		{
			DelayRange delayRange = range;
			delayRange.Deconstruct(out MinSeconds, out MaxSeconds);
			DigDelayMinSeconds = MinSeconds;
			DigDelayMaxSeconds = MaxSeconds;
			break;
		}
		case HumanAction.OpenCoffer:
		{
			DelayRange delayRange = range;
			delayRange.Deconstruct(out MaxSeconds, out MinSeconds);
			OpenCofferDelayMinSeconds = MaxSeconds;
			OpenCofferDelayMaxSeconds = MinSeconds;
			break;
		}
		default:
		{
			DelayRange delayRange = range;
			delayRange.Deconstruct(out MinSeconds, out MaxSeconds);
			EngageDelayMinSeconds = MinSeconds;
			EngageDelayMaxSeconds = MaxSeconds;
			break;
		}
		}
	}
}
