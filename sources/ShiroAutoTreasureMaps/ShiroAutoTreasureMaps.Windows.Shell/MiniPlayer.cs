using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Windows.Components;
using ShiroAutoTreasureMaps.Windows.Sections;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Shell;

internal static class MiniPlayer
{
	private const float PadX = 18f;

	private const float ButtonGap = 8f;

	private const float BarWidth = 160f;

	private const float BarHeight = 8f;

	private static readonly string playGlyph = FontAwesomeIcon.Play.ToIconString();

	private static readonly string pauseGlyph = FontAwesomeIcon.Pause.ToIconString();

	private static readonly string stopGlyph = FontAwesomeIcon.Stop.ToIconString();

	private static readonly string stopAfterMapGlyph = FontAwesomeIcon.FlagCheckered.ToIconString();

	public static bool Draw(Plugin plugin, Vector2 size, float windowRounding)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 vector = cursorScreenPos + size;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		TreasureController controller = plugin.Controller;
		ReadyState.Info info = ReadyState.Resolve(controller);
		Dock.Background(windowDrawList, cursorScreenPos, vector, windowRounding);
		float num = 18f * globalScale;
		float num2 = GlassworkSizes.Height(ButtonSize.Regular);
		int num3 = (controller.CanStopAfterMap ? 3 : 2);
		float num4 = num2 * (float)num3 + 8f * globalScale * (float)(num3 - 1);
		ImGui.SetCursorScreenPos(cursorScreenPos);
		Hit.Result result = Hit.Area("##atm_mini_open", new Vector2(size.X - num - num4 - 8f * globalScale, size.Y));
		float num5 = Motion.Hover(Motion.Key("##atm_mini_open"), result.Hovered);
		if (num5 > 0.01f)
		{
			Paint.Fill(windowDrawList, cursorScreenPos, vector, Styling.WithAlpha(Styling.Surface2, 0.35f * num5), windowRounding, ImDrawFlags.RoundCornersBottom);
		}
		float num6 = cursorScreenPos.Y + size.Y * 0.5f;
		Vector4 color = (controller.Paused ? info.Accent : Styling.PulseColor(info.Accent, info.AccentSoft));
		Paint.Dot(windowDrawList, new Vector2(cursorScreenPos.X + num + 4f * globalScale, num6), 4f * globalScale, color);
		float num7 = 160f * globalScale;
		float num8 = vector.X - num - num4 - 16f * globalScale - num7;
		Vector2 origin = new Vector2(num8, num6 - 8f * globalScale * 0.5f);
		if (controller.Paused)
		{
			Paint.Bar(windowDrawList, origin, num7, 8f * globalScale, 0f, info.Accent);
		}
		else
		{
			Paint.IndeterminateBar(windowDrawList, origin, num7, 8f * globalScale, info.Accent);
		}
		float num9 = cursorScreenPos.X + num + 22f * globalScale;
		string label = (controller.Paused ? Loc.T(L.Run.PhasePaused) : ReadyState.PhaseLabel(controller.Phase));
		Vector2 vector2 = TextDraw.SmallCapsSize(label);
		float textLineHeight = ImGui.GetTextLineHeight();
		float num10 = 2f * globalScale;
		float num11 = num6 - (vector2.Y + num10 + textLineHeight) * 0.5f;
		TextDraw.SmallCaps(label, new Vector2(num9, num11), info.AccentSoft);
		TextDraw.At(TextDraw.Truncate(controller.Status, num8 - 16f * globalScale - num9), new Vector2(num9, num11 + vector2.Y + num10), Styling.TextStrong);
		bool flag = controller.Paused && controller.PauseReason == PauseReason.InContent;
		float y = num6 - GlassworkSizes.HitHeight(ButtonSize.Regular) * 0.5f;
		ImGui.SetCursorScreenPos(new Vector2(vector.X - num - num4, y));
		ImGui.BeginDisabled(flag);
		ReadOnlySpan<char> glyph = (controller.Paused ? playGlyph : pauseGlyph);
		string text;
		if (flag)
		{
			text = Loc.T(L.Shell.ResumeBlocked);
		}
		else
		{
			text = (controller.Paused ? Loc.T(L.Common.Resume) : Loc.T(L.Common.Pause));
		}
		bool flag2 = Gw.IconButton(glyph, ButtonStyle.Plain, ButtonSize.Regular, text, Styling.ToGlasswork(controller.Paused ? Styling.AccentMintSoft : Styling.AccentAmberSoft));
		ImGui.EndDisabled();
		if (flag2 && !flag)
		{
			controller.TogglePause();
		}
		if (num3 == 3)
		{
			bool stopAfterMap = controller.StopAfterMap;
			ImGui.SetCursorScreenPos(new Vector2(vector.X - num - num2 * 2f - 8f * globalScale, y));
			if (Gw.IconButton(stopAfterMapGlyph, ButtonStyle.Plain, ButtonSize.Regular, Loc.T(stopAfterMap ? L.Treasure.StopAfterMapArmedTooltip : L.Treasure.StopAfterMapTooltip), Styling.ToGlasswork(stopAfterMap ? Styling.AccentMint : Styling.AccentBlueSoft)))
			{
				controller.ToggleStopAfterMap();
			}
		}
		ImGui.SetCursorScreenPos(new Vector2(vector.X - num - num2, y));
		if (Gw.IconButton(stopGlyph, ButtonStyle.Destructive, ButtonSize.Regular, Loc.T(L.Common.StopRun)))
		{
			controller.Stop(travelBack: true);
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(size);
		return result.Clicked;
	}
}
