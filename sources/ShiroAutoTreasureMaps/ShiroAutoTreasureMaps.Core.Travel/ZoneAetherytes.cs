using System;
using System.Collections.Generic;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Travel;

internal static class ZoneAetherytes
{
	private enum StopFilter : byte
	{
		Any,
		Attuned,
		Usable
	}

	private readonly record struct AethernetNode(ZoneAetheryte Stop, uint PrimaryId, bool Visible);

	private sealed record AetheryteIndex(Dictionary<uint, Aetheryte[]> RowsByTerritory, Dictionary<byte, uint> PrimaryByGroup);

	private const byte StandardFieldUse = 1;

	private const float AethernetOverheadMeters = 80f;

	private static readonly Dictionary<uint, ZoneAetheryte[]> byTerritory = new Dictionary<uint, ZoneAetheryte[]>();

	private static readonly Dictionary<uint, uint[]> attunableIdsByTerritory = new Dictionary<uint, uint[]>();

	private static readonly Dictionary<uint, ZoneGateway?> gatewayByTerritory = new Dictionary<uint, ZoneGateway?>();

	private static readonly Dictionary<uint, AethernetNode[]> aethernetByTerritory = new Dictionary<uint, AethernetNode[]>();

	private static AetheryteIndex? sheetIndex;

	private static AetheryteIndex SheetIndex => sheetIndex ?? (sheetIndex = BuildSheetIndex());

	public static bool TryFindNearest(uint territoryId, Vector3 target, out ZoneAetheryte nearest)
	{
		ZoneAetheryte[] array = InTerritory(territoryId);
		nearest = default;
		float num = float.MaxValue;
		for (int i = 0; i < array.Length; i++)
		{
			ZoneAetheryte zoneAetheryte = array[i];
			if (IsAttuned(zoneAetheryte.Id))
			{
				float num2 = GroundDistance.SquaredBetween(zoneAetheryte.Position, target);
				if (!(num2 >= num))
				{
					num = num2;
					nearest = zoneAetheryte;
				}
			}
		}
		return num < float.MaxValue;
	}

	public static ReadOnlyMemory<ZoneAetheryte> TeleportableIn(uint territoryId)
	{
		return InTerritory(territoryId);
	}

	public static uint[] AttunableIdsIn(uint territoryId)
	{
		if (attunableIdsByTerritory.TryGetValue(territoryId, out uint[] value))
		{
			return value;
		}
		uint[] array = ResolveAttunableIds(territoryId);
		attunableIdsByTerritory[territoryId] = array;
		return array;
	}

	public static bool TryFindGateway(uint territoryId, out ZoneGateway gateway)
	{
		if (!gatewayByTerritory.TryGetValue(territoryId, out var value))
		{
			value = ResolveGateway(territoryId);
			gatewayByTerritory[territoryId] = value;
		}
		gateway = value.GetValueOrDefault();
		return value.HasValue;
	}

	public static bool TryFindEntryNode(uint territoryId, Vector3 destination, out ZoneAetheryte entry)
	{
		AethernetNode[] array = AethernetIn(territoryId);
		int num = ClosestNode(array, destination, StopFilter.Usable);
		if (num < 0)
		{
			num = ClosestNode(array, destination, StopFilter.Attuned);
		}
		entry = ((num < 0) ? default(ZoneAetheryte) : array[num].Stop);
		return num >= 0;
	}

	public static bool HasAethernetStops(uint territoryId)
	{
		return AethernetIn(territoryId).Length != 0;
	}

	public static bool TryFindAethernetShortcut(uint territoryId, Vector3 from, Vector3 to, out AethernetShortcut shortcut)
	{
		shortcut = default;
		AethernetNode[] array = AethernetIn(territoryId);
		int num = ClosestNode(array, from, StopFilter.Any);
		if (num < 0 || array[num].PrimaryId == 0 || !IsUsable(array[num]))
		{
			return false;
		}
		AethernetNode aethernetNode = array[num];
		int num2 = -1;
		float num3 = float.MaxValue;
		for (int i = 0; i < array.Length; i++)
		{
			AethernetNode node = array[i];
			if (i != num && node.PrimaryId == aethernetNode.PrimaryId && IsUsable(node))
			{
				float num4 = GroundDistance.Between(node.Stop.Position, to);
				if (!(num4 >= num3))
				{
					num3 = num4;
					num2 = i;
				}
			}
		}
		if (num2 < 0)
		{
			return false;
		}
		float num5 = GroundDistance.Between(from, to);
		float num6 = GroundDistance.Between(from, aethernetNode.Stop.Position) + num3 + 80f;
		if (num6 >= num5)
		{
			return false;
		}
		shortcut = new AethernetShortcut(aethernetNode.Stop, array[num2].Stop, num5 - num6);
		return true;
	}

