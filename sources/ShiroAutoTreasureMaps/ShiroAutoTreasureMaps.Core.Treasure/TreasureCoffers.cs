using System;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class TreasureCoffers
{
	public const int MaxRemembered = 8;

	public static IGameObject? FindNearest(Vector3 around, float withinMeters, ReadOnlySpan<ulong> skip)
	{
		IObjectTable objects = Svc.Objects;
		IGameObject result = null;
		float num = withinMeters * withinMeters;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && IsHuntCoffer(gameObject) && !skip.Contains(gameObject.GameObjectId))
			{
				float num2 = Vector3.DistanceSquared(around, gameObject.Position);
				if (!(num2 > num))
				{
					num = num2;
					result = gameObject;
				}
			}
		}
		return result;
	}

	public static int Collect(Vector3 around, float withinMeters, Span<ulong> into)
	{
		IObjectTable objects = Svc.Objects;
		float num = withinMeters * withinMeters;
		int num2 = 0;
		for (int i = 0; i < objects.Length; i++)
		{
			if (num2 >= into.Length)
			{
				break;
			}
			IGameObject gameObject = objects[i];
			if (gameObject != null && IsHuntCoffer(gameObject) && Vector3.DistanceSquared(around, gameObject.Position) <= num)
			{
				into[num2++] = gameObject.GameObjectId;
			}
		}
		return num2;
	}

	public unsafe static bool IsHuntCoffer(IGameObject gameObject)
	{
		if (gameObject.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.Treasure && gameObject.Address != 0)
		{
			return ((FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure*)gameObject.Address)->CofferKind == FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure.TreasureKind.TreasureHunt;
		}
		return false;
	}

	public unsafe static bool Gone(ulong gameObjectId)
	{
		IGameObject gameObject = Svc.Objects.SearchById(gameObjectId);
		if (gameObject == null || !IsHuntCoffer(gameObject))
		{
			return true;
		}
		FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure* address = (FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure*)gameObject.Address;
		FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure.TreasureState state = address->State;
		if (state - 4 > FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure.TreasureState.Opening)
		{
			return (address->Flags & FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure.TreasureFlags.FadedOut) != 0;
		}
		return true;
	}

	public unsafe static string Describe(ulong gameObjectId)
	{
		IGameObject gameObject = Svc.Objects.SearchById(gameObjectId);
		if (gameObject != null && IsHuntCoffer(gameObject))
		{
			FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure* address = (FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure*)gameObject.Address;
			return $"coffer {gameObject.GameObjectId:X} (base {gameObject.BaseId}, entity {gameObject.EntityId:X}, state {address->State}, flags {address->Flags}, countdown {address->CountdownTime:F0}s, {address->ItemCount} items, SG row {address->ExportedSGRowId})";
		}
		return $"coffer {gameObjectId:X} (gone)";
	}
}
