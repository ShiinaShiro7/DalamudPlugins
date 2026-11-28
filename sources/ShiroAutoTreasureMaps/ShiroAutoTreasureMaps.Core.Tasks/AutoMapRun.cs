using System;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Treasure;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class AutoMapRun(TreasureSession session, TreasureProgress progress) : AutoCommon
{
	public static void Start(Plugin plugin)
	{
		MapRefusal mapRefusal = MapRunReadiness.Blocker(plugin);
		if (mapRefusal != MapRefusal.None)
		{
			RunLog.Info($"Map run refused: {mapRefusal}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoMapRun.cs");
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.MapRun.ChatRefused, Loc.T(MapOutcomes.Reason(mapRefusal))));
		}
		else
		{
			plugin.Controller.StartHeldMap();
		}
	}

	protected override async Task Execute()
	{
		_ = 2;
		try
		{
			PortalStep? portalStep = await PickUpDungeon(session, progress);
			if (portalStep.HasValue)
			{
				PortalStep valueOrDefault = portalStep.GetValueOrDefault();
				if (valueOrDefault != PortalStep.Stop)
				{
					session.Finish(RunEnd.SingleMap);
				}
				return;
			}
			MapResult result = await RunHeldMap(session, progress);
			Exception mapFault = MapFault;
			if (mapFault != null)
			{
				session.RecordFault(mapFault, CancelToken);
				return;
			}
			PortalStep portalStep2 = PortalStep.Skipped;
			if ((result.PortalSeen || result.Refusal == MapRefusal.PortalDug) && result.Outcome != MapOutcome.Cancelled)
			{
				portalStep2 = await EnterPortalAndClear(session, progress);
				if (portalStep2 == PortalStep.Stop)
				{
					return;
				}
			}
			if (MapOutcomes.Final(result.Outcome))
			{
				bool flag = result.Outcome == MapOutcome.Refused && (result.Refusal != MapRefusal.PortalDug || portalStep2 != PortalStep.Cleared);
				session.Finish(flag ? RunEnd.Refused : RunEnd.SingleMap, flag ? result.Refusal : MapRefusal.None);
			}
		}
		catch (Exception exception)
		{
			session.RecordFault(exception, CancelToken);
			throw;
		}
		finally
		{
			ReleaseCombatMovement("map");
		}
	}
}
