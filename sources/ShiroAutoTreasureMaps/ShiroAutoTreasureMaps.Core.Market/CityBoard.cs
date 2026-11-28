using System.Numerics;

namespace ShiroAutoTreasureMaps.Core.Market;

internal readonly record struct CityBoard(MarketBoardChoice Choice, uint TerritoryId, Vector3 Position, uint AetheryteId, uint UnlockQuestId, MarketBoardRoute Route);
