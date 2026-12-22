using System;
using System.IO;
using System.Windows.Forms;
using MaterialSkin;
using Newtonsoft.Json;

namespace YajesPlus;

/// <summary>Colors of the MaterialSkin controls that some hosted screens still use. The product name and icon are
/// fixed (Strings.AppTitle, Strings.AppIcon); an old theme_config.json can no longer rename or re-icon the app.</summary>
public class CustomFormConfig
{
	public Primary PrimaryColor { get; set; } = Primary.Indigo900;

	public Primary DarkColor { get; set; } = Primary.Indigo900;

	public Primary LightColor { get; set; } = Primary.Indigo300;

	public Accent AccentColor { get; set; } = Accent.Blue200;

	public MaterialSkinManager.Themes Theme { get; set; } = MaterialSkinManager.Themes.LIGHT;

	public TextShade TextShade { get; set; } = TextShade.WHITE;

	// Next to the exe in classic installs; the Microsoft Store install folder is read-only, so packaged builds read a
	// theme from the per-user data folder first and still read a theme shipped next to the exe as the default.
	private static string ConfigFilePath => Path.Combine(AppPackage.WritableAppFolder, "theme_config.json");

	private static string ShippedConfigFilePath => Path.Combine(Application.StartupPath, "theme_config.json");

	public static CustomFormConfig LoadConfig()
	{
		try
		{
			string path = File.Exists(ConfigFilePath) ? ConfigFilePath : ShippedConfigFilePath;
			if (File.Exists(path))
			{
				return JsonConvert.DeserializeObject<CustomFormConfig>(File.ReadAllText(path)) ?? new CustomFormConfig();
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("CustomFormConfig.Load", ex);
		}
		return new CustomFormConfig();
	}

	public void ApplyToMaterialSkinManager(MaterialSkinManager manager)
	{
		manager.Theme = Theme;
		manager.ColorScheme = new ColorScheme(PrimaryColor, DarkColor, LightColor, AccentColor, TextShade);
	}
}
