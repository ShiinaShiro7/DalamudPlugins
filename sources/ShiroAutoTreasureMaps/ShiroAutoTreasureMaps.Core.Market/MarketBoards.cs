using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Travel;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace ShiroAutoTreasureMaps.Core.Market;

internal static class MarketBoards
{
	public static readonly uint[] ObjectIds = new uint[5] { 2000073u, 2000402u, 2000440u, 2000442u, 2010285u };

	private const uint CrystariumBoardQuestId = 68817u;

	private const int ReliableCount = 2;

	private static readonly CityBoard[] cities = new CityBoard[8]
	{
		new CityBoard(MarketBoardChoice.LimsaLominsa, 129u, new Vector3(-118.97f, 17.99f, 20.95f), 8u, 0u, MarketBoardRoute.Aetheryte),
		new CityBoard(MarketBoardChoice.OldSharlayan, 962u, new Vector3(19.77f, 2.38f, -35.58f), 182u, 0u, MarketBoardRoute.Aetheryte),
		new CityBoard(MarketBoardChoice.Tuliyollal, 1185u, new Vector3(2.94f, -14f, 135.82f), 216u, 0u, MarketBoardRoute.Aethernet),
		new CityBoard(MarketBoardChoice.Kugane, 628u, new Vector3(2.5f, 4f, 47.96f), 111u, 0u, MarketBoardRoute.Aethernet),
		new CityBoard(MarketBoardChoice.UlDah, 131u, new Vector3(149.09f, 4f, -32.5f), 9u, 0u, MarketBoardRoute.District),
		new CityBoard(MarketBoardChoice.Crystarium, 819u, new Vector3(-49.76f, -7.49f, 132.16f), 133u, 68817u, MarketBoardRoute.Aethernet),
		new CityBoard(MarketBoardChoice.Ishgard, 419u, new Vector3(-152.81f, -12.53f, -41.98f), 70u, 0u, MarketBoardRoute.District),
		new CityBoard(MarketBoardChoice.Gridania, 133u, new Vector3(150.89f, 15.78f, -135.66f), 2u, 0u, MarketBoardRoute.District)
	};

	public static ReadOnlySpan<CityBoard> Cities => cities;

	public static CityBoard Resolve(MarketBoardChoice choice)
	{
		if (choice != MarketBoardChoice.Automatic)
		{
			for (int i = 0; i < cities.Length; i++)
			{
				if (cities[i].Choice == choice)
				{
					return cities[i];
				}
			}
		}
		uint territoryType = Svc.ClientState.TerritoryType;
		for (int j = 0; j < 2; j++)
		{
			if (cities[j].TerritoryId == territoryType)
			{
				return cities[j];
			}
		}
		for (int k = 0; k < 2; k++)
		{
			if (ZoneAetherytes.IsAttuned(cities[k].AetheryteId))
			{
				return cities[k];
			}
		}
		return cities[0];
	}

	public static bool Reachable(in CityBoard board)
	{
		if (board.UnlockQuestId != 0 && !QuestManager.IsQuestComplete(board.UnlockQuestId))
		{
			return false;
		}
		if (Svc.ClientState.TerritoryType != board.TerritoryId)
		{
			return ZoneAetherytes.IsAttuned(board.AetheryteId);
		}
		return true;
	}
}
