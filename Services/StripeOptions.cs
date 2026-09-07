namespace foglalas.Services;

/// <summary>Stripe beállítások az appsettings.json "Stripe" szekciójából.</summary>
public class StripeOptions
{
    public string SecretKey { get; set; } = "";
    public string PublishableKey { get; set; } = "";
    public string WebhookSecret { get; set; } = "";

    /// <summary>A Dashboardon kézzel felvett termék azonosítója (üresen a szinkron hoz létre egyet).</summary>
    public string ProductId { get; set; } = "";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(SecretKey);
}
