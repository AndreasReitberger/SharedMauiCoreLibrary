using CoreGraphics;
using System.Runtime.Versioning;
using UIKit;

namespace AndreasReitberger.Shared.Core.Services
{
    public partial class ImageResizerService
    {
        // Source: https://github.com/xamarin/xamarin-forms-samples/blob/master/XamFormsImageResize/XamFormsImageResize/ImageResizer.cs
        [SupportedOSPlatform(SPlatforms.IOSVersion)]
        [SupportedOSPlatform(SPlatforms.MACCatalystVersion)]
        public static partial byte[] ResizeImage(byte[] imageData, float width, float height)
        {
            if (imageData is null || imageData.Length == 0) return [];
            ImageTargetSize.Validate(width, height);

            using UIImage? originalImage = ImageFromByteArray(imageData);
            if (originalImage is null || originalImage.Size.Width <= 0 || originalImage.Size.Height <= 0) return [];

            // `Size` and `Draw` respect the orientation of the image, so the result is always upright
            (int targetWidth, int targetHeight) = ImageTargetSize.Get((float)originalImage.Size.Width, (float)originalImage.Size.Height, width, height);
            CGRect targetRect = new(0, 0, targetWidth, targetHeight);
            // One pixel per point, independent of the screen
            using UIGraphicsImageRendererFormat format = new() { Scale = 1 };
            using UIGraphicsImageRenderer renderer = new(targetRect.Size, format);
            using UIImage resizedImage = renderer.CreateImage(_ => originalImage.Draw(targetRect));
            // save the image as a jpeg
            using Foundation.NSData? jpeg = resizedImage.AsJPEG();
            return jpeg?.ToArray() ?? [];
        }

        static UIImage? ImageFromByteArray(byte[] data)
        {
            if (data is null)
            {
                return null;
            }
            UIImage image;
            try
            {
                image = new UIImage(Foundation.NSData.FromArray(data));
            }
            catch (Exception e)
            {
                Console.WriteLine("Image load failed: " + e.Message);
                return null;
            }
            return image;
        }
    }
}
