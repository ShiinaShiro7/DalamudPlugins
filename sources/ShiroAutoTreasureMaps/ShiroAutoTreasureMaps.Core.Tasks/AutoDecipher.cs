using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Treasure;
using ECommons.DalamudServices;
using clib.Services;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class AutoDecipher(TreasureTier tier, DecipherRoute route) : AutoCommon
{
	private const string DirectWord = "direct";

	public static void HandleCommand(string arguments, Plugin plugin)
	{
		DecipherRoute decipherRoute = DecipherRoute.Menu;
		string text = arguments;
		if (CommandWords.StartsWith(text, "direct"))
		{
			decipherRoute = DecipherRoute.Direct;
			text = CommandWords.After(text, "direct");
		}
		if (text.Length == 0)
		{
			StartNext(plugin, decipherRoute);
		}
		else if (!Refused(DecipherReadiness.Blocker(plugin)))
		{
			OwnedMap pick;
			TreasureTier named;
			switch (DecipherReadiness.Find(plugin.Catalog, plugin.Configuration, text, out pick, out named))
			{
			case MapQueryResult.Found:
				Start(pick.Tier, decipherRoute);
				break;
			case MapQueryResult.NotInBags:
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Decipher.ChatNotInBags, named.Name));
				break;
			default:
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Decipher.ChatUnknownTier, text));
				break;
			}
		}
	}

	public static void StartNext(Plugin plugin, DecipherRoute route = DecipherRoute.Menu)
	{
		if (!Refused(DecipherReadiness.Blocker(plugin)) && !Refused(DecipherReadiness.PickNext(plugin.Catalog, plugin.Configuration, out var pick)))
		{
			Start(pick.Tier, route);
		}
	}

	protected override async Task Execute()
	{
		Status = "Deciphering " + tier.Name;
		DecipherIssue decipherIssue = await DecipherMap(tier, route);
		switch (decipherIssue)
		{
		case DecipherIssue.None:
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Decipher.ChatDone, tier.Name));
			break;
		default:
			if (!CancelToken.IsCancellationRequested)
			{
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Decipher.ChatFailed, tier.Name, Loc.T(DecipherIssues.Reason(decipherIssue))));
				break;
			}
			goto case DecipherIssue.Cancelled;
		case DecipherIssue.Cancelled:
			Diag("Decipher: cancelled.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoDecipher.cs");
			break;
		}
	}

	private static void Start(in TreasureTier tier, DecipherRoute route)
	{
		ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Decipher.ChatStarted, tier.Name));
		clib.Services.Svc.Automation.Start(new AutoDecipher(tier, route));
	}

	private static bool Refused(DecipherIssue issue)
	{
		if (issue == DecipherIssue.None)
		{
			return false;
		}
		RunLog.Info($"Decipher refused: {issue}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoDecipher.cs");
		ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Decipher.ChatRefused, Loc.T(DecipherIssues.Reason(issue))));
		return true;
	}
}
