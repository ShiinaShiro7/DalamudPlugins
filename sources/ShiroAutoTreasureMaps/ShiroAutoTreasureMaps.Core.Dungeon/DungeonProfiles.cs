using System;
using System.Numerics;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal static class DungeonProfiles
{
	public static readonly DungeonProfile CenoteJaJaGural = new DungeonProfile("cenote-ja-ja-gural", 43557u, 1209u, 993u, DungeonKind.Gate, 5, new uint[4] { 2013860u, 2013861u, 2013862u, 2013863u }, new uint[8] { 2013864u, 2013865u, 2013866u, 2013867u, 2013868u, 2013869u, 2013870u, 2013871u }, Array.Empty<uint>(), new GateCircle[8]
	{
		new GateCircle(2013864u, new Vector3(-36.9f, -400.1f, 340.1f)),
		new GateCircle(2013865u, new Vector3(36.9f, -400.1f, 340.1f)),
		new GateCircle(2013866u, new Vector3(-36.9f, -400.3f, 155.2f)),
		new GateCircle(2013867u, new Vector3(36.8f, -400.3f, 155.1f)),
		new GateCircle(2013868u, new Vector3(123.2f, -290.3f, -17.9f)),
		new GateCircle(2013869u, new Vector3(196.9f, -290.3f, -17.9f)),
		new GateCircle(2013870u, new Vector3(-233.8f, -169.3f, -181.9f)),
		new GateCircle(2013871u, new Vector3(-160f, -169.3f, -181.9f))
	}, new uint[1] { 2000139u }, new uint[2] { 13240u, 13241u }, new uint[5] { 13242u, 13243u, 13244u, 13245u, 13246u }, Array.Empty<uint>(), Array.Empty<uint>(), Array.Empty<uint>(), Verified: true);

	public static readonly DungeonProfile VaultOneiron = new DungeonProfile("vault-oneiron", 46185u, 1279u, 1060u, DungeonKind.Slot, 5, new uint[3] { 2014741u, 2014742u, 2014743u }, new uint[1] { 2014790u }, Array.Empty<uint>(), Array.Empty<GateCircle>(), new uint[1] { 2000139u }, new uint[2] { 14014u, 14015u }, new uint[5] { 14016u, 14017u, 14018u, 14019u, 14020u }, new uint[5] { 14000u, 14002u, 13997u, 14006u, 14008u }, new uint[1] { 2014791u }, new uint[1] { 2014792u }, Verified: true);

	public static readonly DungeonProfile GymnasionAgonon = new DungeonProfile("gymnasion-agonon", 39591u, 1123u, 664u, DungeonKind.Slot, 5, Array.Empty<uint>(), new uint[1] { 2009598u }, Array.Empty<uint>(), Array.Empty<GateCircle>(), new uint[1] { 2000139u }, Array.Empty<uint>(), Array.Empty<uint>(), Array.Empty<uint>(), Array.Empty<uint>(), Array.Empty<uint>(), Verified: false);
}
