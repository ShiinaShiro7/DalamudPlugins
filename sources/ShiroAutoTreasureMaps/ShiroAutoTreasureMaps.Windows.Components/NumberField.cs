using System;
using System.Globalization;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class NumberField
{
	public sealed class Buffer
	{
		public long Observed = -1L;

		public string Text = string.Empty;

		public string? FormatSource;

		public string Prefix = string.Empty;

		public string Suffix = string.Empty;
	}

	public const int Digits = 9;

	private const float Width = 130f;

	private const string FieldId = "##atm_number_field";

	private const string NumberToken = "%d";

	private const string ZeroHint = "0";

	public static bool Draw(Buffer buffer, int current, int maximum, string unitFormat, string? zeroWord, out int value, string? tooltip = null)
	{
		value = current;
		if (buffer.Observed != current)
		{
			buffer.Observed = current;
			buffer.Text = Format(current);
		}
		SplitUnit(buffer, unitFormat);
		bool flag = current != 0 || zeroWord == null;
		float slot = GlassworkSizes.HitHeight(ButtonSize.Regular);
		if (flag)
		{
			Unit(buffer.Prefix, slot);
		}
		ImGui.SetNextItemWidth(130f * ImGuiHelpers.GlobalScale);
		ImGui.PushID("##atm_number_field");
		bool flag2 = Gw.TextField(ref buffer.Text, zeroWord ?? "0", default, 9, password: false, default, ImGuiInputTextFlags.CharsDecimal);
		ImGui.PopID();
		if (tooltip != null)
		{
			Gw.TooltipFor(ImGui.IsItemHovered() && !ImGui.IsItemActive(), tooltip);
		}
		if (flag && buffer.Suffix.Length > 0)
		{
			ImGui.SameLine();
			Unit(buffer.Suffix, slot);
		}
		if (!flag2)
		{
			return false;
		}
		long result = 0L;
		if (buffer.Text.Length > 0 && (!long.TryParse(buffer.Text, NumberStyles.None, CultureInfo.InvariantCulture, out result) || result > maximum))
		{
			buffer.Text = Format(current);
			return false;
		}
		if (result == current)
		{
			return false;
		}
		value = (int)result;
		return true;
	}

	private static void Unit(string text, float slot)
	{
		if (text.Length != 0)
		{
			float cursorPosY = ImGui.GetCursorPosY();
			ImGui.SetCursorPosY(cursorPosY + (slot - TextPaint.LineHeight(TextRole.Body, Frame.Look, Frame.Scale)) * 0.5f);
			Gw.Text(text, TextRole.Body, Frame.Look.SecondaryLabel);
			ImGui.SameLine();
			ImGui.SetCursorPosY(cursorPosY);
		}
	}

	private static void SplitUnit(Buffer buffer, string unitFormat)
	{
		if ((object)buffer.FormatSource != unitFormat)
		{
			buffer.FormatSource = unitFormat;
			int num = unitFormat.IndexOf("%d", StringComparison.Ordinal);
			if (num < 0)
			{
				buffer.Prefix = string.Empty;
				buffer.Suffix = string.Empty;
			}
			else
			{
				buffer.Prefix = unitFormat.Substring(0, num).Trim();
				int num2 = num + "%d".Length;
				buffer.Suffix = unitFormat.Substring(num2, unitFormat.Length - num2).Trim();
			}
		}
	}

	private static string Format(long value)
	{
		if (value != 0L)
		{
			return value.ToString(CultureInfo.InvariantCulture);
		}
		return string.Empty;
	}
}
