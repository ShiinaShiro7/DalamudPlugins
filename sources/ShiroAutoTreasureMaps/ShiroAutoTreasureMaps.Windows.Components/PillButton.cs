using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class PillButton
{
	public enum Emphasis
	{
		Ghost,
		Tinted,
		Filled
	}

	private const float DefaultHeight = 28f;

	private const float Slack = 4f;

	public static float Width(string label, FontAwesomeIcon? icon = null)
	{
		Look look = Frame.Look;
		float globalScale = ImGuiHelpers.GlobalScale;
		float num;
		if (icon.HasValue)
		{
			FontAwesomeIcon valueOrDefault = icon.GetValueOrDefault();
			num = TextDraw.IconSize(valueOrDefault).X + look.SpaceSmall * globalScale;
		}
		else
		{
			num = 0f;
		}
		float num2 = num;
		return (look.SpaceMedium * 2f + 4f) * globalScale + num2 + TextDraw.Measure(label).X;
	}

	public static bool Draw(string id, string label, Vector4 accent, Emphasis emphasis = Emphasis.Tinted, FontAwesomeIcon? icon = null, bool enabled = true, float height = 28f, string? tooltip = null)
	{
		ButtonStyle style = emphasis switch
		{
			Emphasis.Filled => ButtonStyle.Prominent, 
			Emphasis.Tinted => ButtonStyle.Tinted, 
			_ => ButtonStyle.Plain, 
		};
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 size = new Vector2(Width(label, icon), height * globalScale);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		bool flag = false;
		ImGui.PushID(id);
		ImGui.BeginDisabled(!enabled);
		using (GlassworkSizes.FitHit(size.Y))
		{
			GlassworkSizes.CenterInSlot(size.Y, GlassworkSizes.HitHeight(ButtonSize.Small));
			string text;
			if (icon.HasValue)
			{
				FontAwesomeIcon valueOrDefault = icon.GetValueOrDefault();
				text = IconGlyphs.Of(valueOrDefault);
			}
			else
			{
				text = string.Empty;
			}
			string text2 = text;
			Color? tint = ((emphasis == Emphasis.Ghost) ? ((Color?)null) : new Color?(Styling.ToGlasswork(accent)));
			flag = Gw.Button(label, style, ButtonSize.Small, text2, size.X / globalScale, tint);
			if (tooltip != null)
			{
				Gw.Tooltip(tooltip);
			}
		}
		ImGui.EndDisabled();
		ImGui.PopID();
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(size);
		return flag & enabled;
	}
}
