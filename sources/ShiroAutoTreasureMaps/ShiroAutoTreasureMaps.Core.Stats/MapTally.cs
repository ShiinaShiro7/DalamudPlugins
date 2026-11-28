using System;
using System.Collections.Generic;

namespace ShiroAutoTreasureMaps.Core.Stats;

[Serializable]
internal sealed class MapTally
{
	public int Maps { get; set; }

	public int Dungeons { get; set; }

	public Dictionary<int, int> Floors { get; set; } = new Dictionary<int, int>();

	public Dictionary<uint, int> Items { get; set; } = new Dictionary<uint, int>();

	public void NoteFloor(int floor)
	{
		Dungeons++;
		if (floor > 0)
		{
			Floors[floor] = Floors.GetValueOrDefault(floor) + 1;
		}
	}

	public void NoteItem(uint itemId, int quantity)
	{
		Items[itemId] = Items.GetValueOrDefault(itemId) + quantity;
	}

	public void Add(MapTally other)
	{
		Maps += other.Maps;
		Dungeons += other.Dungeons;
		int value;
		foreach (KeyValuePair<int, int> floor in other.Floors)
		{
			floor.Deconstruct(out var key, out value);
			int key2 = key;
			int num = value;
			Floors[key2] = Floors.GetValueOrDefault(key2) + num;
		}
		foreach (KeyValuePair<uint, int> item in other.Items)
		{
			item.Deconstruct(out var key3, out value);
			uint itemId = key3;
			int quantity = value;
			NoteItem(itemId, quantity);
		}
	}

	public MapTally Copy()
	{
		MapTally mapTally = new MapTally();
		mapTally.Add(this);
		return mapTally;
	}

	public static Dictionary<uint, MapTally> Copy(Dictionary<uint, MapTally> tallies)
	{
		Dictionary<uint, MapTally> dictionary = new Dictionary<uint, MapTally>(tallies.Count);
		foreach (var (key, mapTally2) in tallies)
		{
			dictionary[key] = mapTally2.Copy();
		}
		return dictionary;
	}

	public static void AddAll(Dictionary<uint, MapTally> sums, Dictionary<uint, MapTally> tallies)
	{
		foreach (var (key, other) in tallies)
		{
			if (!sums.TryGetValue(key, out MapTally value))
			{
				value = (sums[key] = new MapTally());
			}
			value.Add(other);
		}
	}
}
