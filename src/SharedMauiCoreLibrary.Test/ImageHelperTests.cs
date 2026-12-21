using AndreasReitberger.Shared.Core.Utilities;
using Microsoft.Maui.Controls;

namespace SharedMauiCoreLibrary.Test;

public class ImageHelperTests
{
    [Test]
    public async Task LoadImageFromStream_ProvidesAReadableStreamOnDeferredLoad()
    {
        string filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.image");
        byte[] expected = [10, 20, 30, 40];
        await File.WriteAllBytesAsync(filePath, expected);

        try
        {
            ImageSource? imageSource = await ImageHelper.LoadImageFromStream(filePath);
            Assert.That(imageSource, Is.InstanceOf<IStreamImageSource>());

            IStreamImageSource streamImageSource = (IStreamImageSource)imageSource!;
            using Stream stream = await streamImageSource.GetStreamAsync(CancellationToken.None);
            byte[] actual = new byte[expected.Length];
            await stream.ReadExactlyAsync(actual);

            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(await ImageHelper.ToArrayAsync(filePath), Is.EqualTo(expected));
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [Test]
    public async Task LoadImageFromStream_ReturnsNullForMissingFile()
    {
        string filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.missing");

        Assert.That(await ImageHelper.LoadImageFromStream(filePath), Is.Null);
    }
}
