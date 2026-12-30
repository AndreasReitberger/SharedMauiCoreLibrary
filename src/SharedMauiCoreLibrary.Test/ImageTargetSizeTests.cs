using AndreasReitberger.Shared.Core.Services;

namespace SharedMauiCoreLibrary.Test;

public class ImageTargetSizeTests
{
    [TestCase(200, -1, 200, 100)]
    [TestCase(-1, 200, 400, 200)]
    [TestCase(50, 60, 50, 60)]
    [TestCase(1, -1, 1, 1)]
    public void Get_KeepsTheAspectRatio(float width, float height, int expectedWidth, int expectedHeight)
        => Assert.That(ImageTargetSize.Get(4000, 2000, width, height), Is.EqualTo((expectedWidth, expectedHeight)));

    [TestCase(0, 10)]
    [TestCase(10, -2)]
    [TestCase(float.NaN, 10)]
    [TestCase(10, float.PositiveInfinity)]
    [TestCase(-1, -1)]
    public void Validate_RejectsInvalidSizes(float width, float height)
        => Assert.That(() => ImageTargetSize.Validate(width, height), Throws.InstanceOf<ArgumentException>());
}
