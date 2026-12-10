namespace Client
{
	using System.IO;
	using System.Windows.Media;
	using System.Windows.Media.Imaging;

	internal static class Image
	{
		public static BitmapImage? LoadImage(byte[]? data)
		{
			if (data is null)
				return null;

			BitmapImage image = new();

			using (MemoryStream stream = new(data))
			{
				image.BeginInit();
				image.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
				image.CacheOption = BitmapCacheOption.OnLoad;
				image.StreamSource = stream;
				image.EndInit();
			}

			image.Freeze();

			return image;
		}

		public static byte[]? Compress(byte[] data, int width, int height, int quality = 85)
		{
			try
			{
				BitmapImage image = new();

				using (MemoryStream stream = new(data))
				{
					image.BeginInit();
					image.CacheOption = BitmapCacheOption.OnLoad;
					image.StreamSource = stream;
					image.EndInit();
				}

				image.Freeze();

				TransformedBitmap scaled = new(image,
					new ScaleTransform((double)width / image.PixelWidth, (double)height / image.PixelHeight));

				scaled.Freeze();

				JpegBitmapEncoder encoder = new() { QualityLevel = quality };
				encoder.Frames.Add(BitmapFrame.Create(scaled));

				using MemoryStream output = new();
				encoder.Save(output);
				
				return output.ToArray();
			}
			catch (NotSupportedException) { return null; }
			catch (IOException) { return null; }
			catch (UnauthorizedAccessException) { return null; }
		}
	}
}

