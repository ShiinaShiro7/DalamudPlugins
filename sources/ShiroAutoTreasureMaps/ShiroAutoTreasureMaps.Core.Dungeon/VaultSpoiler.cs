using System;
using System.Collections.Generic;
using System.Text;
using ShiroAutoTreasureMaps.Core.Localization;
using ECommons.DalamudServices;
using Dalamud.Hooking;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal static class VaultSpoiler
{
	private const string Signature = "48 89 5C 24 ?? 48 89 6C 24 ?? 48 89 74 24 ?? 57 48 83 EC 20 8B FA 41 0F B7 E8";

	private const uint VaultOneironTerritory = 1279;

	private const int RoundSize = 3;

	private const long RoundGapMs = 30000L;

	private const long CooldownMs = 12000L;

	private unsafe delegate void ProcessEnvControlDelegate(void* self, uint index, ushort s1, ushort s2);

	private sealed class RoundItem
	{
		public int Index;

		public LocString Symbol;

		public long Seq;
	}

	private static Hook<ProcessEnvControlDelegate>? hook;

	private static readonly object gate = new object();

	private static readonly Queue<(uint Index, ushort S1, ushort S2)> pending = new Queue<(uint, ushort, ushort)>();

	private static readonly List<RoundItem> round = new List<RoundItem>(RoundSize);

	private static long lastRecordMs;

	private static long seq;

	private static uint lastTerritory;

	private static long cooldownUntilMs;

	private static string lastAnnouncedRound = string.Empty;

	private static long lastAnnouncedAt;

	private static bool installed;

	private static bool installFailed;

	/// <summary>上一轮老虎机结果为三连宝箱（即下一场为奇梦抚心），供自动寻宝暂停使用。</summary>
	public static bool FeverDreamPredicted { get; private set; }

	public static void ConsumeFeverDream()
	{
		FeverDreamPredicted = false;
	}

	public static unsafe void Install()
	{
		if (installed || installFailed)
		{
			return;
		}
		try
		{
			hook = Svc.Hook.HookFromSignature<ProcessEnvControlDelegate>(Signature, Detour);
			hook.Enable();
			installed = true;
		}
		catch (Exception exception)
		{
			installFailed = true;
			RunLog.Warning(exception, "Vault spoiler: could not hook ProcessEnvControl", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\VaultSpoiler.cs");
		}
	}

	public static void Dispose()
	{
		if (hook != null)
		{
			hook.Dispose();
			hook = null;
		}
		installed = false;
		installFailed = false;
		lock (gate)
		{
			pending.Clear();
		}
		round.Clear();
		seq = 0L;
		lastTerritory = 0u;
		FeverDreamPredicted = false;
		lastAnnouncedRound = string.Empty;
	}

	private static unsafe void Detour(void* self, uint index, ushort s1, ushort s2)
	{
		hook!.Original(self, index, s1, s2);
		uint territory = Svc.ClientState.TerritoryType;
		if (territory != VaultOneironTerritory && !DungeonRegistry.IsDungeon(territory))
		{
			return;
		}
		lock (gate)
		{
			pending.Enqueue((index, s1, s2));
		}
	}

	public static void Tick()
	{
		if (!Plugin.Instance.Configuration.VaultSpoiler)
		{
			return;
		}
		for (;;)
		{
			(uint Index, ushort S1, ushort S2) item;
			lock (gate)
			{
				if (pending.Count == 0)
				{
					return;
				}
				item = pending.Dequeue();
			}
			Process(item.Index, item.S1, item.S2);
		}
	}

	private static void Process(uint index, ushort s1, ushort s2)
	{
		uint territory = Svc.ClientState.TerritoryType;
		if (territory != lastTerritory)
		{
			lastTerritory = territory;
			round.Clear();
			FeverDreamPredicted = false;
			lastAnnouncedRound = string.Empty;
		}
		if (territory != VaultOneironTerritory)
		{
			RunLog.Debug($"Vault spoiler: env control in territory {territory}, index {index}, s1 {s1}, s2 {s2} (no decoder yet).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\VaultSpoiler.cs");
			return;
		}
		RunLog.Debug($"Vault spoiler: env t={territory} idx={index} s1={s1} s2={s2}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\VaultSpoiler.cs");
		ushort flag = s1;
		int i = (int)index;
		if ((flag == 1 || flag == 2) && (i == 21 || i == 22))
		{
			round.Clear();
			return;
		}
		if ((flag == 1 || flag == 2 || flag == 16) && IsRecordIndex(i))
		{
			Record(i);
			return;
		}
		if (IsChangeFlag(flag) && !(i >= 21 && i <= 26))
		{
			RunLog.Debug($"Vault spoiler: state change, index {index}, flag {flag}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\VaultSpoiler.cs");
		}
	}

	private static bool IsRecordIndex(int index)
	{
		return (index >= 0 && index <= 20) || (index >= 27 && index <= 31);
	}

	private static bool IsChangeFlag(ushort flag)
	{
		return flag == 64 || flag == 128 || flag == 256 || flag == 512 || flag == 1024 || flag == 2048 || flag == 4096 || flag == 8192 || flag == 16384;
	}

	private static void Record(int index)
	{
		long now = Environment.TickCount64;
		if (now < cooldownUntilMs)
		{
			return;
		}
		if (round.Count > 0 && now - lastRecordMs > RoundGapMs)
		{
			round.Clear();
		}
		lastRecordMs = now;
		foreach (RoundItem item in round)
		{
			if (item.Index == index)
			{
				return;
			}
		}
		if (round.Count == 0)
		{
			FeverDreamPredicted = false;
		}
		round.Add(new RoundItem
		{
			Index = index,
			Symbol = SymbolOf(index),
			Seq = ++seq
		});
		if (round.Count < RoundSize)
		{
			return;
		}
		round.Sort((a, b) => (a.Index != b.Index) ? a.Index.CompareTo(b.Index) : a.Seq.CompareTo(b.Seq));
		string key = round[0].Index + "," + round[1].Index + "," + round[2].Index;
		if (key == lastAnnouncedRound && now - lastAnnouncedAt < 60000L)
		{
			// s1=16 确认批回声了刚由 s1=1/2 预告批播报过的同一结果，抑制重复播报。
			round.Clear();
			cooldownUntilMs = now + CooldownMs;
			return;
		}
		lastAnnouncedRound = key;
		lastAnnouncedAt = now;
		bool fever = true;
		for (int i = 0; i < RoundSize; i++)
		{
			if (ResidueOf(round[i].Index) != 4)
			{
				fever = false;
				break;
			}
		}
		if (fever)
		{
			FeverDreamPredicted = true;
		}
		StringBuilder builder = new StringBuilder();
		for (int i = 0; i < RoundSize; i++)
		{
			if (i > 0)
			{
				builder.Append(" / ");
			}
			builder.Append(Loc.T(round[i].Symbol));
		}
		round.Clear();
		cooldownUntilMs = now + CooldownMs;
		Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatVaultSpoiler, builder.ToString()));
	}

	private static int ResidueOf(int index)
	{
		return index >= 27 ? index - 27 : index % 7;
	}

	private static LocString SymbolOf(int index)
	{
		return ResidueOf(index) switch
		{
			0 => L.Dungeon.VaultSymHeart,
			1 => L.Dungeon.VaultSymMinor,
			2 => L.Dungeon.VaultSymTriple,
			3 => L.Dungeon.VaultSymGrand,
			4 => L.Dungeon.VaultSymCoffer,
			5 => L.Dungeon.VaultSymPrism,
			_ => L.Dungeon.VaultSymMinor,
		};
	}
}
