using System;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using Dalamud.Hooking;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.UI.Info;

namespace ShiroAutoTreasureMaps.Core.Market;

internal sealed class MarketHooks : IDisposable
{
	private static MarketHooks? shared;

	private static bool placementFailed;

	private readonly object gate = new object();

	private readonly Hook<InfoProxyItemSearch.Delegates.ProcessRequestResult> requestResultHook;

	private readonly Hook<InfoProxyItemSearch.Delegates.ProcessPurchaseResponse> purchaseResponseHook;

	private ListingsAnswer listingsAnswer;

	private PurchaseAnswer purchaseAnswer;

	public ListingsAnswer Listings
	{
		get
		{
			lock (gate)
			{
				return listingsAnswer;
			}
		}
	}

	public PurchaseAnswer Purchase
	{
		get
		{
			lock (gate)
			{
				return purchaseAnswer;
			}
		}
	}

	public static bool PlacementFailed => placementFailed;

	private unsafe MarketHooks()
	{
		requestResultHook = Svc.Hook.HookFromAddress<InfoProxyItemSearch.Delegates.ProcessRequestResult>(InfoProxyItemSearch.Addresses.ProcessRequestResult.Value, OnRequestResult);
		try
		{
			purchaseResponseHook = Svc.Hook.HookFromAddress<InfoProxyItemSearch.Delegates.ProcessPurchaseResponse>(InfoProxyItemSearch.Addresses.ProcessPurchaseResponse.Value, OnPurchaseResponse);
		}
		catch
		{
			requestResultHook.Dispose();
			throw;
		}
		requestResultHook.Enable();
		purchaseResponseHook.Enable();
	}

	public static MarketHooks? Shared()
	{
		if (shared != null || placementFailed)
		{
			return shared;
		}
		shared = TryCreate();
		placementFailed = shared == null;
		return shared;
	}

	public static void DisposeShared()
	{
		shared?.Dispose();
		shared = null;
	}

	private static MarketHooks? TryCreate()
	{
		if (!MarketBoardOps.Supported())
		{
			RunLog.Warning("Market: a market board function was not found in this game version.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Market\\MarketHooks.cs");
			return null;
		}
		try
		{
			return new MarketHooks();
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, "Market: hooking the market board's answers failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Market\\MarketHooks.cs");
			return null;
		}
	}

	public void Dispose()
	{
		requestResultHook.Dispose();
		purchaseResponseHook.Dispose();
	}

	private unsafe void OnRequestResult(InfoProxyItemSearch* proxy, byte resultCount, int errorCode)
	{
		requestResultHook.Original(proxy, resultCount, errorCode);
		lock (gate)
		{
			listingsAnswer = new ListingsAnswer(listingsAnswer.Sequence + 1, resultCount, errorCode);
		}
	}

	private unsafe void OnPurchaseResponse(InfoProxyItemSearch* proxy, uint itemId, uint errorMessageId)
	{
		purchaseResponseHook.Original(proxy, itemId, errorMessageId);
		lock (gate)
		{
			purchaseAnswer = new PurchaseAnswer(purchaseAnswer.Sequence + 1, itemId, errorMessageId);
		}
	}
}
