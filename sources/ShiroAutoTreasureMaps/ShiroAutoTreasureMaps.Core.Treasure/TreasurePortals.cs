using System;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class TreasurePortals
{
	public const int MaxRemembered = 8;

	private static readonly uint[] PortalBaseIds = new uint[4] { 2007181u, 2009036u, 2009039u, 2013488u };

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
			if (gameObject != null && IsPortal(gameObject) && Vector3.DistanceSquared(around, gameObject.Position) <= num)
			{
				into[num2++] = gameObject.GameObjectId;
			}
		}
		return num2;
	}

	public static IGameObject? FindNew(Vector3 around, float withinMeters, ReadOnlySpan<ulong> before)
	{
		IObjectTable objects = Svc.Objects;
		float num = withinMeters * withinMeters;
		IGameObject result = null;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && IsPortal(gameObject) && !before.Contains(gameObject.GameObjectId))
			{
				float num2 = Vector3.DistanceSquared(around, gameObject.Position);
				if (num2 <= num)
				{
					num = num2;
					result = gameObject;
				}
			}
		}
		return result;
	}

	private static bool IsPortal(IGameObject candidate)
	{
		if (candidate.ObjectKind == ObjectKind.EventObj)
		{
			return Array.IndexOf(PortalBaseIds, candidate.BaseId) >= 0;
		}
		return false;
	}
}
