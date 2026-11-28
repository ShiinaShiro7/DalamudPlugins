using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using ShiroAutoTreasureMaps.Windows.Sections;
using ShiroAutoTreasureMaps.Windows.Shell;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Pages;

internal sealed class TreasurePage
{
	private const float SwitchRevealMs = 320f;

	private const float EmptyCardHeight = 118f;

	private const float EmptyCardPadX = 24f;

	private const float LastMapGap = 10f;

	private const float LastMapIconGap = 8f;

	private const float LastMapLabelGap = 12f;

	public void Draw(Plugin plugin, AppWindow window)
	{
		TreasureController controller = plugin.Controller;
		bool running = controller.Running;
		using (Motion.PushSwitch("##atm_treasure_state", running, 320f))
		{
			if (running)
			{
				RunningPanel.Draw(controller);
				DrawLiveMap(controller.Progress);
				DrawLastMap(controller.Progress);
				LootCleanupCard.Draw(controller);
				RunningPanel.DrawTallies(controller);
			}
			else
			{
				DrawIdle(plugin, window);
			}
		}
	}

	private static void DrawIdle(Plugin plugin, AppWindow window)
	{
		if (Headline.Draw(plugin.Controller, plugin.History))
		{
			window.Show(AppWindow.Page.Plugins);
		}
		Styling.VSpace(20f);
		SectionTitle(Loc.T(L.Treasure.CurrentMap));
		DrawCurrentMap(plugin);
		DrawLastMap(plugin.Controller.Progress);
		LootCleanupCard.Draw(plugin.Controller);
		Styling.VSpace(20f);
		SectionTitle(Loc.T(L.Maps.BagTitle));
		MapBagCard.Draw(plugin);
		Styling.VSpace(12f);
	}

	private static void DrawCurrentMap(Plugin plugin)
	{
		HeldSpotState heldSpotState = HeldSpot.Read(plugin.Catalog, out var _, out var tier, out var spot);
		using (Motion.PushSwitch("##atm_current_map", (int)heldSpotState, 320f))
		{
			switch (heldSpotState)
			{
			case HeldSpotState.Resolved:
			{
				bool setupNeeded = ReadyState.Resolve(plugin.Controller).Kind == ReadyState.Kind.SetupNeeded;
				CurrentMapCard.Draw(in tier, in spot, MapRunReadiness.Blocker(plugin), setupNeeded, plugin.Controller.Running);
				break;
			}
			case HeldSpotState.Unresolved:
				EmptyCard(FontAwesomeIcon.QuestionCircle, Loc.T(L.Spot.Unresolved));
				break;
			default:
				EmptyCard(FontAwesomeIcon.Map, Loc.T(L.Treasure.CurrentMapEmpty));
				break;
			}
		}
	}

	private static void DrawLiveMap(TreasureProgress progress)
	{
		if (progress.HasMap)
		{
			Styling.VSpace(20f);
			SectionTitle(Loc.T(L.Treasure.CurrentMap));
			CurrentMapCard.DrawLive(progress);
		}
	}

	private static void DrawLastMap(TreasureProgress progress)
	{
		MapResult? lastMap = progress.LastMap;
		if (lastMap.HasValue)
		{
			MapResult result = lastMap.GetValueOrDefault();
			float globalScale = ImGuiHelpers.GlobalScale;
			Styling.VSpace(10f);
			Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
			float x = ImGui.GetContentRegionAvail().X;
			float textLineHeight = ImGui.GetTextLineHeight();
			Vector4 color = ((result.Outcome == MapOutcome.Looted) ? Styling.AccentMintSoft : Styling.AccentAmberSoft);
			Vector2 vector = TextDraw.IconSize(FontAwesomeIcon.History);
			TextDraw.Icon(FontAwesomeIcon.History, new Vector2(cursorScreenPos.X, cursorScreenPos.Y + (textLineHeight - vector.Y) * 0.5f), Styling.TextDim);
			string label = Loc.T(L.MapRun.LastMap);
			float num = cursorScreenPos.X + vector.X + 8f * globalScale;
			Vector2 vector2 = TextDraw.SmallCapsSize(label);
			TextDraw.SmallCaps(label, new Vector2(num, cursorScreenPos.Y + (textLineHeight - vector2.Y) * 0.5f), Styling.TextMuted);
			float num2 = num + vector2.X + 12f * globalScale;
			TextDraw.At(TextDraw.Truncate(MapRunText.LastMap(in result), cursorScreenPos.X + x - num2), new Vector2(num2, cursorScreenPos.Y), color);
			ImGui.Dummy(new Vector2(x, textLineHeight));
		}
	}

	private static void SectionTitle(string text)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 vector = TextDraw.SectionTitleSize(text);
		TextDraw.SectionTitle(text, cursorScreenPos, Styling.TextStrong);
		ImGui.Dummy(new Vector2(ImGui.GetContentRegionAvail().X, vector.Y + 8f * globalScale));
	}

	private static void EmptyCard(FontAwesomeIcon icon, string text)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 vector = new Vector2(ImGui.GetContentRegionAvail().X, 118f * globalScale);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 max = cursorScreenPos + vector;
		Paint.Surface(ImGui.GetWindowDrawList(), cursorScreenPos, max, 10f * globalScale, Vector4.Zero, Styling.WithAlpha(Styling.BorderDim, 0.5f), topLight: false);
		float num = 24f * globalScale;
		float wrapWidth = vector.X - num * 2f;
		Vector2 vector2 = TextDraw.MeasureWrapped(text, wrapWidth);
		float num2 = 26f * globalScale;
		float num3 = 12f * globalScale;
		float num4 = cursorScreenPos.Y + (vector.Y - num2 - num3 - vector2.Y) * 0.5f;
		Vector2 center = new Vector2((cursorScreenPos.X + max.X) * 0.5f, num4 + num2 * 0.5f);
		ProgressRing.CenterIcon(center, icon, Styling.TextMuted, num2);
		TextDraw.Wrapped(text, new Vector2(center.X - vector2.X * 0.5f, num4 + num2 + num3), wrapWidth, Styling.TextMuted);
		ImGui.Dummy(vector);
	}
}
