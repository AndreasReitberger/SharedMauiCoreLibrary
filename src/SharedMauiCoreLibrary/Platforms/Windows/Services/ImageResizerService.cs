using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;
using System.Runtime.Versioning;

namespace AndreasReitberger.Shared.Core.Services
{
    public partial class ImageResizerService
    {
        [SupportedOSPlatform(SPlatforms.WindowsVersion)]
        public static partial byte[] ResizeImage(byte[] imageData, float width, float height)
        {
            if (imageData is null || imageData.Length == 0)
                return [];
            if (!IsValidDimension(width))
                throw new ArgumentOutOfRangeException(nameof(width), "Dimensions must be positive or -1 to preserve aspect ratio.");
            if (!IsValidDimension(height))
                throw new ArgumentOutOfRangeException(nameof(height), "Dimensions must be positive or -1 to preserve aspect ratio.");
            if (width == -1 && height == -1)
                throw new ArgumentException("At least one target dimension must be specified.");

            using MemoryStream input = new(imageData, writable: false);
            Microsoft.Maui.Graphics.IImage image;
            try
            {
                image = new PlatformImageLoadingService().FromStream(input, GetImageFormat(imageData));
            }
            catch (ArgumentException)
            {
                return [];
            }

            if (image.Width <= 0 || image.Height <= 0)
            {
                DisposeImage(image);
                return [];
            }

            float aspectRatio = image.Width / image.Height;
            if (width == -1)
                width = height * aspectRatio;
            else if (height == -1)
                height = width / aspectRatio;

            try
            {
                Microsoft.Maui.Graphics.IImage resizedImage = image.Resize(width, height, ResizeMode.Stretch);
                try
                {
                    using MemoryStream output = new();
                    resizedImage.Save(output, ImageFormat.Jpeg, 1f);
                    return output.ToArray();
                }
                finally
                {
                    if (!ReferenceEquals(resizedImage, image))
                        DisposeImage(resizedImage);
                }
            }
            finally
            {
                DisposeImage(image);
            }
        }

        static bool IsValidDimension(float dimension) =>
            dimension == -1 || (float.IsFinite(dimension) && dimension > 0);

        static void DisposeImage(Microsoft.Maui.Graphics.IImage image)
        {
            if (image is IDisposable disposableImage)
                disposableImage.Dispose();
        }

        static ImageFormat GetImageFormat(byte[] imageData)
        {
            if (imageData.Length >= 3 && imageData[0] == 0xFF && imageData[1] == 0xD8 && imageData[2] == 0xFF)
                return ImageFormat.Jpeg;
            if (imageData.Length >= 8 &&
                imageData[0] == 0x89 && imageData[1] == 0x50 && imageData[2] == 0x4E && imageData[3] == 0x47 &&
                imageData[4] == 0x0D && imageData[5] == 0x0A && imageData[6] == 0x1A && imageData[7] == 0x0A)
                return ImageFormat.Png;
            if (imageData.Length >= 6 &&
                imageData[0] == 'G' && imageData[1] == 'I' && imageData[2] == 'F' &&
                imageData[3] == '8' && (imageData[4] == '7' || imageData[4] == '9') && imageData[5] == 'a')
                return ImageFormat.Gif;
            if (imageData.Length >= 4 &&
                ((imageData[0] == 'I' && imageData[1] == 'I' && imageData[2] == 42 && imageData[3] == 0) ||
                 (imageData[0] == 'M' && imageData[1] == 'M' && imageData[2] == 0 && imageData[3] == 42)))
                return ImageFormat.Tiff;
            if (imageData.Length >= 2 && imageData[0] == 'B' && imageData[1] == 'M')
                return ImageFormat.Bmp;

            throw new ArgumentException("The image format is not supported.", nameof(imageData));
        }
    }
}
