using System;
using System.Collections.Generic;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using FFXIVCharacter = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

/// <summary>
/// 巡梦宝库「奇梦抚心」：老虎机三连宝箱触发的限时捡钱袋小游戏。
/// 钱袋不可选中，走到位置即拾取；Vault Yan 周期性读条冲锋（直线 AoE），
/// 收集时需要躲避。Rush 只在奇梦期间出现，按动作 id 识别即可，不会误伤其他副本。
/// </summary>
internal static class VaultFever
{
	public const uint RushActionId = 44269u;

	private const uint FeverStartMessage = 11262u;

	private const uint FeverEndMessages = 11265u;

	private const uint FeverCofferMessage = 11274u;

	private const long FeverWindowMs = 120000L;

	private const float RushHalfWidth = 5f;

	private const float ThreatMargin = 1f;

	private const float DodgeDistance = 7f;

	private const float DodgeMinDistance = 2.5f;

	private const long RushCacheMs = 120L;

	private const float PostRushGraceMs = 900f;

	private const float ArenaCenterX = 100f;

	private const float ArenaCenterZ = 102f;

	private const float ArenaRadius = 17.5f;

	private struct RushCast
	{
		public Vector3 Origin;

		public Vector3 Target;

		public long EndsAtMs;
	}

	private static readonly List<RushCast> rushes = new List<RushCast>(4);

	private static long rushScanAt = -1L;

	/// <summary>奇梦进行中：11262 已发出且未到 11265/11274（与 BonusRoundOn 同一生命周期）。</summary>
	public static bool FeverActive(long sinceMs)
	{
		TreasureMessageWatcher messages = Plugin.Instance.Messages;
		if (!messages.TryGetLatest(FeverStartMessage, sinceMs, out var message) || Environment.TickCount64 - message.AtMs >= FeverWindowMs)
		{
			return false;
		}
		if (messages.ArrivedSince(FeverEndMessages, message.AtMs))
		{
			return false;
		}
		return !messages.ArrivedSince(FeverCofferMessage, message.AtMs);
	}

