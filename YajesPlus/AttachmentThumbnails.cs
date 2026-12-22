using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace YajesPlus;

/// <summary>
/// Small JPEG previews (data: URLs) of attached images for the composer, the WhatsApp preview and Quick send.
/// Made once per file version (path + size + last write time) and kept in memory, so the state push stays cheap.
/// Formats System.Drawing cannot read (for example .webp) or very large files return "" and the page shows an icon.
/// </summary>
public static class AttachmentThumbnails
{
	private const int MaxSide = 320;

	private const long MaxBytes = 40L * 1024 * 1024;

	private const int MaxCached = 64;

	private static readonly string[] Readable = { ".jpg", ".jpeg", ".png", ".gif", ".bmp" };

	private static readonly object Gate = new object();

	private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Queue<string> Order = new Queue<string>();

	public static string For(string path, string kind)
	{
		if (kind != CampaignAttachments.Image || string.IsNullOrWhiteSpace(path))
		{
			return "";
		}
		try
		{
			string extension = (Path.GetExtension(path) ?? "").ToLowerInvariant();
			if (!Readable.Contains(extension))
			{
				return "";
			}
			FileInfo info = new FileInfo(path);
			if (!info.Exists || info.Length <= 0 || info.Length > MaxBytes)
			{
				return "";
			}
			string key = path + "|" + info.Length + "|" + info.LastWriteTimeUtc.Ticks;
			lock (Gate)
			{
				if (Cache.TryGetValue(key, out string cached))
				{
					return cached;
				}
			}
			string made = Make(path);
			lock (Gate)
			{
				if (!Cache.ContainsKey(key))
				{
					Cache[key] = made;
					Order.Enqueue(key);
					while (Order.Count > MaxCached)
					{
						Cache.Remove(Order.Dequeue());
					}
				}
			}
			return made;
		}
		catch (Exception)
		{
			return "";
		}
	}

	private static string Make(string path)
	{
		try
		{
			using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
			using (Image source = Image.FromStream(stream, false, false))
			{
				ApplyOrientation(source);
				double scale = Math.Min(1.0, (double)MaxSide / Math.Max(source.Width, source.Height));
				int width = Math.Max(1, (int)Math.Round(source.Width * scale));
				int height = Math.Max(1, (int)Math.Round(source.Height * scale));
				using (Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb))
				{
					using (Graphics graphics = Graphics.FromImage(bitmap))
					{
						graphics.Clear(Color.White);
						graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
						graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
						graphics.DrawImage(source, 0, 0, width, height);
					}
					ImageCodecInfo jpeg = ImageCodecInfo.GetImageEncoders().FirstOrDefault((codec) => codec.FormatID == ImageFormat.Jpeg.Guid);
					using (MemoryStream output = new MemoryStream())
					{
						if (jpeg != null)
						{
							using (EncoderParameters parameters = new EncoderParameters(1))
							{
								parameters.Param[0] = new EncoderParameter(Encoder.Quality, 72L);
								bitmap.Save(output, jpeg, parameters);
							}
						}
						else
						{
							bitmap.Save(output, ImageFormat.Jpeg);
						}
						return "data:image/jpeg;base64," + Convert.ToBase64String(output.ToArray());
					}
				}
			}
		}
		catch (Exception)
		{
			return "";
		}
	}

	// Phone photos keep their rotation in EXIF tag 0x0112; turn the image so the preview stands the right way up.
	private static void ApplyOrientation(Image image)
	{
		try
		{
			if (!image.PropertyIdList.Contains(0x0112))
			{
				return;
			}
			int value = image.GetPropertyItem(0x0112).Value[0];
			RotateFlipType flip = value switch
			{
				2 => RotateFlipType.RotateNoneFlipX,
				3 => RotateFlipType.Rotate180FlipNone,
				4 => RotateFlipType.Rotate180FlipX,
				5 => RotateFlipType.Rotate90FlipX,
				6 => RotateFlipType.Rotate90FlipNone,
				7 => RotateFlipType.Rotate270FlipX,
				8 => RotateFlipType.Rotate270FlipNone,
				_ => RotateFlipType.RotateNoneFlipNone
			};
			if (flip != RotateFlipType.RotateNoneFlipNone)
			{
				image.RotateFlip(flip);
			}
		}
		catch (Exception)
		{
		}
	}
}
