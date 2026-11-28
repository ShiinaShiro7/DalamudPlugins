using System;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Tasks;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed class StayInPlaceTransit : ITransitStrategy
{
	private const int DrawResultMs = 20000;

	private const int FinalNotion = 4;

	public static readonly StayInPlaceTransit Instance = new StayInPlaceTransit();

	private static ReadOnlySpan<uint> Results => new uint[3] { 11269u, 11262u, 11260u };

	private StayInPlaceTransit()
	{
	}

	public async Task<bool> Run(AutoCommon.DungeonContext context, AdvanceOutcome advance)
	{
		context.Status = "Waiting for the draw";
		bool result = await context.WaitUntil(() => context.TryGetMessage(Results, advance.SinceMs, out var _) || context.FieldBusy() || context.Zoning || !context.InDungeon, 20000, "draw result");
		if (context.TryGetMessage(Results, advance.SinceMs, out var message))
		{
			int num = ((message.Id == 11269 && message.TryGetParameter(0, out var value)) ? value : 0);
			if (num == 4)
			{
				context.Dungeon.MarkFinalRound();
			}
			context.Diag($"dungeon-draw: {DungeonLogMessages.NameOf(message.Id)}{((num == 0) ? string.Empty : $", notion {num}")}, round {context.Dungeon.Round} of {context.Profile.Rounds}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
		}
		return result;
	}
}
