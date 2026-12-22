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

	private static string ConfigFilePath => Path.Combine(Application.StartupPath, "theme_config.json");

	public static CustomFormConfig LoadConfig()
	{
		try
		{
			if (File.Exists(ConfigFilePath))
			{
				return JsonConvert.DeserializeObject<CustomFormConfig>(File.ReadAllText(ConfigFilePath)) ?? new CustomFormConfig();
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
