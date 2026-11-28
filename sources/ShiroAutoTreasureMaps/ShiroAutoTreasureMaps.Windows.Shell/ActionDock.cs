using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Sections;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Shell;

internal static class ActionDock
{
	private const float PadX = 18f;

	private const float ButtonGap = 8f;

	private const float DetailInset = 22f;

	private const float DetailGap = 16f;

	private const float MinimumDetailWidth = 40f;

	private const float DetailAlpha = 0.8f;

	private const float PauseShare = 0.26f;

	private const float InkFlipLuminance = 0.55f;

	private static readonly string startGlyph = FontAwesomeIcon.Play.ToIconString();

	private static readonly string stopGlyph = FontAwesomeIcon.Stop.ToIconString();

	private static readonly string pauseGlyph = FontAwesomeIcon.Pause.ToIconString();

	private static readonly string lockGlyph = FontAwesomeIcon.Lock.ToIconString();

	private static readonly string stopAfterMapGlyph = FontAwesomeIcon.FlagCheckered.ToIconString();

	private static readonly string workGlyph = FontAwesomeIcon.SackDollar.ToIconString();

	public static void Draw(Plugin plugin, Vector2 size, float windowRounding)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Dock.Background(ImGui.GetWindowDrawList(), cursorScreenPos, cursorScreenPos + size, windowRounding);
		float num = 18f * globalScale;
		float num2 = GlassworkSizes.HitHeight(ButtonSize.Large);
		float innerWidth = size.X - num * 2f;
		ImGui.SetCursorScreenPos(new Vector2(cursorScreenPos.X + num, cursorScreenPos.Y + (size.Y - num2) * 0.5f));
		if (plugin.Controller.Running)
		{
			DrawRunControls(plugin, innerWidth);
		}
		else
		{
			DrawStart(plugin, innerWidth);
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(size);
	}

	private static void DrawRunControls(Plugin plugin, float innerWidth)
	{
		TreasureController controller = plugin.Controller;
		float num = 8f * ImGuiHelpers.GlobalScale;
		bool canStopAfterMap = controller.CanStopAfterMap;
		float num2 = (canStopAfterMap ? ((innerWidth - num * 2f) * 0.26f) : ((innerWidth - num) * 0.5f));
		float width = (canStopAfterMap ? ((innerWidth - num * 2f - num2) * 0.5f) : num2);
		if (DrawPause(controller.PauseReason, num2))
		{
			controller.TogglePause();
		}
		ImGui.SameLine(0f, num);
		if (canStopAfterMap)
		{
			if (DrawStopAfterMap(controller.StopAfterMap, width))
			{
				controller.ToggleStopAfterMap();
			}
			ImGui.SameLine(0f, num);
		}
		TreasureSession sessionSnapshot = controller.SessionSnapshot;
		string text = (controller.Paused ? Loc.T(L.Treasure.StatePaused) : Loc.T(L.Treasure.StateRunning));
		string detail = ((sessionSnapshot == null) ? text : Loc.T(L.Treasure.StopSub, text, Formatting.Elapsed(sessionSnapshot.Elapsed)));
		if (DrawHero(Loc.T(L.Treasure.Stop), ButtonStyle.Destructive, null, stopGlyph, width, enabled: true, detail))
		{
			controller.Stop(travelBack: true);
		}
	}

	private static bool DrawPause(PauseReason reason, float width)
	{
		string label = Loc.T(L.Treasure.ResumeCaps);
		return reason switch
		{
			PauseReason.InContent => DrawHero(label, ButtonStyle.Prominent, Styling.ToGlasswork(Styling.AccentMint), lockGlyph, width, enabled: false, Loc.T(L.Treasure.InContent)), 
			PauseReason.Manual => DrawHero(label, ButtonStyle.Prominent, Styling.ToGlasswork(Styling.AccentMint), startGlyph, width, enabled: true, null), 
			_ => DrawHero(Loc.T(L.Treasure.PauseCaps), ButtonStyle.Prominent, Styling.ToGlasswork(Styling.AccentAmber), pauseGlyph, width, enabled: true, null), 
		};
	}

