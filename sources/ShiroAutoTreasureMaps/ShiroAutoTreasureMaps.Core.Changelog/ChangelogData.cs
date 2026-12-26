using System;
using ShiroAutoTreasureMaps.Core.Localization;

namespace ShiroAutoTreasureMaps.Core.Changelog;

internal static class ChangelogData
{
	public static readonly ChangelogEntry[] Entries = new ChangelogEntry[15]
	{
		new ChangelogEntry("1.6.7.0", "2026-12-27", L.Changelog.Release1670),
		new ChangelogEntry("1.6.6.1", "2026-12-27", L.Changelog.Release1661),
		new ChangelogEntry("1.6.6.0", "2026-12-27", L.Changelog.Release1660),
		new ChangelogEntry("1.6.5.0", "2026-12-20", L.Changelog.Release1650),
		new ChangelogEntry("1.6.4.0", "2026-12-20", L.Changelog.Release1640),
		new ChangelogEntry("1.6.3.9", "2026-12-18", L.Changelog.Release1639),
		new ChangelogEntry("1.6.3.8", "2026-12-17", L.Changelog.Release1638),
		new ChangelogEntry("1.6.3.7", "2026-12-17", L.Changelog.Release1637),
		new ChangelogEntry("1.6.0.0", "2026-11-07", L.Changelog.Release1600),
		new ChangelogEntry("1.5.0.0", "2026-11-04", L.Changelog.Release1500),
		new ChangelogEntry("1.4.0.0", "2026-11-03", L.Changelog.Release1400),
		new ChangelogEntry("1.3.0.0", "2026-10-22", L.Changelog.Release1300),
		new ChangelogEntry("1.2.0.0", "2026-10-21", L.Changelog.Release1200),
		new ChangelogEntry("1.1.0.0", "2026-10-21", L.Changelog.Release1100),
		new ChangelogEntry("1.0.0.0", "2026-10-13", L.Changelog.Release1000)
	};

	public static string LatestVersion => Entries[0].Version;

	public static int UnseenCount(string lastSeenVersion)
	{
		for (int i = 0; i < Entries.Length; i++)
		{
			if (string.Equals(Entries[i].Version, lastSeenVersion, StringComparison.Ordinal))
			{
				return i;
			}
		}
		return Entries.Length;
	}
}
