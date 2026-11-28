using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace ShiroAutoTreasureMaps.Core.Travel;

internal static class GrandCompanyInns
{
	private static readonly CityInn limsaLominsa = new CityInn(128u, 8u, 177u, 1000974u, new Vector3(15.42688f, 39.99999f, 12.466553f));

	private static readonly CityInn gridania = new CityInn(132u, 2u, 179u, 1000102u, new Vector3(25.6627f, -8f, 99.74237f));

	private static readonly CityInn uldah = new CityInn(130u, 9u, 178u, 1001976u, new Vector3(28.85994f, 6.999999f, -80.12716f));

	public static CityInn For(byte grandCompany)
	{
		return grandCompany switch
		{
			2 => gridania, 
			3 => uldah, 
			_ => limsaLominsa, 
		};
	}

	public unsafe static CityInn ForPlayer()
	{
		PlayerState* ptr = PlayerState.Instance();
		return For((byte)((ptr != null) ? ptr->GrandCompany : 0));
	}
}
