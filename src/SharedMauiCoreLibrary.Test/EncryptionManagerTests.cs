using AndreasReitberger.Shared.Core.Utilities;

namespace SharedMauiCoreLibrary.Test;

public class EncryptionManagerTests
{
    [Test]
    public void SaltWithPasswordString_DoesNotModifyCallerSalt()
    {
        byte[] salt = [1, 2, 3, 4, 5, 6, 7, 8];
        byte[] originalSalt = [.. salt];

        byte[] derivedKey = EncryptionManager.SaltWithPasswordString("password", salt, keySize: 32);

        Assert.That(derivedKey, Has.Length.EqualTo(32));
        Assert.That(salt, Is.EqualTo(originalSalt));
    }

    [Test]
    public void SaltWithPasswordString_RejectsInvalidParameters()
    {
        Assert.Throws<ArgumentNullException>(() => EncryptionManager.SaltWithPasswordString(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => EncryptionManager.SaltWithPasswordString("password", keySize: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => EncryptionManager.SaltWithPasswordString("password", iterations: 0));
        Assert.Throws<ArgumentException>(() => EncryptionManager.SaltWithPasswordString("password", []));
    }
}
