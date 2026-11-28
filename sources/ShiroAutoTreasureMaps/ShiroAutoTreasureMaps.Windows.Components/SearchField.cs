using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class SearchField
{
	public const int DefaultMaxLength = 64;

	public const float DefaultHeight = 36f;

	private const float ClearGap = 4f;

	private static readonly string searchGlyph = FontAwesomeIcon.Search.ToIconString();

	private static readonly string clearGlyph = FontAwesomeIcon.Times.ToIconString();

	public static bool Draw(string id, string hint, ref string text, ref bool focused, float width, float height = 36f, bool requestFocus = false, int maxLength = 64)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = height * globalScale;
		bool flag = text.Length > 0;
		float num2 = GlassworkSizes.Height(ButtonSize.Small);
		float num3 = (flag ? (num2 + 4f * globalScale) : 0f);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		ImGui.PushID(id);
		bool result = false;
		using (GlassworkSizes.FitHit(num))
		{
			GlassworkSizes.CenterInSlot(num, GlassworkSizes.HitHeight(ButtonSize.Regular));
			if (requestFocus)
			{
				ImGui.SetKeyboardFocusHere();
			}
			ImGui.SetNextItemWidth(MathF.Max(1f, width - num3));
			result = Gw.TextField(ref text, hint, default, maxLength, password: false, searchGlyph);
			focused = ImGui.IsItemActive();
			if (flag)
			{
				ImGui.SetCursorScreenPos(new Vector2(cursorScreenPos.X + width - num2, cursorScreenPos.Y));
				GlassworkSizes.CenterInSlot(num, GlassworkSizes.HitHeight(ButtonSize.Small));
				if (Gw.IconButton(clearGlyph, ButtonStyle.Plain, ButtonSize.Small, default, Styling.ToGlasswork(Styling.TextDim)))
				{
					text = string.Empty;
					result = true;
				}
			}
		}
		ImGui.PopID();
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(width, num));
		return result;
	}
}
