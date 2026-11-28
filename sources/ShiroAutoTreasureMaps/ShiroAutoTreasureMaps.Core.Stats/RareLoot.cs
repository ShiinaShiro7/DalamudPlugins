using System;
using System.Collections.Generic;
using System.Linq;
using ShiroAutoTreasureMaps.Core.Dungeon;

namespace ShiroAutoTreasureMaps.Core.Stats;

internal static class RareLoot
{
	public sealed record Source(uint MapItemId, uint ContentFinderConditionId, uint[] Items)
	{
		public bool IsDungeon => ContentFinderConditionId != 0;
	}

	public const uint BraaxskinMap = 43557u;

	public const uint GargantuaskinMap = 46185u;

	private const uint ItTakesTwo = 43606u;

	private const uint RibbonedParasol = 44257u;

	private const uint CatEyeGlasses = 45005u;

	private const uint CorduroyFelt = 45072u;

	private const uint DumbbellRack = 46105u;

	private const uint TrainingBench = 46106u;

	private const uint EtchedInMemoryRoll = 46147u;

	private const uint SummerlightLinen = 46261u;

	private const uint Dam = 46773u;

	private const uint FunAndGamesRoll = 48225u;

	private const uint ClothOfLegend = 50830u;

	private const uint Honeysuckler = 43572u;

	private const uint TheLawnblazer = 44494u;

	private const uint DoingTheWave = 44506u;

	private const uint SlimFrameGlasses = 45006u;

	private const uint FigmentalWeaponCoffer = 45070u;

	private const uint YanHorn = 46829u;

	private const uint TacticalGoggles = 46842u;

	private const uint ProfessorialGlasses = 46845u;

	private const uint Torch = 46848u;

	private const uint MiniYan = 47964u;

	private const uint GimmeKitten = 47965u;

	private const uint CoeurlEyeglasses = 48152u;

	private const uint TacoDelightRoll = 50795u;

	private const uint BladeUnbrokenRoll = 50797u;

	private const uint ForHopeAndHappinessRoll = 52357u;

	private const uint EverkeepMixingBooth = 49846u;

	private const uint UnfriendlyYanNeon = 49847u;

	private const uint EverkeepMonitor = 51262u;

	private const uint EverkeepStereo = 51263u;

	private const uint Sweatcloth = 52630u;

	private const uint IndigoTwillCloth = 52631u;

	private const uint TwilightGemstone = 41805u;

	private static readonly uint[] dawntrailMapLoot = new uint[11]
	{
		43606u, 44257u, 45005u, 45072u, 46105u, 46106u, 46147u, 46261u, 46773u, 48225u,
		50830u
	};

	private static readonly uint[] cenoteLoot = new uint[23]
	{
		43572u, 44494u, 44506u, 45005u, 45006u, 46147u, 46842u, 46845u, 46848u, 48152u,
		50795u, 50797u, 52357u, 45070u, 49846u, 49847u, 51262u, 51263u, 46261u, 50830u,
		52630u, 52631u, 41805u
	};

	private static readonly uint[] vaultLoot = new uint[26]
	{
		43572u, 44494u, 44506u, 45005u, 45006u, 46147u, 46829u, 46842u, 46845u, 46848u,
		47964u, 47965u, 48152u, 50795u, 50797u, 52357u, 45070u, 49846u, 49847u, 51262u,
		51263u, 46261u, 50830u, 52630u, 52631u, 41805u
	};

	private static readonly Source[] sources = new Source[4]
	{
		new Source(46185u, 0u, dawntrailMapLoot),
		new Source(46185u, DungeonProfiles.VaultOneiron.ContentFinderConditionId, vaultLoot),
		new Source(43557u, 0u, dawntrailMapLoot),
		new Source(43557u, DungeonProfiles.CenoteJaJaGural.ContentFinderConditionId, cenoteLoot)
	};

	private static readonly Dictionary<uint, uint[]> itemsByMap = (from source in sources
		group source by source.MapItemId).ToDictionary((IGrouping<uint, Source> group) => group.Key, (IGrouping<uint, Source> group) => group.SelectMany((Source source) => source.Items).Distinct().ToArray());

	private static readonly uint[] allItems = sources.SelectMany((Source source) => source.Items).Distinct().ToArray();

	public static ReadOnlySpan<Source> Sources => sources;

	public static ReadOnlySpan<uint> AllItems => allItems;

	public static ReadOnlySpan<uint> For(uint mapItemId)
	{
		uint[] value;
		return itemsByMap.TryGetValue(mapItemId, out value) ? value : Array.Empty<uint>();
	}

	public static bool IsRare(uint itemId)
	{
		return Array.IndexOf(allItems, itemId) >= 0;
	}

	public static bool Counts(uint mapItemId, uint itemId)
	{
		if (itemsByMap.TryGetValue(mapItemId, out uint[] value))
		{
			return Array.IndexOf(value, itemId) >= 0;
		}
		return false;
	}
}
