using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Ipc;
using ShiroAutoTreasureMaps.Core.Tasks;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed class WalkIntoCircleTransit : ITransitStrategy
{
	private const string Scope = "dungeon-transit";

	private const int CircleAppearMs = 8000;

	private const float CircleSearchMeters = 40f;

	private const float CircleArriveMeters = 0.5f;

	private const float ThroughGateMeters = 8f;

	private const int WalkTimeoutMs = 30000;

	private const int CarriedWaitMs = 10000;

	private const float CarriedMeters = 25f;

	private const float CarriedFromCircleMeters = 30f;

	private const int FreeToWalkMs = 5000;

	private const int StraightWalkMs = 12000;

	private const int LandingWaitMs = 40000;

	private const int LandedStillMs = 1000;

	private const float StillMeters = 0.05f;

	public static readonly WalkIntoCircleTransit Instance = new WalkIntoCircleTransit();

	private WalkIntoCircleTransit()
	{
	}

	public async Task<bool> Run(AutoCommon.DungeonContext context, AdvanceOutcome advance)
	{
		context.Status = "Moving on to the next chamber";
		Vector3? vector = context.Profile.CircleBehind(advance.BaseId);
		if (vector.HasValue)
		{
			Vector3 valueOrDefault = vector.GetValueOrDefault();
			return await WalkIntoPlacedCircle(context, advance, valueOrDefault);
		}
		Vector3 start = DungeonField.PlayerPosition;
		await context.WaitUntil(() => DungeonField.NearestTransit(context.Profile, advance.At, 40f, advance.ObjectsBefore) != null || Carried(), 8000, "transit circle");
		if (context.Cancelled)
		{
			return false;
		}
		if (Carried())
		{
			context.Diag("dungeon-transit: carried on before the circle was walked into.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
			return true;
		}
		IGameObject gameObject = DungeonField.NearestTransit(context.Profile, advance.At, 40f, advance.ObjectsBefore);
		Vector3 destination;
		if (gameObject != null)
		{
			destination = gameObject.Position;
			context.Diag($"{"dungeon-transit"}: walking into {gameObject.ObjectKind} base {gameObject.BaseId} '{gameObject.Name}' at ({destination.X:F1}, {destination.Y:F1}, {destination.Z:F1}){(context.Profile.IsTransit(gameObject.BaseId) ? string.Empty : ", which appeared once the gate opened")}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
		}
		else
		{
			Vector3 value = advance.At - start;
			value.Y = 0f;
			destination = ((value.LengthSquared() > 0.01f) ? (advance.At + Vector3.Normalize(value) * 8f) : advance.At);
			context.Diag($"{"dungeon-transit"}: no circle showed within {8}s; walking through the gate to ({destination.X:F1}, {destination.Y:F1}, {destination.Z:F1}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
		}
		await context.WalkTo(destination, 0.5f, Carried, 30000, "dungeon-transit");
		bool carried = await context.WaitUntil(Carried, 10000, "carried to the next chamber");
		if (!carried && !context.Cancelled)
		{
			context.Warn($"{"dungeon-transit"}: still {Vector3.Distance(DungeonField.PlayerPosition, start):F1}m from where the walk began; the circle did not carry the character.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
		}
		if (carried)
		{
			await WaitForLanding(context);
		}
		return carried;
		bool Carried()
		{
			if (!context.Zoning && context.InDungeon)
			{
				return Vector3.Distance(DungeonField.PlayerPosition, start) > 25f;
			}
			return true;
		}
	}

	private static async Task<bool> WalkIntoPlacedCircle(AutoCommon.DungeonContext context, AdvanceOutcome advance, Vector3 circle)
	{
		await context.WaitUntil(() => !GenericHelpers.IsOccupied(), 5000, "free to walk through the gate");
		Vector3 at = advance.At;
		at.Y = circle.Y;
		Vector3 item = at;
		context.Diag($"{"dungeon-transit"}: walking through gate {advance.BaseId} at ({item.X:F1}, {item.Z:F1}) into its circle at ({circle.X:F1}, {circle.Y:F1}, {circle.Z:F1}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
		NavmeshIPC navmesh = NavmeshIPC.Instance;
		navmesh.MoveAlong(new List<Vector3>(2) { item, circle }, fly: false);
		bool flag = await context.WaitUntil(Carried, 12000, "carried by the circle");
		navmesh.Stop();
		if (!flag && !context.Cancelled)
		{
			context.Diag($"{"dungeon-transit"}: the straight walk did not reach the circle ({Vector3.Distance(DungeonField.PlayerPosition, circle):F1}m off); asking the navmesh for a way.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
			await context.WalkTo(circle, 0.5f, Carried, 30000, "dungeon-transit");
			flag = await context.WaitUntil(Carried, 10000, "carried by the circle");
		}
		if (!flag)
		{
			if (!context.Cancelled)
			{
				context.Warn($"{"dungeon-transit"}: still {Vector3.Distance(DungeonField.PlayerPosition, circle):F1}m from the circle behind gate {advance.BaseId}; it did not carry the character.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
			}
			return false;
		}
		await WaitForLanding(context);
		return true;
		bool Carried()
		{
			if (!context.Zoning && context.InDungeon)
			{
				return Vector3.Distance(DungeonField.PlayerPosition, circle) > 30f;
			}
			return true;
		}
	}

	private static async Task WaitForLanding(AutoCommon.DungeonContext context)
	{
		Vector3 last = DungeonField.PlayerPosition;
		long stillSince = Environment.TickCount64;
		bool flag = await context.WaitUntil(Landed, 40000, "landed in the next chamber");
		Vector3 playerPosition = DungeonField.PlayerPosition;
		context.Diag($"{"dungeon-transit"}: {(flag ? "landed" : "still on the move")} at ({playerPosition.X:F1}, {playerPosition.Y:F1}, {playerPosition.Z:F1}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
		bool Landed()
		{
			long tickCount = Environment.TickCount64;
			Vector3 playerPosition2 = DungeonField.PlayerPosition;
			if (context.Zoning || GenericHelpers.IsOccupied() || Vector3.DistanceSquared(playerPosition2, last) > 0.0025000002f)
			{
				last = playerPosition2;
				stillSince = tickCount;
				return false;
			}
			return tickCount - stillSince >= 1000;
		}
	}
}
