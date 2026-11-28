using System;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows;

internal readonly ref struct HitFit
{
	private readonly float savedMinimum;

	public HitFit(float slotUnits)
	{
		Look look = Frame.Look;
		savedMinimum = look.MinHit;
		look.MinHit = MathF.Min(savedMinimum, slotUnits);
	}

	public void Dispose()
	{
		Frame.Look.MinHit = savedMinimum;
	}
}
