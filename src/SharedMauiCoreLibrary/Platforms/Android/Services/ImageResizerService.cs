using Android.Graphics;
using System.Runtime.Versioning;

namespace AndreasReitberger.Shared.Core.Services
{
    public partial class ImageResizerService
    {
        // Source: https://github.com/xamarin/xamarin-forms-samples/blob/master/XamFormsImageResize/XamFormsImageResize/ImageResizer.cs
        [SupportedOSPlatform(SPlatforms.AndroidVersion)]
        public static partial  byte[] ResizeImage(byte[] imageData, float width, float height)
        {
            // Load the bitmap
            using Bitmap? originalImage = BitmapFactory.DecodeByteArray(imageData, 0, imageData.Length);
            if (originalImage is null) return [];

            float ratio = (float)originalImage.Width / originalImage.Height;

            if (height <= -1)
                height = width / ratio;
            else if (width <= -1)
                width = height * ratio;

            using Bitmap resizedImage = Bitmap.CreateScaledBitmap(originalImage, (int)width, (int)height, false);

            using MemoryStream ms = new();
            if (Bitmap.CompressFormat.Jpeg is Bitmap.CompressFormat format)
                resizedImage.Compress(format: format, 100, ms);
            return ms.ToArray();
        }
    }
}