	public unsafe static bool IsAttuned(uint aetheryteId)
	{
		UIState* ptr = UIState.Instance();
		if (ptr != null)
		{
			return ptr->IsAetheryteUnlocked(aetheryteId);
		}
		return false;
	}

	private static bool IsUsable(AethernetNode node)
	{
		if (node.Visible)
		{
			return IsAttuned(node.Stop.Id);
		}
		return false;
	}

	private static bool Passes(AethernetNode node, StopFilter filter)
	{
		return filter switch
		{
			StopFilter.Usable => IsUsable(node), 
			StopFilter.Attuned => IsAttuned(node.Stop.Id), 
			_ => true, 
		};
	}

	private static int ClosestNode(AethernetNode[] nodes, Vector3 position, StopFilter filter)
	{
		int result = -1;
		float num = float.MaxValue;
		for (int i = 0; i < nodes.Length; i++)
		{
			if (Passes(nodes[i], filter))
			{
				float num2 = GroundDistance.SquaredBetween(nodes[i].Stop.Position, position);
				if (!(num2 >= num))
				{
					num = num2;
					result = i;
				}
			}
		}
		return result;
	}

	private static ZoneAetheryte[] InTerritory(uint territoryId)
	{
		if (byTerritory.TryGetValue(territoryId, out ZoneAetheryte[] value))
		{
			return value;
		}
		ZoneAetheryte[] array = ResolveTeleportableAetherytes(territoryId);
		byTerritory[territoryId] = array;
		return array;
	}

	private static AethernetNode[] AethernetIn(uint territoryId)
	{
		if (aethernetByTerritory.TryGetValue(territoryId, out AethernetNode[] value))
		{
			return value;
		}
		AethernetNode[] array = ResolveAethernet(territoryId);
		aethernetByTerritory[territoryId] = array;
		return array;
	}

