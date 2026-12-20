using System;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class LootRollMachine
{
	private static long nextRollAtMs;

	public static void Tick()
	{
		var controller = Plugin.Instance.Controller;
		var configuration = Plugin.Instance.Configuration;
		LootRoll choice = (controller.WorkModeActive ? configuration.WorkLootRoll : configuration.LootRoll);
		if (choice == LootRoll.Manual || !controller.Running || controller.Paused || LootRolls.Pending(static _ => true) == 0)
		{
			return;
		}
		long now = Environment.TickCount64;
		if (now >= nextRollAtMs)
		{
			LootRolls.Roll(choice, static _ => true);
			nextRollAtMs = now + Random.Shared.Next(800, 1501);
		}
	}
}
