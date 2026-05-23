namespace Reservas.Infrastructure.Options;

public class WompiOptions
{
    public const string SectionName = "Wompi";

    public bool Enabled { get; set; }
    public bool UseSandbox { get; set; } = true;
    public string PublicKey { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;
    public string EventsSecret { get; set; } = string.Empty;
}
