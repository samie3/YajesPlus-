namespace YajesPlus;

/// <summary>Tells Arabic text from English text by the share of Arabic letters (used for templates).</summary>
public static class TextLanguage
{
	/// <summary>"ar" when at least 30% of the letters (outside [VARIABLES]) are Arabic, "en" when there are Latin letters, else the fallback.</summary>
	public static string Detect(string text, string fallback)
	{
		int arabic = 0;
		int latin = 0;
		int depth = 0;
		foreach (char character in text ?? "")
		{
			if (character == '[')
			{
				depth++;
				continue;
			}
			if (character == ']')
			{
				depth = System.Math.Max(0, depth - 1);
				continue;
			}
			if (depth > 0)
			{
				continue;
			}
			if ((character >= '\u0600' && character <= '\u06FF') || (character >= '\u0750' && character <= '\u077F') || (character >= '\u08A0' && character <= '\u08FF') || (character >= '\uFB50' && character <= '\uFDFF') || (character >= '\uFE70' && character <= '\uFEFF'))
			{
				if (char.IsLetter(character))
				{
					arabic++;
				}
			}
			else if ((character >= 'A' && character <= 'Z') || (character >= 'a' && character <= 'z'))
			{
				latin++;
			}
		}
		if (arabic + latin == 0)
		{
			return fallback == "ar" ? "ar" : "en";
		}
		return arabic * 10 >= (arabic + latin) * 3 ? "ar" : "en";
	}
}
