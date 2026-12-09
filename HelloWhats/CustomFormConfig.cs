using System;
using System.IO;
using System.Windows.Forms;
using MaterialSkin;
using Newtonsoft.Json;

namespace HelloWhats;

public class CustomFormConfig
{
	public Primary PrimaryColor { get; set; } = Primary.Indigo900;

	public Primary DarkColor { get; set; } = Primary.Indigo900;

	public Primary LightColor { get; set; } = Primary.Indigo300;

	public Accent AccentColor { get; set; } = Accent.Blue200;

	public MaterialSkinManager.Themes Theme { get; set; } = MaterialSkinManager.Themes.LIGHT;

	public TextShade TextShade { get; set; } = TextShade.WHITE;

	public string AppName { get; set; } = "Yajes Plus";

	private static string ConfigFilePath => Path.Combine(Application.StartupPath, "theme_config.json");

	public static CustomFormConfig LoadConfig()
	{
		try
		{
			if (File.Exists(ConfigFilePath))
			{
				string value = File.ReadAllText(ConfigFilePath);
				CustomFormConfig customFormConfig = JsonConvert.DeserializeObject<CustomFormConfig>(value) ?? new CustomFormConfig();
				if (string.IsNullOrWhiteSpace(customFormConfig.AppName))
				{
					customFormConfig.AppName = "Yajes Plus";
				}
				return customFormConfig;
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error loading config: " + ex.Message);
		}
		return new CustomFormConfig();
	}

	public void SaveConfig()
	{
		try
		{
			if (string.IsNullOrWhiteSpace(AppName))
			{
				AppName = "Yajes Plus";
			}
			string contents = JsonConvert.SerializeObject(this, Formatting.Indented);
			File.WriteAllText(ConfigFilePath, contents);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error saving config: " + ex.Message);
		}
	}

	public void ApplyToMaterialSkinManager(MaterialSkinManager manager)
	{
		manager.Theme = Theme;
		manager.ColorScheme = new ColorScheme(PrimaryColor, DarkColor, LightColor, AccentColor, TextShade);
	}
}
