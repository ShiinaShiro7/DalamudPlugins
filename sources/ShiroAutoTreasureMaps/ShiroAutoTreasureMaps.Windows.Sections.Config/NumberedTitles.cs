using System;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal sealed class NumberedTitles
{
	private const string OrdinalSeparator = ".  ";

	private string[] titles = Array.Empty<string>();

	private string[] sources = Array.Empty<string>();

	public string Of(int index, string text)
	{
		if (index >= titles.Length)
		{
			Array.Resize(ref titles, Math.Max(index + 1, titles.Length * 2));
			Array.Resize(ref sources, titles.Length);
		}
		if ((object)sources[index] != text)
		{
			sources[index] = text;
			titles[index] = NumberText.Of(index + 1) + ".  " + text;
		}
		return titles[index];
	}
}
