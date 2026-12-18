namespace YajesPlus;

/// <summary>
/// Where Yajes Plus releases are published: the installer, update.json and the one-time Google Maps engine download.
/// This is the only place that names the release location; change it here when the downloads move.
/// </summary>
internal static class ReleaseFeed
{
	public const string Releases = "https://github.com/samie3/YajesPlus-/releases";

	/// <summary>update.json of the newest release (version, installer url and sha256, and the "mapsEngine" download).</summary>
	public const string UpdateManifestUrl = Releases + "/latest/download/update.json";

	/// <summary>A file attached to the release of the given version (for example 1.0.9).</summary>
	public static string AssetUrl(System.Version version, string asset)
	{
		return Releases + "/download/v" + version.ToString(3) + "/" + asset;
	}

	/// <summary>A file attached to the newest release.</summary>
	public static string LatestAssetUrl(string asset)
	{
		return Releases + "/latest/download/" + asset;
	}
}
