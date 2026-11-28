using System.Collections.Generic;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal static class MapSupplyChain
{
	private static readonly IMapSupplyStep[] steps = new IMapSupplyStep[5]
	{
		new BagSupplyStep(),
		new SaddlebagSupplyStep(),
		new GatherSupplyStep(),
		new MysteriousMapSupplyStep(),
		new MarketSupplyStep()
	};

	public static IReadOnlyList<IMapSupplyStep> Steps => steps;

	public static MapSupplyCheck Check(Plugin plugin)
	{
		int num = 0;
		bool flag = false;
		MapSupplyCheck? mapSupplyCheck = null;
		MapSupplyCheck? mapSupplyCheck2 = null;
		for (int i = 0; i < steps.Length; i++)
		{
			MapSupplyCheck mapSupplyCheck3 = steps[i].Check(plugin);
			if (mapSupplyCheck3.CanSupply)
			{
				flag = true;
				num += mapSupplyCheck3.Available;
				continue;
			}
			MapSupplyCheck valueOrDefault = mapSupplyCheck.GetValueOrDefault();
			if (!mapSupplyCheck.HasValue)
			{
				valueOrDefault = mapSupplyCheck3;
				mapSupplyCheck = valueOrDefault;
			}
			if (mapSupplyCheck3.Blocked)
			{
				valueOrDefault = mapSupplyCheck2.GetValueOrDefault();
				if (!mapSupplyCheck2.HasValue)
				{
					valueOrDefault = mapSupplyCheck3;
					mapSupplyCheck2 = valueOrDefault;
				}
			}
		}
		if (flag)
		{
			return MapSupplyCheck.Ready(num);
		}
		return mapSupplyCheck2 ?? mapSupplyCheck ?? MapSupplyCheck.Unable(default);
	}
}
