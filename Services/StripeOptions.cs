namespace foglalas.Services;

/// <summary>Stripe beállítások az appsettings.json "Stripe" szekciójából.</summary>
public class StripeOptions
{
    public string SecretKey { get; set; } = "";
    public string PublishableKey { get; set; } = "";
    public string WebhookSecret { get; set; } = "";

    /// <summary>A /stripe/connect-webhook végpont aláíró titka — ez egy KÜLÖN, „Connected
    /// accounts” típusú webhook a Dashboardon (account.updated eseményre).</summary>
    public string ConnectWebhookSecret { get; set; } = "";

    /// <summary>A Dashboardon kézzel felvett termék azonosítója (üresen a szinkron hoz létre egyet).</summary>
    public string ProductId { get; set; } = "";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(SecretKey);
}
