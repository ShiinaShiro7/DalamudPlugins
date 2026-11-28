using System.Numerics;

namespace ShiroAutoTreasureMaps.Core.Travel;

internal readonly record struct CityInn(uint CityTerritoryId, uint CityAetheryteId, uint InnTerritoryId, uint InnkeeperBaseId, Vector3 InnkeeperPosition);
