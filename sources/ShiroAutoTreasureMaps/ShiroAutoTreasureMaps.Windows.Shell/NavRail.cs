using System.Numerics;
using ShiroAutoTreasureMaps.Core;
using ShiroAutoTreasureMaps.Core.External;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Shell;

internal static class NavRail
{
	private readonly record struct Entry(AppWindow.Page Page, string Glyph, LocString Label);

	private const float TopPad = 12f;

	private const float Gap = 8f;

	private const float BadgeOffset = 0.3f;

	private const float BadgeRadius = 3.5f;

	private const float BadgeRing = 1.5f;

	private static readonly Entry[] entries = new Entry[7]
	{
		new Entry(AppWindow.Page.Treasure, FontAwesomeIcon.Map.ToIconString(), L.Shell.NavTreasure),
		new Entry(AppWindow.Page.Settings, FontAwesomeIcon.SlidersH.ToIconString(), L.Shell.NavSettings),
		new Entry(AppWindow.Page.History, FontAwesomeIcon.ChartLine.ToIconString(), L.Shell.NavHistory),
		new Entry(AppWindow.Page.Plugins, FontAwesomeIcon.Plug.ToIconString(), L.Shell.NavPlugins),
		new Entry(AppWindow.Page.Log, FontAwesomeIcon.Terminal.ToIconString(), L.Shell.NavLog),
		new Entry(AppWindow.Page.Changelog, FontAwesomeIcon.Newspaper.ToIconString(), L.Shell.NavChangelog),
		new Entry(AppWindow.Page.About, FontAwesomeIcon.InfoCircle.ToIconString(), L.Shell.NavAbout)
	};

	public static AppWindow.Page? Draw(AppWindow.Page current, Plugin plugin)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = GlassworkSizes.Height(ButtonSize.Large);
		float num2 = GlassworkSizes.HitHeight(ButtonSize.Large);
		float num3 = 8f * globalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float num4 = cursorScreenPos.X + (x - num) * 0.5f;
		float num5 = cursorScreenPos.Y + 12f * globalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		bool missingPlugins = !ExternalPlugins.AllRequiredInstalled();
		bool running = plugin.Controller.Running;
		bool hasUnseenChangelog = plugin.Configuration.HasUnseenChangelog;
		AppWindow.Page? result = null;
		for (int i = 0; i < entries.Length; i++)
		{
			Entry entry = entries[i];
			float num6 = num5 + (num2 + num3) * (float)i;
			ImGui.SetCursorScreenPos(new Vector2(num4, num6));
			ButtonStyle style = ((entry.Page == current) ? ButtonStyle.Tinted : ButtonStyle.Plain);
			if (Gw.IconButton(entry.Glyph, style, ButtonSize.Large, Loc.T(entry.Label)))
			{
				result = entry.Page;
			}
			DrawBadge(windowDrawList, entry.Page, current, new Vector2(num4 + num * 0.5f, num6 + num2 * 0.5f), num, missingPlugins, running, hasUnseenChangelog);
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, 12f * globalScale + (num2 + num3) * (float)entries.Length));
		return result;
	}

	private static void DrawBadge(ImDrawListPtr dl, AppWindow.Page page, AppWindow.Page current, Vector2 center, float button, bool missingPlugins, bool running, bool unseenChangelog)
	{
		Vector4 color;
		if ((page == AppWindow.Page.Plugins) & missingPlugins)
		{
			color = Styling.AccentRose;
		}
		else if ((page == AppWindow.Page.Treasure) & running)
		{
			color = Styling.PulseColor(Styling.AccentBlue, Styling.AccentBlueSoft);
		}
		else if ((page == AppWindow.Page.Changelog && current != AppWindow.Page.Changelog) & unseenChangelog)
		{
			color = Styling.PulseColor(Styling.AccentGlow, Styling.AccentGlowSoft);
		}
		else
		{
			if (page != AppWindow.Page.Log || current == AppWindow.Page.Log)
			{
				return;
			}
			RunLogLevel? unseen = RunLog.Unseen;
			if (!unseen.HasValue)
			{
				return;
			}
			RunLogLevel valueOrDefault = unseen.GetValueOrDefault();
			color = ((valueOrDefault == RunLogLevel.Error) ? Styling.AccentRose : Styling.AccentAmber);
		}
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 center2 = center + new Vector2(button * 0.3f, (0f - button) * 0.3f);
		float num = 3.5f * globalScale;
		float radius = num + 1.5f * globalScale;
		Vector4 windowBg = Styling.WindowBg;
		windowBg.W = 1f;
		dl.AddCircleFilled(center2, radius, Paint.Col(windowBg));
		dl.AddCircleFilled(center2, num, Paint.Col(color));
	}
}
