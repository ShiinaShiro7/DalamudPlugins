using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class PageHeader
{
	private const float BottomGap = 14f;

	public static void Draw(string title, string subtitle, Vector4? subtitleColor = null)
	{
		Gw.Heading(title);
		ImU8String text = subtitle;
		Color value;
		if (subtitleColor.HasValue)
		{
			Vector4 valueOrDefault = subtitleColor.GetValueOrDefault();
			value = Styling.ToGlasswork(valueOrDefault);
		}
		else
		{
			value = Frame.Look.SecondaryLabel;
		}
		Gw.TextWrapped(text, TextRole.Body, value);
		Styling.VSpace(14f);
	}
}
