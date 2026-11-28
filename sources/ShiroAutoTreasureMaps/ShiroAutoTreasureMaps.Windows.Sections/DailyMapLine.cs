using System.Numerics;
using ShiroAutoTreasureMaps.Core.Gather;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Sections;

internal static class DailyMapLine
{
	private const float TopGap = 10f;

	private const float IconGap = 8f;

	private static CachedText waiting;

	public static float Height()
	{
		return 10f * ImGuiHelpers.GlobalScale + ImGui.GetTextLineHeight();
	}

	public static void Draw(Plugin plugin, float left, float right, float top)
	{
		MapAllowance.NoteViewed();
		(string Text, Vector4 Color) tuple = Describe(plugin.Configuration);
		string item = tuple.Text;
		Vector4 item2 = tuple.Color;
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = top + 10f * globalScale;
		float textLineHeight = ImGui.GetTextLineHeight();
		Vector2 vector = TextDraw.IconSize(FontAwesomeIcon.Leaf);
		TextDraw.Icon(FontAwesomeIcon.Leaf, new Vector2(left, num + (textLineHeight - vector.Y) * 0.5f), item2);
		float num2 = left + vector.X + 8f * globalScale;
		TextDraw.At(TextDraw.Truncate(item, right - num2), new Vector2(num2, num), item2);
	}

	private static (string Text, Vector4 Color) Describe(Configuration configuration)
	{
		if (!configuration.GatherDailyMap)
		{
			return (Text: Loc.T(L.Gather.LineOff), Color: Styling.TextMuted);
		}
		AllowanceReading allowanceReading = MapAllowance.Read();
		return allowanceReading.State switch
		{
			AllowanceState.Available => (Text: Loc.T(L.Gather.LineAvailable), Color: Styling.AccentMintSoft), 
			AllowanceState.Waiting => (Text: WaitingText(allowanceReading.SecondsLeft), Color: Styling.TextSecondary), 
			_ => (Text: Loc.T(L.Gather.LineChecking), Color: Styling.TextMuted), 
		};
	}

	private static string WaitingText(long secondsLeft)
	{
		long key = (secondsLeft + 60 - 1) / 60;
		return waiting.Get(key, (long num) => Loc.T(L.Gather.LineWaiting, DailyMapPlanner.Duration(num * 60)));
	}
}
