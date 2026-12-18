using System;
using System.IO;
using System.Windows.Forms;
using MaterialSkin;
using Newtonsoft.Json;

namespace YajesPlus;

public class CustomFormConfig
{
	public Primary PrimaryColor { get; set; } = Primary.Indigo900;

	public Primary DarkColor { get; set; } = Primary.Indigo900;

	public Primary LightColor { get; set; } = Primary.Indigo300;

	public Accent AccentColor { get; set; } = Accent.Blue200;

	public MaterialSkinManager.Themes Theme { get; set; } = MaterialSkinManager.Themes.LIGHT;

	public TextShade TextShade { get; set; } = TextShade.WHITE;

	public string AppName { get; set; } = "Yajes Plus";

	// Next to the exe in classic installs; the Microsoft Store install folder is read-only, so packaged builds keep it
	// in the per-user data folder and still read a theme shipped next to the exe as the default.
	private static string ConfigFilePath => Path.Combine(AppPackage.WritableAppFolder, "theme_config.json");

	private static string ShippedConfigFilePath => Path.Combine(Application.StartupPath, "theme_config.json");

	public static CustomFormConfig LoadConfig()
	{
		try
		{
			string path = File.Exists(ConfigFilePath) ? ConfigFilePath : ShippedConfigFilePath;
			if (File.Exists(path))
			{
				string value = File.ReadAllText(path);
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
			Utils.LogError("CustomFormConfig.Load", ex);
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
			Directory.CreateDirectory(Path.GetDirectoryName(ConfigFilePath));
			File.WriteAllText(ConfigFilePath, contents);
		}
		catch (Exception ex)
		{
			Utils.LogError("CustomFormConfig.Save", ex);
		}
	}

	public void ApplyToMaterialSkinManager(MaterialSkinManager manager)
	{
		manager.Theme = Theme;
		manager.ColorScheme = new ColorScheme(PrimaryColor, DarkColor, LightColor, AccentColor, TextShade);
	}
}
