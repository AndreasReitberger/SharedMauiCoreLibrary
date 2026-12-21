namespace AndreasReitberger.Shared.Core.Utilities
{
    public static class CollectionHelper
    {
        public static IEnumerable<List<T>> Split<T>(List<T> source, int size)
        {
            if (source is null)
                throw new ArgumentNullException(nameof(source));
            if (size <= 0)
                throw new ArgumentOutOfRangeException(nameof(size), "Chunk size must be greater than zero.");

            List<List<T>> chunks = new(source.Count == 0 ? 0 : (source.Count - 1) / size + 1);
            for (int offset = 0; offset < source.Count;)
            {
                int count = Math.Min(size, source.Count - offset);
                chunks.Add(source.GetRange(offset, count));
                offset += count;
            }

            return chunks;
        }
    }
}
