using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Market;
using ShiroAutoTreasureMaps.Core.Tasks;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal sealed class MarketSupplyStep : IMapSupplyStep
{
	public const int TaskTimeoutMs = 300000;

	public const int ExtendedTaskTimeoutMs = 600000;

	public string Name => "market";

	public TreasurePhase Phase => TreasurePhase.Buying;

	public int TimeoutMs
	{
		get
		{
			Configuration configuration = Plugin.Instance.Configuration;
			if (configuration == null || configuration.MarketCrossWorld || configuration.MarketBuyAhead || configuration.MarketSaddlebagStore)
			{
				return 600000;
			}
			return 300000;
		}
	}

	public bool SuppliesHeldMap => false;

	public MapSupplyCheck Check(Plugin plugin)
	{
		if (!DecipherOps.Unlocked())
		{
			return MapSupplyCheck.Unable(L.Decipher.NotUnlocked);
		}
		MarketCheck marketCheck = MarketRules.Check(plugin, plugin.Controller.SessionSnapshot, 0);
		if (marketCheck.Blocker == MarketBlocker.Off)
		{
			return MapSupplyCheck.NothingToGive(L.Market.ReasonOff);
		}
		if (!marketCheck.CanBuy)
		{
			return MapSupplyCheck.Unable(MarketRules.Reason(marketCheck.Blocker));
		}
		return MapSupplyCheck.Ready(marketCheck.Available);
	}

	public MapSupplyTask CreateTask()
	{
		return new MarketBuyTask(Plugin.Instance.Controller.SessionSnapshot, 0);
	}
}
