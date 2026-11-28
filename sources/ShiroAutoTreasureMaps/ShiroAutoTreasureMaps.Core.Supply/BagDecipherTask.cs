using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Treasure;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal sealed class BagDecipherTask : MapSupplyTask
{
	private const string Scope = "supply-bags";

	protected override async Task<MapSupplyAnswer> Supply()
	{
		Plugin instance = Plugin.Instance;
		DecipherIssue decipherIssue = DecipherReadiness.PickNext(instance.Catalog, instance.Configuration, out var pick);
		if (decipherIssue != DecipherIssue.None)
		{
			Diag($"Supply: nothing to decipher from the bags ({decipherIssue}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\BagDecipherTask.cs");
			return MapSupplyAnswer.Empty(DecipherIssues.Reason(decipherIssue));
		}
		TreasureTier tier = pick.Tier;
		Status = "Deciphering " + tier.Name;
		await FreeForDecipher("supply-bags");
		if (CancelToken.IsCancellationRequested)
		{
			return MapSupplyAnswer.Cancelled;
		}
		Diag($"Supply: deciphering {tier.Name} from the bags ({pick.Count} held).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\BagDecipherTask.cs");
		Svc.Chat.Print("[ATM] " + Loc.T(L.Decipher.ChatStarted, tier.Name));
		DecipherIssue decipherIssue2 = await DecipherMap(tier, DecipherRoute.Menu);
		switch (decipherIssue2)
		{
		case DecipherIssue.None:
			Svc.Chat.Print("[ATM] " + Loc.T(L.Decipher.ChatDone, tier.Name));
			return MapSupplyAnswer.Supplied;
		default:
			if (!CancelToken.IsCancellationRequested)
			{
				LocString locString = DecipherIssues.Reason(decipherIssue2);
				if (decipherIssue2 - 10 <= DecipherIssue.NotLoggedIn)
				{
					return MapSupplyAnswer.Empty(locString);
				}
				Svc.Chat.PrintError("[ATM] " + Loc.T(L.Decipher.ChatFailed, tier.Name, Loc.T(locString)));
				return MapSupplyAnswer.Failed(locString);
			}
			goto case DecipherIssue.Cancelled;
		case DecipherIssue.Cancelled:
			return MapSupplyAnswer.Cancelled;
		}
	}
}
