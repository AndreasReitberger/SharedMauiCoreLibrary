using AndreasReitberger.Shared.Core.Extensions;
using AndreasReitberger.Shared.Core.Utilities;

namespace SharedMauiCoreLibrary.Test;

public class CollectionHelperTests
{
    [Test]
    public void Split_ReturnsChunksWithAtMostRequestedSize()
    {
        List<int> source = [1, 2, 3, 4, 5];

        List<List<int>> chunks = CollectionHelper.Split(source, 2).ToList();

        Assert.That(chunks, Is.EqualTo(new List<List<int>>
        {
            new() { 1, 2 },
            new() { 3, 4 },
            new() { 5 }
        }));
    }

    [Test]
    public void ListSplitExtension_HandlesEmptyList()
    {
        List<List<int>> chunks = new List<int>().Split(3).ToList();

        Assert.That(chunks, Is.Empty);
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Split_RejectsNonPositiveChunkSize(int size)
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => CollectionHelper.Split(new List<int>(), size))!;

        Assert.That(exception.ParamName, Is.EqualTo("size"));
    }

    [Test]
    public void Split_RejectsNullSource()
    {
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => CollectionHelper.Split<int>(null!, 1))!;

        Assert.That(exception.ParamName, Is.EqualTo("source"));
    }
}