	private static ZoneGateway? ResolveGateway(uint territoryId)
	{
		if (AttunableIdsIn(territoryId).Length != 0)
		{
			return null;
		}
		TerritoryType? rowOrDefault = Svc.Data.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryId);
		if (rowOrDefault.HasValue)
		{
			TerritoryType valueOrDefault = rowOrDefault.GetValueOrDefault();
			uint num = ((valueOrDefault.TerritoryIntendedUse.RowId == 1) ? valueOrDefault.Aetheryte.RowId : DistrictAetheryte(territoryId));
			if (num == 0)
			{
				return null;
			}
			Aetheryte? rowOrDefault2 = Svc.Data.GetExcelSheet<Aetheryte>().GetRowOrDefault(num);
			if (rowOrDefault2.HasValue)
			{
				Aetheryte valueOrDefault2 = rowOrDefault2.GetValueOrDefault();
				if (valueOrDefault2.IsAetheryte)
				{
					uint rowId = valueOrDefault2.Territory.RowId;
					if (rowId == 0 || rowId == territoryId || !TryResolvePosition(valueOrDefault2, out var position))
					{
						return null;
					}
					return new ZoneGateway(num, rowId, ResolveName(valueOrDefault2), position);
				}
			}
			return null;
		}
		return null;
	}

	private static uint DistrictAetheryte(uint territoryId)
	{
		AethernetNode[] array = AethernetIn(territoryId);
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].Visible && array[i].PrimaryId != 0)
			{
				return array[i].PrimaryId;
			}
		}
		return 0u;
	}

	private static uint[] ResolveAttunableIds(uint territoryId)
	{
		ReadOnlySpan<Aetheryte> readOnlySpan = RowsIn(territoryId);
		List<uint> list = new List<uint>(readOnlySpan.Length);
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (readOnlySpan[i].IsAetheryte)
			{
				list.Add(readOnlySpan[i].RowId);
			}
		}
		return list.ToArray();
	}

	private static ZoneAetheryte[] ResolveTeleportableAetherytes(uint territoryId)
	{
		ExcelSheet<Aetheryte> excelSheet = Svc.Data.GetExcelSheet<Aetheryte>();
		uint[] array = AttunableIdsIn(territoryId);
		List<ZoneAetheryte> list = new List<ZoneAetheryte>(array.Length);
		for (int i = 0; i < array.Length; i++)
		{
			Aetheryte? rowOrDefault = excelSheet.GetRowOrDefault(array[i]);
			if (rowOrDefault.HasValue)
			{
				Aetheryte valueOrDefault = rowOrDefault.GetValueOrDefault();
				if (TryResolvePosition(valueOrDefault, out var position))
				{
					list.Add(new ZoneAetheryte(valueOrDefault.RowId, ResolveName(valueOrDefault), position));
				}
			}
		}
		return list.ToArray();
	}

	private static AethernetNode[] ResolveAethernet(uint territoryId)
	{
		ReadOnlySpan<Aetheryte> readOnlySpan = RowsIn(territoryId);
		List<AethernetNode> list = new List<AethernetNode>(readOnlySpan.Length);
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			Aetheryte row = readOnlySpan[i];
			if (TryResolvePosition(row, out var position))
			{
				list.Add(new AethernetNode(new ZoneAetheryte(row.RowId, ResolveName(row), position), PrimaryOf(row), !row.Invisible));
			}
		}
		return list.ToArray();
	}

	private static uint PrimaryOf(Aetheryte row)
	{
		if (row.IsAetheryte)
		{
			return row.RowId;
		}
		if (!SheetIndex.PrimaryByGroup.TryGetValue(row.AethernetGroup, out var value))
		{
			return 0u;
		}
		return value;
	}

	private static ReadOnlySpan<Aetheryte> RowsIn(uint territoryId)
	{
		Aetheryte[] value;
		return SheetIndex.RowsByTerritory.TryGetValue(territoryId, out value) ? value : Array.Empty<Aetheryte>();
	}

	private static AetheryteIndex BuildSheetIndex()
	{
		ExcelSheet<Aetheryte> excelSheet = Svc.Data.GetExcelSheet<Aetheryte>();
		Dictionary<uint, List<Aetheryte>> dictionary = new Dictionary<uint, List<Aetheryte>>();
		Dictionary<byte, uint> dictionary2 = new Dictionary<byte, uint>();
		for (int i = 0; i < excelSheet.Count; i++)
		{
			Aetheryte rowAt = excelSheet.GetRowAt(i);
			if (rowAt.IsAetheryte)
			{
				dictionary2.TryAdd(rowAt.AethernetGroup, rowAt.RowId);
			}
			if (!dictionary.TryGetValue(rowAt.Territory.RowId, out var value))
			{
				value = new List<Aetheryte>();
				dictionary[rowAt.Territory.RowId] = value;
			}
			value.Add(rowAt);
		}
		Dictionary<uint, Aetheryte[]> dictionary3 = new Dictionary<uint, Aetheryte[]>(dictionary.Count);
		foreach (var (key, list2) in dictionary)
		{
			dictionary3[key] = list2.ToArray();
		}
		return new AetheryteIndex(dictionary3, dictionary2);
	}

	private static string ResolveName(Aetheryte row)
	{
		string text = (row.IsAetheryte ? row.PlaceName : row.AethernetName).ValueNullable?.Name.ExtractText();
		if (!string.IsNullOrWhiteSpace(text))
		{
			return GameGlyphs.Cover(text);
		}
		return $"aetheryte #{row.RowId}";
	}

	private static bool TryResolvePosition(Aetheryte row, out Vector3 position)
	{
		try
		{
			position = ECommons.GameHelpers.Map.AetherytePosition(row);
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, $"Could not resolve a position for aetheryte {row.RowId}; skipping it as a travel target", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Travel\\ZoneAetherytes.cs");
			position = default;
			return false;
		}
		if (float.IsFinite(position.X) && float.IsFinite(position.Y))
		{
			return float.IsFinite(position.Z);
		}
		return false;
	}
}
