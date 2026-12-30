using Android.Graphics;
using Android.Media;
using System.Runtime.Versioning;

namespace AndreasReitberger.Shared.Core.Services
{
    public partial class ImageResizerService
    {
        // Source: https://github.com/xamarin/xamarin-forms-samples/blob/master/XamFormsImageResize/XamFormsImageResize/ImageResizer.cs
        [SupportedOSPlatform(SPlatforms.AndroidVersion)]
        public static partial  byte[] ResizeImage(byte[] imageData, float width, float height)
        {
            if (imageData is null || imageData.Length == 0) return [];
            ImageTargetSize.Validate(width, height);

            // Load the bitmap
            using Bitmap? originalImage = BitmapFactory.DecodeByteArray(imageData, 0, imageData.Length);
            if (originalImage is null) return [];

            // The decoder ignores the orientation of the photo
            using Matrix matrix = new();
            bool isRotated = ApplyOrientation(matrix, GetOrientation(imageData));
            (int targetWidth, int targetHeight) = isRotated
                ? ImageTargetSize.Get(originalImage.Height, originalImage.Width, width, height)
                : ImageTargetSize.Get(originalImage.Width, originalImage.Height, width, height);

            using Bitmap resizedImage = Bitmap.CreateScaledBitmap(
                originalImage, isRotated ? targetHeight : targetWidth, isRotated ? targetWidth : targetHeight, true);
            using Bitmap uprightImage = Bitmap.CreateBitmap(
                resizedImage, 0, 0, resizedImage.Width, resizedImage.Height, matrix, true);

            using MemoryStream ms = new();
            if (Bitmap.CompressFormat.Jpeg is Bitmap.CompressFormat format)
                uprightImage.Compress(format: format, 100, ms);
            return ms.ToArray();
        }

        static Orientation GetOrientation(byte[] imageData)
        {
            // Reading from a stream needs API 24
            if (!OperatingSystem.IsAndroidVersionAtLeast(24)) return Orientation.Normal;
            try
            {
                using MemoryStream stream = new(imageData, writable: false);
                using ExifInterface exif = new(stream);
                return (Orientation)exif.GetAttributeInt(ExifInterface.TagOrientation, (int)Orientation.Normal);
            }
            catch (Java.IO.IOException)
            {
                // The format has no EXIF data
                return Orientation.Normal;
            }
        }

        // Returns true if width and height are swapped
        static bool ApplyOrientation(Matrix matrix, Orientation orientation)
        {
            switch (orientation)
            {
                case Orientation.FlipHorizontal:
                    matrix.PostScale(-1, 1);
                    return false;
                case Orientation.Rotate180:
                    matrix.PostRotate(180);
                    return false;
                case Orientation.FlipVertical:
                    matrix.PostScale(1, -1);
                    return false;
                case Orientation.Transpose:
                    matrix.PostRotate(90);
                    matrix.PostScale(-1, 1);
                    return true;
                case Orientation.Rotate90:
                    matrix.PostRotate(90);
                    return true;
                case Orientation.Transverse:
                    matrix.PostRotate(-90);
                    matrix.PostScale(-1, 1);
                    return true;
                case Orientation.Rotate270:
                    matrix.PostRotate(270);
                    return true;
                default:
                    return false;
            }
        }
    }
}
