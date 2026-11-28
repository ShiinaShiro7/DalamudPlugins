using System.Text;

namespace ShiroAutoTreasureMaps.Windows;

internal struct SliderFormat
{
	private const string PrintfInteger = "%d";

	private const string PrintfPercent = "%%";

	private const string PrintfFractionStart = "%.";

	private const char PrintfFractionEnd = 'f';

	private const char DecimalPoint = '.';

	private const char NumberPlaceholder = '0';

	private const char Escape = '\\';

	private const string ZeroSection = ";;";

	private string? source;

	private string? zeroSource;

	private string? format;

	public string For(string printf, string? zero = null)
	{
		if (format != null && (object)printf == source && (object)zero == zeroSource)
		{
			return format;
		}
		source = printf;
		zeroSource = zero;
		format = Convert(printf, zero);
		return format;
	}

	private static string Convert(string printf, string? zero)
	{
		StringBuilder stringBuilder = new StringBuilder(printf.Length * 2);
		for (int i = 0; i < printf.Length; i++)
		{
			int decimals;
			int length;
			if (string.CompareOrdinal(printf, i, "%d", 0, "%d".Length) == 0)
			{
				stringBuilder.Append('0');
				i += "%d".Length - 1;
			}
			else if (TryFraction(printf, i, out decimals, out length))
			{
				stringBuilder.Append('0');
				if (decimals > 0)
				{
					stringBuilder.Append('.').Append('0', decimals);
				}
				i += length - 1;
			}
			else
			{
				if (string.CompareOrdinal(printf, i, "%%", 0, "%%".Length) == 0)
				{
					i += "%%".Length - 1;
				}
				stringBuilder.Append('\\').Append(printf[i]);
			}
		}
		if (zero == null)
		{
			return stringBuilder.ToString();
		}
		stringBuilder.Append(";;");
		for (int j = 0; j < zero.Length; j++)
		{
			stringBuilder.Append('\\').Append(zero[j]);
		}
		return stringBuilder.ToString();
	}

	private static bool TryFraction(string printf, int index, out int decimals, out int length)
	{
		decimals = 0;
		length = 0;
		if (string.CompareOrdinal(printf, index, "%.", 0, "%.".Length) != 0)
		{
			return false;
		}
		int i;
		for (i = index + "%.".Length; i < printf.Length && char.IsAsciiDigit(printf[i]); i++)
		{
			decimals = decimals * 10 + (printf[i] - 48);
		}
		if (i == index + "%.".Length || i >= printf.Length || printf[i] != 'f')
		{
			decimals = 0;
			return false;
		}
		length = i + 1 - index;
		return true;
	}
}
