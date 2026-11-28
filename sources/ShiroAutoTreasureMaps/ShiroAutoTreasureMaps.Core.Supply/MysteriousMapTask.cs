using System;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal sealed class MysteriousMapTask : MapSupplyTask
{
	private const string Scope = "supply-mysterious";

	private const float VendorReachMeters = 4f;

	private const int PickWaitMs = 3000;

	private const int ConfirmationWaitMs = 10000;

	private const int ArrivalWaitMs = 10000;

	private const int LeaveWaitMs = 6000;

	private const int ClickPollFrames = 1;

	private const int DialogPollFrames = 3;

	protected override async Task<MapSupplyAnswer> Supply()
	{
		Plugin instance = Plugin.Instance;
		TreasureCatalog catalog = instance.Catalog;
		if (!catalog.TryGetByTimewornItem(MysteriousMapOps.MapItemId, out var tier))
		{
			return MapSupplyAnswer.Empty(L.Maps.MysteriousReasonTierOff);
		}
		int price = MysteriousMapOps.Price;
		int num = MysteriousMapOps.TomestonesHeld();
		if (num < price)
		{
			Diag($"Supply: {num} {MysteriousMapOps.TomestoneName} held, {price} needed for a Mysterious Map.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MysteriousMapTask.cs");
			return MapSupplyAnswer.Empty(L.Maps.MysteriousReasonTomestones);
		}
		Status = "Travelling to Auriana";
		Diag($"Supply: buying {tier.Name} (item {tier.TimewornItemId}) from Auriana for {price} {MysteriousMapOps.TomestoneName}, {num} held.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MysteriousMapTask.cs");
		if (!(await TravelTo(156u, MysteriousMapOps.VendorPosition, 4f)))
		{
			return GiveUp(L.Maps.MysteriousReasonTravel, "the trip to Revenant's Toll did not arrive");
		}
		IGameObject vendor = await ApproachObject(1008119u, "supply-mysterious");
		bool flag = vendor == null;
		if (!flag)
		{
			flag = !(await ReadyToInteract("supply-mysterious"));
		}
		if (flag)
		{
			return GiveUp(L.Maps.MysteriousReasonTravel, $"Auriana (BaseId {1008119u}) could not be reached");
		}
		using (CancelToken.Register(DeclineOnStop))
		{
			Status = "Talking to Auriana";
			if (!(await InteractWithObject(vendor, MysteriousMapOps.MenuOpen, "supply-mysterious")))
			{
				await LeaveDialog();
				return GiveUp(L.Maps.MysteriousReasonNoMenu, "Auriana's menu did not open");
			}
			string[] entries = MysteriousMapOps.MenuEntries();
			int entry = MysteriousMapOps.FindExchangeEntry(entries);
			if (entry == -1)
			{
				await LeaveDialog();
				return GiveUp(L.Maps.MysteriousReasonNoMenu, "no entry reads the exchange among [" + string.Join(" | ", entries) + "]");
			}
			if (!(await WaitUntilTimed(() => MysteriousMapOps.ChooseExchange(entry), 3000, "mysterious map menu pick", 1)))
			{
				await LeaveDialog();
				return GiveUp(L.Maps.MysteriousReasonNoMenu, $"menu entry {entry} could not be chosen");
			}
			Svc.Chat.Print("[ATM] " + Loc.T(L.Maps.MysteriousChatBuying, price, MysteriousMapOps.TomestoneName));
			if (!(await AwaitConfirmation()))
			{
				string shown = MysteriousMapOps.ConfirmationText();
				await LeaveDialog();
				return GiveUp(L.Maps.MysteriousReasonNoOffer, "no trade confirmation came (last question shown: '" + shown + "')");
			}
			if (!(await WaitUntilTimed(MysteriousMapOps.AnswerYes, 3000, "mysterious map yes", 1)))
			{
				await LeaveDialog();
				return GiveUp(L.Maps.MysteriousReasonNoOffer, "the trade confirmation closed before Yes");
			}
			bool arrived = await AwaitMap(catalog, tier);
			await LeaveDialog();
			if (!arrived)
			{
				return GiveUp(L.Maps.MysteriousReasonNotReceived, $"{tier.Name} was not in the bags {10000} ms after Yes");
			}
			Diag($"Supply: {tier.Name} is in the bags; {MysteriousMapOps.TomestonesHeld()} {MysteriousMapOps.TomestoneName} left. The bag step deciphers it next.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MysteriousMapTask.cs");
			return MapSupplyAnswer.Supplied;
		}
	}

	private async Task<bool> AwaitConfirmation()
	{
		long deadline = Environment.TickCount64 + 10000;
		bool sawTalk = false;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			if (MysteriousMapOps.ConfirmationShown(out string shownText))
			{
				Diag("Supply: Auriana asks '" + shownText + "'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MysteriousMapTask.cs");
				return true;
			}
			if (NpcInteraction.TalkOpen())
			{
				sawTalk = true;
				NpcInteraction.ProgressTalk();
			}
			else
			{
				if (NpcInteraction.SelectYesnoOpen())
				{
					Diag("Supply: a confirmation that is not the trade's showed up: '" + NpcInteraction.SelectYesnoText() + "'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MysteriousMapTask.cs");
					return false;
				}
				if (sawTalk && MysteriousMapOps.MenuOpen())
				{
					Diag("Supply: Auriana's menu came back after her talk, with [" + string.Join(" | ", MysteriousMapOps.MenuEntries()) + "].", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MysteriousMapTask.cs");
					return false;
				}
			}
			await NextFrame(3);
		}
		return false;
	}

	private async Task<bool> AwaitMap(TreasureCatalog catalog, TreasureTier tier)
	{
		long deadline = Environment.TickCount64 + 10000;
		OwnedMap map;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			if (MapBag.TryFind(catalog, tier.Rank, out map))
			{
				return true;
			}
			if (NpcInteraction.TalkOpen())
			{
				NpcInteraction.ProgressTalk();
			}
			await NextFrame(3);
		}
		return MapBag.TryFind(catalog, tier.Rank, out map);
	}

	private async Task LeaveDialog()
	{
		long deadline = Environment.TickCount64 + 6000;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			if (NpcInteraction.TalkOpen())
			{
				NpcInteraction.ProgressTalk();
			}
			else if (NpcInteraction.SelectYesnoOpen())
			{
				NpcInteraction.AnswerNo();
			}
			else
			{
				if (!MysteriousMapOps.MenuOpen())
				{
					return;
				}
				MysteriousMapOps.LeaveMenu();
			}
			await NextFrame(3);
		}
		Diag("Supply: Auriana's dialog was still open after leaving it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MysteriousMapTask.cs");
	}

	private void DeclineOnStop()
	{
		try
		{
			if (MysteriousMapOps.DeclineConfirmation())
			{
				Diag("Supply: stopped with the trade's confirmation open; answered No.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MysteriousMapTask.cs");
			}
		}
		catch (Exception ex)
		{
			Warn("Supply: answering the trade's confirmation on stop threw: " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MysteriousMapTask.cs");
		}
	}

	private MapSupplyAnswer GiveUp(LocString reason, string detail)
	{
		if (CancelToken.IsCancellationRequested)
		{
			return MapSupplyAnswer.Cancelled;
		}
		Warn("Supply: giving up on Mysterious Maps for this run: " + detail + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MysteriousMapTask.cs");
		Plugin.Instance.Controller.SessionSnapshot?.NoteMysteriousMapGaveUp();
		Svc.Chat.PrintError("[ATM] " + Loc.T(L.Maps.MysteriousChatFailed, Loc.T(reason)));
		return MapSupplyAnswer.Empty(reason);
	}
}
