using System;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Tasks;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed class StayInPlaceTransit : ITransitStrategy
{
	private const int DrawResultMs = 30000;

	private const int FinalNotion = 4;

	public static readonly StayInPlaceTransit Instance = new StayInPlaceTransit();

	private static ReadOnlySpan<uint> Results => new uint[5] { 11269u, 11262u, 11260u, 9353u, 9352u };

	private StayInPlaceTransit()
	{
	}

	public async Task<bool> Run(AutoCommon.DungeonContext context, AdvanceOutcome advance)
	{
		context.Status = "Waiting for the draw";
		bool result = await context.WaitUntil(() => context.TryGetMessage(Results, advance.SinceMs, out var _) || context.FieldBusy() || context.Zoning || !context.InDungeon, DrawResultMs, "draw result");
		if (context.TryGetMessage(Results, advance.SinceMs, out var message))
		{
			int num = ((message.Id == 11269 && message.TryGetParameter(0, out var value)) ? value : 0);
			if (num == 4)
			{
				context.Dungeon.MarkFinalRound();
			}
			context.Diag($"dungeon-draw: {DungeonLogMessages.NameOf(message.Id)}{((num == 0) ? string.Empty : $", notion {num}")}, round {context.Dungeon.Round} of {context.Profile.Rounds}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
      if (message.Id == DungeonLogMessages.SummonResult)
      {
        bool kalypso = false;
        for (int i = 0; i < 3 && !kalypso; i++)
        {
          if (message.TryGetParameter(i, out var p) && p == 12033)
          {
            kalypso = true;
          }
        }
        if (kalypso)
        {
          context.Status = "Waiting out Kalypso";
          context.Diag("dungeon-draw: the summon failed and Kalypso appeared; waiting for her outcome before doing anything else.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonTransits.cs");
          await context.WaitUntil(() => context.FieldBusy() || context.Zoning || !context.InDungeon, DrawResultMs, "kalypso outcome");
        }
      }
		}
		return result;
	}
}
