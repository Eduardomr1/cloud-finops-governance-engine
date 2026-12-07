namespace FinOpsCore.Domain.Enums;

public enum CloudProvider
{
    Aws = 1,
    Azure = 2,
    Gcp = 3
}

public static class CloudProviderExtensions
{
    public static string ToCanonicalName(this CloudProvider provider) => provider switch
    {
        CloudProvider.Aws => "AWS",
        CloudProvider.Azure => "Azure",
        CloudProvider.Gcp => "GCP",
        _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported cloud provider.")
    };

    public static bool TryParseCanonical(string? value, out CloudProvider provider)
    {
        if (string.Equals(value, "AWS", StringComparison.OrdinalIgnoreCase))
        {
            provider = CloudProvider.Aws;
            return true;
        }
        if (string.Equals(value, "Azure", StringComparison.OrdinalIgnoreCase))
        {
            provider = CloudProvider.Azure;
            return true;
        }
        if (string.Equals(value, "GCP", StringComparison.OrdinalIgnoreCase))
        {
            provider = CloudProvider.Gcp;
            return true;
        }

        provider = default;
        return false;
    }
}
