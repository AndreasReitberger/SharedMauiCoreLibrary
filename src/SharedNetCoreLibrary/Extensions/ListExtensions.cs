using AndreasReitberger.Shared.Core.Utilities;

namespace AndreasReitberger.Shared.Core.Extensions
{
    public static class ListExtensions
    {
        public static IEnumerable<List<T>> Split<T>(this List<T> source, int size)
        {
            return CollectionHelper.Split(source, size);
        }
    }
}
