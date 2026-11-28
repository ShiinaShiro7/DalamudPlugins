using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Travel;

namespace ShiroAutoTreasureMaps.Core.Market;

internal static class LootPrices
{
	private const string Endpoint = "https://universalis.app/api/v2/{0}/{1}?listings=0&entries=0&fields=items.itemID%2Citems.minPriceNQ%2Citems.minPrice";

	private const int RefreshMs = 1800000;

	private const int RetryMs = 60000;

	private const int WantedForMs = 5000;

	private static Dictionary<uint, int> prices = new Dictionary<uint, int>();

	private static long wantedAtMs = -4611686018427387904L;

	private static int failures;

	private static bool wasEnabled;

	private static Task<Dictionary<uint, int>>? pending;

	private static long nextRequestAtMs;

	private static uint pricedHomeWorld;

	public static bool Enabled => Plugin.Instance.Configuration.LootPriceEstimates;

	public static string DataCenter { get; private set; } = string.Empty;

	public static int Revision { get; private set; }

	public static bool Loaded => prices.Count > 0;

	public static void Want()
	{
		wantedAtMs = Environment.TickCount64;
	}

	public static void Tick()
	{
		bool enabled = Enabled;
		if (enabled != wasEnabled)
		{
			wasEnabled = enabled;
			Revision++;
		}
		Task<Dictionary<uint, int>> task = pending;
		if (task != null)
		{
			if (task.IsCompleted)
			{
				Collect(task);
			}
		}
		else
		{
			if (!enabled || (!Plugin.Instance.Controller.Running && Environment.TickCount64 - wantedAtMs > 5000))
			{
				return;
			}
			uint home = Worlds.Home;
			if (home == 0 || (Environment.TickCount64 < nextRequestAtMs && home == pricedHomeWorld))
			{
				return;
			}
			string dataCenter = Worlds.DataCenterOf(home);
			if (dataCenter.Length != 0)
			{
				pricedHomeWorld = home;
				DataCenter = dataCenter;
				nextRequestAtMs = Environment.TickCount64 + Math.Min(1800000, 60000 << Math.Min(failures, 5));
				string ids = string.Join(',', RareLoot.AllItems.ToArray());
				pending = Task.Run(() => Fetch(dataCenter, ids));
			}
		}
	}

	public static int Of(uint itemId)
	{
		if (!Enabled)
		{
			return 0;
		}
		return prices.GetValueOrDefault(itemId);
	}

	public static long ValueOf(Dictionary<uint, int>? items)
	{
		if (items == null)
		{
			return 0L;
		}
		long num = 0L;
		foreach (var (itemId, num4) in items)
		{
			num += (long)Of(itemId) * (long)num4;
		}
		return num;
	}

	public static long ValueOf(Dictionary<uint, MapTally>? tallies)
	{
		if (tallies == null)
		{
			return 0L;
		}
		long num = 0L;
		foreach (MapTally value in tallies.Values)
		{
			num += ValueOf(value.Items);
		}
		return num;
	}

	private static void Collect(Task<Dictionary<uint, int>> request)
	{
		pending = null;
		if (!request.IsCompletedSuccessfully)
		{
			string message = "Loot prices: Universalis request for " + DataCenter + " failed: " + request.Exception?.GetBaseException().Message;
			if (failures++ == 0)
			{
				RunLog.Warning(message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Market\\LootPrices.cs");
			}
			else
			{
				RunLog.Debug(message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Market\\LootPrices.cs");
			}
			return;
		}
		failures = 0;
		prices = request.Result;
		nextRequestAtMs = Environment.TickCount64 + 1800000;
		Revision++;
		RunLog.Debug($"Loot prices: {prices.Count} item(s) priced on {DataCenter}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Market\\LootPrices.cs");
	}

	private static async Task<Dictionary<uint, int>> Fetch(string dataCenter, string ids)
	{
		string requestUri = string.Format(CultureInfo.InvariantCulture, "https://universalis.app/api/v2/{0}/{1}?listings=0&entries=0&fields=items.itemID%2Citems.minPriceNQ%2Citems.minPrice", Uri.EscapeDataString(dataCenter), ids);
		using HttpResponseMessage response = await Universalis.Client.GetAsync(requestUri).ConfigureAwait(continueOnCapturedContext: false);
		response.EnsureSuccessStatusCode();
		Dictionary<uint, int> result;
		await using (Stream body = await response.Content.ReadAsStreamAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			using JsonDocument jsonDocument = await JsonDocument.ParseAsync(body).ConfigureAwait(continueOnCapturedContext: false);
			Dictionary<uint, int> dictionary = new Dictionary<uint, int>();
			if (!jsonDocument.RootElement.TryGetProperty("items", out var value) || value.ValueKind != JsonValueKind.Object)
			{
				result = dictionary;
			}
			else
			{
				foreach (JsonProperty item in value.EnumerateObject())
				{
					JsonElement value2 = item.Value;
					uint num = ReadUInt(value2, "itemID");
					uint num2 = ReadUInt(value2, "minPriceNQ");
					if (num2 == 0)
					{
						num2 = ReadUInt(value2, "minPrice");
					}
					if (num != 0 && num2 != 0)
					{
						dictionary[num] = (int)Math.Min(num2, 2147483647u);
					}
				}
				result = dictionary;
			}
		}
		return result;
	}

	private static uint ReadUInt(JsonElement element, string name)
	{
		if (!element.TryGetProperty(name, out var value) || !value.TryGetUInt32(out var value2))
		{
			return 0u;
		}
		return value2;
	}
}