	private static bool DrawStopAfterMap(bool armed, float width)
	{
		return DrawHero(Loc.T(L.Treasure.StopAfterMap), ButtonStyle.Prominent, Styling.ToGlasswork(armed ? Styling.AccentMint : Styling.AccentBlue), stopAfterMapGlyph, width, enabled: true, Loc.T(armed ? L.Treasure.StopAfterMapArmedSub : L.Treasure.StopAfterMapSub));
	}

	private static void DrawStart(Plugin plugin, float innerWidth)
	{
		RunCheck check = ReadyState.Resolve(plugin.Controller).Check;
		bool canStart = check.CanStart;
		string detail = (canStart ? TreasureLauncher.Sublabel(in check) : TreasureLauncher.Reason(in check));
		float num = 8f * ImGuiHelpers.GlobalScale;
		float num2 = (innerWidth - num) * 0.5f;
		if (DrawHero(Loc.T(L.Work.StartTreasure), ButtonStyle.Prominent, null, canStart ? startGlyph : lockGlyph, num2, canStart, detail))
		{
			TreasureLauncher.Start();
		}
		ImGui.SameLine(0f, num);
		if (DrawHero(Loc.T(L.Work.StartWork), ButtonStyle.Prominent, Styling.ToGlasswork(Styling.AccentBlue), workGlyph, num2, canStart, Loc.T(L.Work.StartWorkHint)))
		{
			plugin.Controller.StartWork();
		}
	}

	private static bool DrawHero(string label, ButtonStyle style, Color? tint, string glyph, float width, bool enabled, string? detail)
	{
		ImGui.BeginDisabled(!enabled);
		bool flag = Gw.Button(label, style, ButtonSize.Large, glyph, width / ImGuiHelpers.GlobalScale, tint);
		ImGui.EndDisabled();
		if (string.IsNullOrEmpty(detail))
		{
			return flag & enabled;
		}
		Vector4 ink = Styling.WithAlpha(Ink(style, tint), 0.8f);
		if (DrawDetail(detail, ink, ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), ContentHalfWidth(label, glyph)))
		{
			Gw.Tooltip(detail);
		}
		return flag & enabled;
	}

	private static Vector4 Ink(ButtonStyle style, Color? tint)
	{
		Look look = Frame.Look;
		if (style == ButtonStyle.Destructive)
		{
			return InkOver(look.Destructive, look);
		}
		if (tint.HasValue)
		{
			Color valueOrDefault = tint.GetValueOrDefault();
			return InkOver(valueOrDefault, look);
		}
		return look.OnAccent.ToVector4();
	}

	private static Vector4 InkOver(Color fill, Look look)
	{
		return ((fill.Luminance > 0.55f) ? look.InkOverLight : look.InkOverDark).ToVector4();
	}

	private static float ContentHalfWidth(string label, string glyph)
	{
		Look look = Frame.Look;
		float scale = Frame.Scale;
		float x = TextPaint.Measure(label, TextRole.Headline, in look, scale).X;
		float x2 = TextPaint.Measure(glyph, TextRole.Icon, in look, scale).X;
		return (x + x2 + look.SpaceSmall * scale) * 0.5f;
	}

	private static bool DrawDetail(string detail, Vector4 ink, Vector2 min, Vector2 max, float contentHalfWidth)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = max.X - 22f * globalScale;
		float num2 = (min.X + max.X) * 0.5f + contentHalfWidth + 16f * globalScale;
		if (num - num2 < 40f * globalScale)
		{
			return true;
		}
		string text = TextDraw.Truncate(detail, num - num2);
		Vector2 vector = TextDraw.Measure(text);
		TextDraw.At(text, new Vector2(num - vector.X, (min.Y + max.Y - vector.Y) * 0.5f), ink);
		return (object)text != detail;
	}
}
