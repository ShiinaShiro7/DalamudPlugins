using System;
using System.Text;
using Dalamud.Bindings.ImGui;

namespace ShiroAutoTreasureMaps.Windows;

internal static class TextWrap
{
	public static string Hard(string text, float width)
	{
		if (width <= 0f || (ImGui.CalcTextSize(text).X <= width && text.IndexOf('\n') < 0))
		{
			return text;
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length + text.Length / 32);
		int num = 0;
		while (num <= text.Length)
		{
			int num2 = text.IndexOf('\n', num);
			if (num2 < 0)
			{
				num2 = text.Length;
			}
			ReadOnlySpan<char> line = text.AsSpan(num, num2 - num).TrimEnd('\r');
			AppendWrapped(stringBuilder, line, width);
			if (num2 >= text.Length)
			{
				break;
			}
			stringBuilder.Append('\n');
			num = num2 + 1;
		}
		return stringBuilder.ToString();
	}

	private static void AppendWrapped(StringBuilder builder, ReadOnlySpan<char> line, float width)
	{
		while (ImGui.CalcTextSize(line).X > width)
		{
			int num = FitLength(line, width);
			int num2 = line.Slice(0, num).LastIndexOf(' ');
			if (num2 > 0 && num < line.Length)
			{
				num = num2;
			}
			builder.Append(line.Slice(0, num)).Append('\n');
			int num3 = num;
			line = line.Slice(num3, line.Length - num3).TrimStart(' ');
		}
		builder.Append(line);
	}

	private static int FitLength(ReadOnlySpan<char> line, float width)
	{
		int num = 1;
		int num2 = line.Length;
		while (num < num2)
		{
			int num3 = (num + num2 + 1) / 2;
			if (ImGui.CalcTextSize(line.Slice(0, num3)).X <= width)
			{
				num = num3;
			}
			else
			{
				num2 = num3 - 1;
			}
		}
		return num;
	}
}
