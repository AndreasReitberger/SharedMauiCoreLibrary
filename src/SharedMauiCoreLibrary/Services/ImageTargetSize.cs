namespace AndreasReitberger.Shared.Core.Services
{
    static class ImageTargetSize
    {
        /// <summary>
        /// Checks the wanted size, so that each platform handles invalid values in the same way.
        /// </summary>
        public static void Validate(float width, float height)
        {
            if (!IsValidDimension(width))
                throw new ArgumentOutOfRangeException(nameof(width), "Dimensions must be positive or -1 to preserve aspect ratio.");
            if (!IsValidDimension(height))
                throw new ArgumentOutOfRangeException(nameof(height), "Dimensions must be positive or -1 to preserve aspect ratio.");
            if (width == -1 && height == -1)
                throw new ArgumentException("At least one target dimension must be specified.");
        }

        /// <summary>
        /// Gets the size in pixels. A dimension of <c>-1</c> is calculated from the aspect ratio of the (upright) image.
        /// </summary>
        public static (int Width, int Height) Get(float imageWidth, float imageHeight, float width, float height)
        {
            float aspectRatio = imageWidth / imageHeight;
            if (width == -1)
                width = height * aspectRatio;
            else if (height == -1)
                height = width / aspectRatio;
            return (Math.Max(1, (int)width), Math.Max(1, (int)height));
        }

        static bool IsValidDimension(float dimension) =>
            dimension == -1 || (float.IsFinite(dimension) && dimension > 0);
    }
}
