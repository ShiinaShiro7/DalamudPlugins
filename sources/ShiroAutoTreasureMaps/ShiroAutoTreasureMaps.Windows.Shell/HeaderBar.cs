using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Windows.Sections;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Shell;

internal static class HeaderBar
{
	private const string Title = "SATM";

	private const float PadX = 16f;

	private const float IconBox = 26f;

	private const float ButtonGap = 6f;

	private const int ButtonCount = 2;

	private const float CompactBarWidth = 90f;

	private const float MinimumPillRoom = 80f;

	private const float ButtonAllowance = 30f;

	public const float MinimumWidth = 136f;

	private static readonly string closeGlyph = FontAwesomeIcon.Times.ToIconString();

	private static readonly string minimizeGlyph = FontAwesomeIcon.ChevronDown.ToIconString();

	private static readonly string minimizeChipGlyph = FontAwesomeIcon.Minus.ToIconString();

	private static readonly string restoreGlyph = FontAwesomeIcon.ChevronUp.ToIconString();

	private static float pillHeight = 24f;

	public static float ButtonsWidth()
	{
		return GlassworkSizes.Height(ButtonSize.Regular) * 2f + 6f * ImGuiHelpers.GlobalScale;
	}

	public static bool HandleDrag(Vector2 windowPos, float width, float height)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float y = width - 16f * globalScale - ButtonsWidth() - 8f * globalScale;
		ImGui.SetCursorScreenPos(windowPos);
		ImGui.InvisibleButton("##atm_drag", new Vector2(MathF.Max(1f, y), height));
		bool result = ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
		if (!ImGui.IsItemActive())
		{
			return result;
		}
		Vector2 mouseDelta = ImGui.GetIO().MouseDelta;
		if (mouseDelta != Vector2.Zero)
		{
			ImGui.SetWindowPos(ImGui.GetWindowPos() + mouseDelta, ImGuiCond.Always);
		}
		return result;
	}

	public static void Draw(AppWindow window, Plugin plugin, Vector2 origin, float width, float height, float windowRounding, bool compact)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Vector2 vector = origin + new Vector2(width, height);
		float num = 16f * globalScale;
		float num2 = origin.Y + height * 0.5f;
		Dock.Bar(windowDrawList, origin, vector, new Corners(windowRounding, windowRounding, compact ? windowRounding : 0f, compact ? windowRounding : 0f));
		if (!compact)
		{
			Paint.Hairline(windowDrawList, new Vector2(origin.X, vector.Y - 0.5f), new Vector2(vector.X, vector.Y - 0.5f));
		}
		float num3 = 26f * globalScale;
		Vector2 vector2 = new Vector2(origin.X + num, num2 - num3 * 0.5f);
		AppIcon.Draw(windowDrawList, vector2, vector2 + new Vector2(num3, num3), 7f * globalScale);
		float num4 = vector.X - num - ButtonsWidth();
		float num5 = vector2.X + num3 + 12f * globalScale;
		using (Fonts.PushHeadline())
		{
			Vector2 vector3 = TextDraw.Measure(Title);
			if (num5 + vector3.X <= num4)
			{
				TextDraw.At(Title, new Vector2(num5, num2 - vector3.Y * 0.5f), Styling.TextStrong);
				num5 += vector3.X + 14f * globalScale;
			}
		}
		ReadyState.Info info = ReadyState.Resolve(plugin.Controller);
		float num6 = DrawStatusPill(info, num5, num4, num2);
		if (num6 > num5)
		{
			num5 = num6 + 14f * globalScale;
		}
		if (compact)
		{
			DrawCompactInfo(plugin, info, num5, num4 - 14f * globalScale, num2);
		}
		DrawButtons(window, vector, num2, compact, plugin.Configuration.MinimizeInsteadOfCollapse);
	}

	private static void DrawButtons(AppWindow window, Vector2 end, float midY, bool compact, bool minimizeMode)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 16f * globalScale;
		float num2 = GlassworkSizes.Height(ButtonSize.Regular);
		float num3 = num2 + 6f * globalScale;
		float y = midY - GlassworkSizes.HitHeight(ButtonSize.Regular) * 0.5f;
		ImGui.SetCursorScreenPos(new Vector2(end.X - num - num2, y));
		if (Gw.IconButton(closeGlyph, ButtonStyle.Plain, ButtonSize.Regular, Loc.T(L.Common.Close)))
		{
			window.IsOpen = false;
		}
		ImGui.SetCursorScreenPos(new Vector2(end.X - num - num2 - num3, y));
		string glyph = (compact ? restoreGlyph : (minimizeMode ? minimizeChipGlyph : minimizeGlyph));
		string tooltip = (compact ? Loc.T(L.Shell.Restore) : (minimizeMode ? Loc.T(L.Shell.Minimize) : Loc.T(L.Shell.Collapse)));
		if (Gw.IconButton(glyph, ButtonStyle.Plain, ButtonSize.Regular, tooltip))
		{
			window.ToggleCompact();
		}
	}

	private static float DrawStatusPill(ReadyState.Info info, float x, float rightLimit, float midY)
	{
		if (rightLimit - x < 80f * ImGuiHelpers.GlobalScale)
		{
			return x;
		}
		ImGui.SetCursorScreenPos(new Vector2(x, midY - pillHeight * 0.5f));
		Gw.Badge(ReadyState.ShortLabel(info.Kind), Styling.ToGlasswork(info.Accent));
		pillHeight = ImGui.GetItemRectSize().Y;
		return ImGui.GetItemRectMax().X;
	}

	private static void DrawCompactInfo(Plugin plugin, ReadyState.Info info, float x, float rightX, float midY)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		TreasureController controller = plugin.Controller;
		if (rightX - x < 90f * globalScale || !controller.Running)
		{
			return;
		}
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		float num = 90f * globalScale;
		float num2 = rightX - num;
		float num3 = 6f * globalScale;
		Vector2 origin = new Vector2(num2, midY - num3 * 0.5f);
		if (controller.Paused)
		{
			Paint.Bar(windowDrawList, origin, num, num3, 0f, info.Accent);
		}
		else
		{
			Paint.IndeterminateBar(windowDrawList, origin, num, num3, info.Accent);
		}
		float num4 = num2 - 12f * globalScale - x;
		if (num4 <= 0f)
		{
			return;
		}
		string text = (controller.Paused ? Loc.T(L.Run.PhasePaused) : ReadyState.PhaseLabel(controller.Phase));
		string status = controller.Status;
		using (Fonts.PushCaption())
		{
			string text2 = TextDraw.Truncate(text, num4);
			Vector2 vector = TextDraw.Measure(text2);
			float y = midY - vector.Y * 0.5f;
			TextDraw.At(text2, new Vector2(x, y), Styling.TextSecondary);
			TextDraw.Trailing(status, x + vector.X, x + num4, y, Styling.TextSecondary);
		}
	}
}
