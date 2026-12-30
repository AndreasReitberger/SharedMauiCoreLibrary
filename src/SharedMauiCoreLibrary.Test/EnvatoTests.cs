using AndreasReitberger.Shared.Core.Licensing.Envato;
using AndreasReitberger.Shared.Core.Licensing.SourceGeneration;
using System.Text.Json;

namespace SharedMauiCoreLibrary.Test;

public class EnvatoTests
{
    // Shortened example of the Envato documentation
    const string Response = """
        {
          "amount": "19.84",
          "sold_at": "2016-09-07T10:54:28+10:00",
          "license": "Regular License",
          "support_amount": 7.16,
          "supported_until": null,
          "item": {
            "id": 17022701,
            "name": "SEO Studio",
            "number_of_sales": 7,
            "author_username": "baileyherbert",
            "updated_at": "2017-11-02T15:57:41+11:00"
          },
          "buyer": "test",
          "purchase_count": 1
        }
        """;

    [Test]
    public void PurchaseResponse_IsRead()
    {
        EnvatoVerifyPurchaseCodeRespone? result = JsonSerializer.Deserialize(Response, LicenseSourceGenerationContext.Default.EnvatoVerifyPurchaseCodeRespone);

        Assert.That(result?.Item?.Id, Is.EqualTo("17022701"));
        Assert.That(result?.Item?.Sales, Is.EqualTo("7"));
        Assert.That(result?.Item?.UpdatedAt, Is.EqualTo("2017-11-02T15:57:41+11:00"));
        Assert.That(result?.Amount, Is.EqualTo("19.84"));
        Assert.That(result?.SupportAmount, Is.EqualTo("7.16"));
        Assert.That(result?.SoldAt, Is.EqualTo("2016-09-07T10:54:28+10:00"));
    }

    [Test]
    public void PurchaseResponse_CanBeWrittenAndReadAgain()
    {
        EnvatoVerifyPurchaseCodeRespone result = JsonSerializer.Deserialize(Response, LicenseSourceGenerationContext.Default.EnvatoVerifyPurchaseCodeRespone)!;
        string json = JsonSerializer.Serialize(result, LicenseSourceGenerationContext.Default.EnvatoVerifyPurchaseCodeRespone);
        EnvatoVerifyPurchaseCodeRespone? copy = JsonSerializer.Deserialize(json, LicenseSourceGenerationContext.Default.EnvatoVerifyPurchaseCodeRespone);
        Assert.That(copy?.Item?.Id, Is.EqualTo("17022701"));
    }
}
