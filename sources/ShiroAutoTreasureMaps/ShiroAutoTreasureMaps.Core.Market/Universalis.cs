using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ShiroAutoTreasureMaps.Core.Market;

internal static class Universalis
{
	private const string Endpoint = "https://universalis.app/api/v2/{0}/{1}?listings=50&entries=0&fields={2}";

	private const string SingleFields = "listings.worldID%2Clistings.pricePerUnit%2Clistings.quantity%2Clistings.tax%2CworldUploadTimes";

	private const string ManyFields = "items.listings.worldID%2Citems.listings.pricePerUnit%2Citems.listings.quantity%2Citems.listings.tax%2Citems.worldUploadTimes";

	private const int RequestTimeoutSeconds = 10;

	private static readonly HttpClient client = CreateClient();

	internal static HttpClient Client => client;

	public static Task<Dictionary<uint, ItemListings>> Listings(string dataCenter, IReadOnlyList<uint> itemIds, CancellationToken cancel)
	{
		return Task.Run(() => Fetch(dataCenter, itemIds, cancel), cancel);
	}

	private static async Task<Dictionary<uint, ItemListings>> Fetch(string dataCenter, IReadOnlyList<uint> itemIds, CancellationToken cancel)
	{
		Dictionary<uint, ItemListings> found = new Dictionary<uint, ItemListings>();
		if (itemIds.Count == 0)
		{
			return found;
		}
		string arg = string.Join("%2C", itemIds.Select((uint id) => id.ToString(CultureInfo.InvariantCulture)));
		string requestUri = string.Format(CultureInfo.InvariantCulture, "https://universalis.app/api/v2/{0}/{1}?listings=50&entries=0&fields={2}", Uri.EscapeDataString(dataCenter), arg, (itemIds.Count == 1) ? "listings.worldID%2Clistings.pricePerUnit%2Clistings.quantity%2Clistings.tax%2CworldUploadTimes" : "items.listings.worldID%2Citems.listings.pricePerUnit%2Citems.listings.quantity%2Citems.listings.tax%2Citems.worldUploadTimes");
		using HttpResponseMessage response = await client.GetAsync(requestUri, cancel).ConfigureAwait(continueOnCapturedContext: false);
		response.EnsureSuccessStatusCode();
		Dictionary<uint, ItemListings> result;
		await using (Stream body = await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(continueOnCapturedContext: false))
		{
			using JsonDocument jsonDocument = await JsonDocument.ParseAsync(body, default, cancel).ConfigureAwait(continueOnCapturedContext: false);
			JsonElement rootElement = jsonDocument.RootElement;
			JsonElement value;
			if (itemIds.Count == 1)
			{
				found[itemIds[0]] = ReadItem(rootElement);
				result = found;
			}
			else if (!rootElement.TryGetProperty("items", out value) || value.ValueKind != JsonValueKind.Object)
			{
				result = found;
			}
			else
			{
				foreach (JsonProperty item in value.EnumerateObject())
				{
					if (uint.TryParse(item.Name, NumberStyles.None, CultureInfo.InvariantCulture, out var result2))
					{
						found[result2] = ReadItem(item.Value);
					}
				}
				result = found;
			}
		}
		return result;
	}

	private static ItemListings ReadItem(JsonElement item)
	{
		List<WorldListing> list = new List<WorldListing>();
		if (item.TryGetProperty("listings", out var value) && value.ValueKind == JsonValueKind.Array)
		{
			foreach (JsonElement item2 in value.EnumerateArray())
			{
				list.Add(new WorldListing(ReadUInt(item2, "worldID"), (int)ReadUInt(item2, "pricePerUnit"), (int)ReadUInt(item2, "quantity"), (int)ReadUInt(item2, "tax")));
			}
		}
		Dictionary<uint, long> dictionary = new Dictionary<uint, long>();
		if (item.TryGetProperty("worldUploadTimes", out var value2) && value2.ValueKind == JsonValueKind.Object)
		{
			foreach (JsonProperty item3 in value2.EnumerateObject())
			{
				if (uint.TryParse(item3.Name, NumberStyles.None, CultureInfo.InvariantCulture, out var result) && item3.Value.TryGetInt64(out var value3))
				{
					dictionary[result] = value3;
				}
			}
		}
		return new ItemListings(list, dictionary);
	}

	private static uint ReadUInt(JsonElement element, string name)
	{
		if (!element.TryGetProperty(name, out var value) || !value.TryGetUInt32(out var value2))
		{
			return 0u;
		}
		return value2;
	}

	private static HttpClient CreateClient()
	{
		HttpClient httpClient = new HttpClient();
		httpClient.Timeout = TimeSpan.FromSeconds(10L);
		httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("ShiroAutoTreasureMaps (Dalamud plugin)");
		return httpClient;
	}
}
