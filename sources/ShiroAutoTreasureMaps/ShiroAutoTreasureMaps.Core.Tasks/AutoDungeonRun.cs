using System;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Dungeon;
using ShiroAutoTreasureMaps.Core.Game.Player;
using ShiroAutoTreasureMaps.Core.Localization;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class AutoDungeonRun(TreasureSession session, TreasureProgress progress) : AutoCommon
{
	public static bool CanStart()
	{
		if (DungeonRegistry.Find(Svc.ClientState.TerritoryType) == null)
		{
			RunLog.Info($"Dungeon run refused: territory {Svc.ClientState.TerritoryType} is not a known treasure dungeon.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoDungeonRun.cs");
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Dungeon.ChatNotInDungeon));
			return false;
		}
		if (PartyPresence.InParty() && !Plugin.Instance.Configuration.PartyEnterPortal)
		{
			RunLog.Info("Dungeon run refused: the character is in a party.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoDungeonRun.cs");
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Dungeon.ChatInParty));
			return false;
		}
		return true;
	}

	protected override async Task Execute()
	{
		try
		{
			TreasureDungeonHandler treasureDungeonHandler = DungeonRegistry.Find(Svc.ClientState.TerritoryType);
			if (treasureDungeonHandler == null)
			{
				Diag("Dungeon run: no longer in a known treasure dungeon; nothing to resume.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoDungeonRun.cs");
				session.ActiveDungeon = null;
				session.ClearOwnDungeon();
				session.Finish(RunEnd.DungeonHandedBack);
				return;
			}
			session.MarkOwnDungeon();
			DungeonResult dungeonResult = await RunDungeon(session, progress, treasureDungeonHandler);
			Exception dungeonFault = DungeonFault;
			if (dungeonFault != null)
			{
				session.RecordFault(dungeonFault, CancelToken);
			}
			else if (DungeonOutcomes.Final(dungeonResult.Outcome))
			{
				session.ClearOwnDungeon();
				TreasureSession treasureSession = session;
				DungeonOutcome outcome = dungeonResult.Outcome;
				bool flag = ((outcome <= DungeonOutcome.Expelled || outcome == DungeonOutcome.Left) ? true : false);
				treasureSession.Finish(flag ? RunEnd.Dungeon : RunEnd.DungeonHandedBack);
			}
		}
		catch (Exception exception)
		{
			session.RecordFault(exception, CancelToken);
			throw;
		}
		finally
		{
			ReleaseCombatMovement("dungeon");
		}
	}
}
