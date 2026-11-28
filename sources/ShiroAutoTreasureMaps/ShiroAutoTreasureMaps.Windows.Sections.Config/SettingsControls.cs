using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class SettingsControls
{
	public const float ComboWidth = 200f;

	public const float SliderWidth = 180f;

	public const float FieldWidth = 360f;

	public const float FullWidth = -float.Epsilon;

	private const float RangeSliderWidth = 130f;

	private const string ValueId = "##value";

	private const string RangeMinimumId = "##minimum";

	private const string RangeMaximumId = "##maximum";

	private const string RangeDash = "-";

	private static readonly string[] languageLabels = BuildLanguageLabels();

	public static bool ToggleRow(string title, string help, string id, ref bool value)
	{
		Gw.BeginRow(title, default, id);
		bool result = Gw.Toggle(ref value, id);
		Gw.Tooltip(help);
		Gw.EndRow();
		return result;
	}

	public static bool SliderRow(string title, string help, string id, ref int value, int minimum, int maximum, string format)
	{
		Gw.BeginRow(title, default, id);
		ImGui.SetNextItemWidth(180f * ImGuiHelpers.GlobalScale);
		bool result = Gw.Slider(ref value, minimum, maximum, "##value", 1, format);
		Gw.Tooltip(help);
		Gw.EndRow();
		return result;
	}

	public static bool RangeRow(string title, string help, string id, ref int shortest, ref int longest, int minimum, int maximum, string format)
	{
		float shortest2 = shortest;
		float longest2 = longest;
		bool result = RangeRow(title, help, id, ref shortest2, ref longest2, minimum, maximum, 1f, format);
		shortest = (int)MathF.Round(shortest2);
		longest = (int)MathF.Round(longest2);
		return result;
	}

	public static bool RangeRow(string title, string help, string id, ref float shortest, ref float longest, float minimum, float maximum, float step, string format)
	{
		float nextItemWidth = 130f * ImGuiHelpers.GlobalScale;
		Gw.BeginRow(title, default, id);
		float cursorPosY = ImGui.GetCursorPosY();
		ImGui.SetNextItemWidth(nextItemWidth);
		bool flag = Gw.Slider(ref shortest, minimum, maximum, "##minimum", step, format);
		Gw.Tooltip(help);
		float y = ImGui.GetItemRectSize().Y;
		ImGui.SameLine();
		ImGui.SetCursorPosY(cursorPosY + (y - TextPaint.LineHeight(TextRole.Body, Frame.Look, Frame.Scale)) * 0.5f);
		Gw.Text("-", TextRole.Body, Frame.Look.SecondaryLabel);
		ImGui.SameLine();
		ImGui.SetCursorPosY(cursorPosY);
		ImGui.SetNextItemWidth(nextItemWidth);
		bool flag2 = Gw.Slider(ref longest, minimum, maximum, "##maximum", step, format);
		Gw.Tooltip(help);
		Gw.EndRow();
		if (flag && shortest > longest)
		{
			longest = shortest;
		}
		if (flag2 && longest < shortest)
		{
			shortest = longest;
		}
		return flag | flag2;
	}

	public static bool ComboRow(string title, string subtitle, string help, string id, ref int selected, ReadOnlySpan<string> labels)
	{
		Gw.BeginRow(title, subtitle, id);
		ImGui.SetNextItemWidth(200f * ImGuiHelpers.GlobalScale);
		ImGui.PushID(id);
		bool result = Gw.ComboBox(ref selected, labels);
		ImGui.PopID();
		Gw.Tooltip(help);
		Gw.EndRow();
		return result;
	}

	public static bool NumberRow(string title, string help, string id, NumberField.Buffer buffer, ref int value, int maximum, string unitFormat, string? zeroWord = null)
	{
		Gw.BeginRow(title, default, id);
		bool flag = NumberField.Draw(buffer, value, maximum, unitFormat, zeroWord, out var value2, help);
		Gw.EndRow();
		if (flag)
		{
			value = value2;
		}
		return flag;
	}

	public static void HeaderRow(string title, string id)
	{
		Gw.BeginRow(title, default, id);
		Gw.EndRow();
	}

	public static void HeaderRow(string title, string id, string help)
	{
		Gw.BeginRow(title, default, id);
		Gw.TooltipFor(ImGui.IsItemHovered(), help);
		Gw.EndRow();
	}

	public static void Note(string text)
	{
		Gw.TextWrapped(text, TextRole.Body, Styling.ToGlasswork(Styling.TextMuted));
	}

	public static void Note(string text, Vector4 color)
	{
		Gw.TextWrapped(text, TextRole.Body, Styling.ToGlasswork(color));
	}

	public static void Translate(LocString[] names, string[] labels)
	{
		for (int i = 0; i < names.Length; i++)
		{
			labels[i] = Loc.T(names[i]);
		}
	}

	public static void DrawLanguageCombo(Configuration configuration)
	{
		LanguageInfo[] all = Languages.All;
		int selected = 0;
		for (int i = 0; i < all.Length; i++)
		{
			if (all[i] == Loc.Current)
			{
				selected = i;
			}
		}
		ImGui.SetNextItemWidth(200f * ImGuiHelpers.GlobalScale);
		ImGui.PushID("atm_language");
		bool flag = Gw.ComboBox(ref selected, languageLabels);
		ImGui.PopID();
		if (flag)
		{
			configuration.Language = all[selected].Code;
			configuration.Save();
			Loc.SetLanguage(configuration.Language);
			Fonts.OnLanguageChanged();
			Plugin.Instance.OnLanguageChanged();
		}
	}

	private static string[] BuildLanguageLabels()
	{
		LanguageInfo[] all = Languages.All;
		string[] array = new string[all.Length];
		for (int i = 0; i < all.Length; i++)
		{
			array[i] = all[i].NativeName;
		}
		return array;
	}
}