	/// <summary>玩家当前位置是否处于任意一条 Rush 冲锋矩形（含余量）内。</summary>
	public static bool PlayerThreatened()
	{
		IPlayerCharacter? localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return false;
		}
		Vector3 position = localPlayer.Position;
		long now = Environment.TickCount64;
		List<RushCast> list = Rushes();
		for (int i = 0; i < list.Count; i++)
		{
			RushCast rushCast = list[i];
			if (now < rushCast.EndsAtMs + (long)PostRushGraceMs && InsideRect(position, rushCast))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>任意位置是否处于 Rush 冲锋矩形（含余量）内——收集时用来跳过必然在冲锋前过期的钱袋。</summary>
	public static bool PositionInDanger(Vector3 position)
	{
		long now = Environment.TickCount64;
		List<RushCast> list = Rushes();
		for (int i = 0; i < list.Count; i++)
		{
			RushCast rushCast = list[i];
			if (now < rushCast.EndsAtMs + (long)PostRushGraceMs && InsideRect(position, rushCast))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>玩家被威胁时返回一个垂直于冲锋线、距线足够远的安全点；否则返回 null。</summary>
	public static Vector3? DodgePoint()
	{
		IPlayerCharacter? localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return null;
		}
		Vector3 position = localPlayer.Position;
		long now = Environment.TickCount64;
		List<RushCast> list = Rushes();
		RushCast best = default(RushCast);
		float bestPerp = float.MaxValue;
		bool found = false;
		for (int i = 0; i < list.Count; i++)
		{
			RushCast rushCast = list[i];
			if (now >= rushCast.EndsAtMs + (long)PostRushGraceMs || !InsideRect(position, rushCast))
			{
				continue;
			}
			float perp = PerpDistance(position, rushCast);
			if (perp < bestPerp)
			{
				bestPerp = perp;
				best = rushCast;
				found = true;
			}
		}
		if (!found)
		{
			return null;
		}
		float dx = best.Target.X - best.Origin.X;
		float dz = best.Target.Z - best.Origin.Z;
		float length = MathF.Sqrt(dx * dx + dz * dz);
		if (length < 0.5f)
		{
			return null;
		}
		float ux = dx / length;
		float uz = dz / length;
		float rx = position.X - best.Origin.X;
		float rz = position.Z - best.Origin.Z;
		float cross = ux * rz - uz * rx;
		float side = ((cross >= 0f) ? 1f : (-1f));
		if (MathF.Abs(cross) < 0.5f)
		{
			float px = -uz;
			float pz = ux;
			side = (((px * (ArenaCenterX - position.X) + pz * (ArenaCenterZ - position.Z)) >= 0f) ? 1f : (-1f));
		}
		float needed = RushHalfWidth + ThreatMargin + 1f - bestPerp;
		float dist = Math.Clamp(needed, DodgeMinDistance, DodgeDistance);
		Vector3 dodge = new Vector3(position.X - uz * side * dist, position.Y, position.Z + ux * side * dist);
		float ox = dodge.X - ArenaCenterX;
		float oz = dodge.Z - ArenaCenterZ;
		if (ox * ox + oz * oz > ArenaRadius * ArenaRadius)
		{
			Vector3 alternate = new Vector3(position.X + uz * side * dist, position.Y, position.Z - ux * side * dist);
			float ax = alternate.X - ArenaCenterX;
			float az = alternate.Z - ArenaCenterZ;
			dodge = ((ax * ax + az * az <= ArenaRadius * ArenaRadius || ox * ox + oz * oz >= ax * ax + az * az) ? alternate : dodge);
		}
		return dodge;
	}

	private static List<RushCast> Rushes()
	{
		long now = Environment.TickCount64;
		if (now - rushScanAt >= RushCacheMs)
		{
			rushScanAt = now;
			ActiveRushes();
		}
		return rushes;
	}

	private static List<RushCast> ActiveRushes()
	{
		rushes.Clear();
		long now = Environment.TickCount64;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			if (objects[i] is IBattleNpc battleNpc && battleNpc.CastActionId == 44269 && battleNpc.IsCasting)
			{
				Vector3 origin = battleNpc.Position;
				Vector3 target = CastTarget(battleNpc, origin);
				float remain = battleNpc.TotalCastTime - battleNpc.CurrentCastTime;
				rushes.Add(new RushCast
				{
					Origin = origin,
					Target = target,
					EndsAtMs = now + (long)(remain * 1000f)
				});
			}
		}
		return rushes;
	}

	private static unsafe Vector3 CastTarget(IBattleNpc npc, Vector3 origin)
	{
		try
		{
			FFXIVCharacter* character = (FFXIVCharacter*)npc.Address;
			FFXIVClientStructs.FFXIV.Client.Game.Character.CastInfo* info = character->GetCastInfo();
			if (info != null)
			{
				FFXIVClientStructs.FFXIV.Common.Math.Vector3 v = info->TargetLocation;
				if (v.X != 0f || v.Y != 0f || v.Z != 0f)
				{
					return new Vector3(v.X, v.Y, v.Z);
				}
			}
		}
		catch (Exception)
		{
		}
		IPlayerCharacter? localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer != null)
		{
			return localPlayer.Position;
		}
		return origin;
	}

	private static bool InsideRect(Vector3 p, RushCast cast)
	{
		float dx = cast.Target.X - cast.Origin.X;
		float dz = cast.Target.Z - cast.Origin.Z;
		float lengthSq = dx * dx + dz * dz;
		if (lengthSq < 0.25f)
		{
			return false;
		}
		float length = MathF.Sqrt(lengthSq);
		float ux = dx / length;
		float uz = dz / length;
		float rx = p.X - cast.Origin.X;
		float rz = p.Z - cast.Origin.Z;
		float along = rx * ux + rz * uz;
		if (along < -2f || along > length + 3f)
		{
			return false;
		}
		return MathF.Abs(rx * uz - rz * ux) <= RushHalfWidth + ThreatMargin;
	}

	private static float PerpDistance(Vector3 p, RushCast cast)
	{
		float dx = cast.Target.X - cast.Origin.X;
		float dz = cast.Target.Z - cast.Origin.Z;
		float length = MathF.Sqrt(dx * dx + dz * dz);
		if (length < 0.5f)
		{
			return float.MaxValue;
		}
		float rx = p.X - cast.Origin.X;
		float rz = p.Z - cast.Origin.Z;
		return MathF.Abs((dx / length) * rz - (dz / length) * rx);
	}
}
