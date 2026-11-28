using System;
using System.Globalization;

namespace ShiroAutoTreasureMaps.Windows;

internal static class NumberText
{
	private static string[] numbers = Array.Empty<string>();

	public static string Of(int value)
	{
		if (value >= numbers.Length)
		{
			Grow(value + 1);
		}
		return numbers[value];
	}

	private static void Grow(int count)
	{
		string[] array = new string[Math.Max(count, numbers.Length * 2)];
		Array.Copy(numbers, array, numbers.Length);
		for (int i = numbers.Length; i < array.Length; i++)
		{
			array[i] = i.ToString(CultureInfo.InvariantCulture);
		}
		numbers = array;
	}
}
