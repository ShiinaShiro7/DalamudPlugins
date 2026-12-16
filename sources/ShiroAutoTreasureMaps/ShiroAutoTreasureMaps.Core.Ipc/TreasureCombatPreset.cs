using System;
using System.Buffers;
using System.Text;
using System.Text.Json;

namespace ShiroAutoTreasureMaps.Core.Ipc;

internal static class TreasureCombatPreset
{
	private readonly record struct PresetTrack(string Track, string Option);

	public const string Name = "Auto Treasure Maps";

	public const int Revision = 4;

	public const string AutoTargetModule = "BossMod.Autorotation.MiscAI.AutoTarget";

	private const string NormalMovementModule = "BossMod.Autorotation.MiscAI.NormalMovement";

	private const string CloseToTargetModule = "BossMod.Autorotation.MiscAI.StayCloseToTarget";

	private const string LeylinesModule = "BossMod.Autorotation.MiscAI.StayWithinLeylines";

	private const string PositionalModule = "BossMod.Autorotation.MiscAI.GoToPositional";

	private const string WarriorModule = "BossMod.Autorotation.VeynWAR";

	private const string ViperModule = "BossMod.Autorotation.xan.VPR";

	private const string RotationModulePrefix = "BossMod.Autorotation.xan.";

	private static readonly string[] rotationJobs = new string[20]
	{
		"AST", "BLM", "BRD", "BST", "DNC", "DRG", "DRK", "GNB", "MCH", "MNK",
		"NIN", "PCT", "PLD", "RDM", "RPR", "SAM", "SCH", "SGE", "SMN", "WHM"
	};

	private static readonly string[] roleModules = new string[5] { "Caster", "HealerAI", "MeleeAI", "RangedAI", "TankAI" };

	private static readonly PresetTrack[] autoTargetTracks = new PresetTrack[4]
	{
		new PresetTrack("General", "Aggressive"),
		new PresetTrack("Retarget", "NoTarget"),
		new PresetTrack("FATE", "Disabled"),
		new PresetTrack("TreasureHunt", "Disabled")
	};

	private static readonly PresetTrack[] movementTracks = new PresetTrack[1]
	{
		new PresetTrack("Destination", "Pathfind")
	};

	private static readonly PresetTrack[] leylinesTracks = new PresetTrack[3]
	{
		new PresetTrack("Use Retrace", "Yes"),
		new PresetTrack("Use Between The Lines", "Yes"),
		new PresetTrack("Goal", "Enabled")
	};

	private static readonly PresetTrack[] modernLeylinesTracks = new PresetTrack[1]
	{
		new PresetTrack("Goal", "Enabled")
	};

	private static readonly PresetTrack[] rotationTracks = new PresetTrack[1]
	{
		new PresetTrack("Targeting", "Auto")
	};

	private static readonly PresetTrack[] viperTracks = new PresetTrack[2]
	{
		new PresetTrack("Targeting", "Auto"),
		new PresetTrack("WrithingSnap", "Ranged")
	};

	private static readonly PresetTrack[] warriorTracks = new PresetTrack[4]
	{
		new PresetTrack("AOE", "AutoFinishCombo"),
		new PresetTrack("Burst", "Spend"),
		new PresetTrack("Infuriate", "ForceIfNoNC"),
		new PresetTrack("Tomahawk", "Opener")
	};

	public const string TargetingTrack = "Targeting";

	public const string ManualTargeting = "Manual";

	public const string TankModule = "BossMod.Autorotation.xan.TankAI";

	public const string PersonalMitigationTrack = "Personal mits";

	public const string PersonalMitigationOff = "Disabled";

	public const string AutoTargetTrack = "General";

	public const string PassiveAutoTarget = "Passive";

	private static string? serialized;

	private static string? serializedModern;

	private static string[]? targetingModules;

	public static string[] TargetingModules => targetingModules ?? (targetingModules = BuildTargetingModules());

	public static string GetSerialized()
	{
		return serialized ?? (serialized = Serialize(includeLegacyRotations: true));
	}

	public static string GetSerializedModern()
	{
		return serializedModern ?? (serializedModern = Serialize(includeLegacyRotations: false));
	}

	public static bool HasLegacyRotationModules(string? serializedPreset)
	{
		return serializedPreset != null && (serializedPreset.Contains("BossMod.Autorotation.xan.") || serializedPreset.Contains("BossMod.Autorotation.VeynWAR"));
	}

	public static bool HasModernMovementCore(string? serializedPreset)
	{
		return serializedPreset != null && serializedPreset.Contains("BossMod.Autorotation.MiscAI.AutoTarget") && serializedPreset.Contains("BossMod.Autorotation.MiscAI.NormalMovement");
	}

	private static string[] BuildTargetingModules()
	{
		string[] array = new string[rotationJobs.Length + 1];
		for (int i = 0; i < rotationJobs.Length; i++)
		{
			array[i] = "BossMod.Autorotation.xan." + rotationJobs[i];
		}
		array[rotationJobs.Length] = "BossMod.Autorotation.xan.VPR";
		return array;
	}

	private static string Serialize(bool includeLegacyRotations)
	{
		ArrayBufferWriter<byte> arrayBufferWriter = new ArrayBufferWriter<byte>();
		using (Utf8JsonWriter utf8JsonWriter = new Utf8JsonWriter(arrayBufferWriter))
		{
			utf8JsonWriter.WriteStartObject();
			utf8JsonWriter.WriteString("Name", "Auto Treasure Maps");
			utf8JsonWriter.WriteStartObject("Modules");
			WriteModule(utf8JsonWriter, "BossMod.Autorotation.MiscAI.AutoTarget", autoTargetTracks);
			WriteModule(utf8JsonWriter, "BossMod.Autorotation.MiscAI.StayCloseToTarget", default);
			WriteModule(utf8JsonWriter, "BossMod.Autorotation.MiscAI.NormalMovement", movementTracks);
			WriteModule(utf8JsonWriter, "BossMod.Autorotation.MiscAI.StayWithinLeylines", includeLegacyRotations ? leylinesTracks : modernLeylinesTracks);
			WriteModule(utf8JsonWriter, "BossMod.Autorotation.MiscAI.GoToPositional", default);
			if (includeLegacyRotations)
			{
				WriteModule(utf8JsonWriter, "BossMod.Autorotation.VeynWAR", warriorTracks);
				WriteModule(utf8JsonWriter, "BossMod.Autorotation.xan.VPR", viperTracks);
				for (int i = 0; i < rotationJobs.Length; i++)
				{
					WriteModule(utf8JsonWriter, "BossMod.Autorotation.xan." + rotationJobs[i], rotationTracks);
				}
				for (int j = 0; j < roleModules.Length; j++)
				{
					WriteModule(utf8JsonWriter, "BossMod.Autorotation.xan." + roleModules[j], default);
				}
			}
			utf8JsonWriter.WriteEndObject();
			utf8JsonWriter.WriteEndObject();
		}
		return Encoding.UTF8.GetString(arrayBufferWriter.WrittenSpan);
	}

	private static void WriteModule(Utf8JsonWriter writer, string module, ReadOnlySpan<PresetTrack> tracks)
	{
		writer.WriteStartArray(module);
		for (int i = 0; i < tracks.Length; i++)
		{
			writer.WriteStartObject();
			writer.WriteString("Track", tracks[i].Track);
			writer.WriteString("Option", tracks[i].Option);
			writer.WriteEndObject();
		}
		writer.WriteEndArray();
	}
}
