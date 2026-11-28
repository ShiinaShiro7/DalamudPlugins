using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class IconButton
{
	public static bool Draw(FontAwesomeIcon icon, string id, float size, Vector4? color = null, string? tooltip = null, bool enabled = true)
	{
		ButtonSize size2 = ((!(size <= GlassworkSizes.Height(ButtonSize.Small))) ? ((size <= GlassworkSizes.Height(ButtonSize.Regular)) ? ButtonSize.Regular : ButtonSize.Large) : ButtonSize.Small);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		bool flag = false;
		ImGui.PushID(id);
		ImGui.BeginDisabled(!enabled);
		using (GlassworkSizes.FitHit(size))
		{
			Vector2 cursorScreenPos2 = cursorScreenPos;
			cursorScreenPos2.X = cursorScreenPos.X + (size - GlassworkSizes.Height(size2)) * 0.5f;
			ImGui.SetCursorScreenPos(cursorScreenPos2);
			GlassworkSizes.CenterInSlot(size, GlassworkSizes.HitHeight(size2));
			Color? color2;
			if (color.HasValue)
			{
				Vector4 valueOrDefault = color.GetValueOrDefault();
				color2 = Styling.ToGlasswork(valueOrDefault);
			}
			else
			{
				color2 = null;
			}
			Color? tint = color2;
			flag = Gw.IconButton(IconGlyphs.Of(icon), ButtonStyle.Plain, size2, tooltip ?? string.Empty, tint);
		}
		ImGui.EndDisabled();
		ImGui.PopID();
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(size, size));
		return flag & enabled;
	}
}
