using System;
using System.Collections.Generic;

namespace HelloWhats;

public static class StaticMethods
{
	public static readonly string media = "media";

	public static readonly string location = "location";

	public static readonly string contact = "contact";

	public static readonly string audio = "audio";

	public static readonly string sticker = "sticker";

	public static readonly string videoNote = "videoNote";

	private static Random rng = new Random();

	public static void Shuffle<T>(this IList<T> list)
	{
		int num = list.Count;
		while (num > 1)
		{
			num--;
			int index = rng.Next(num + 1);
			T value = list[index];
			list[index] = list[num];
			list[num] = value;
		}
	}
}
