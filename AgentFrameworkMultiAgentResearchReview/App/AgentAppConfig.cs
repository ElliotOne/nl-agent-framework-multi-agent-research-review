using Microsoft.Extensions.Configuration;

namespace AgentFrameworkMultiAgentResearchReview.App;

public sealed class AgentAppConfig
{
    public string Provider { get; init; } = "azure-openai";
    public string BaseUrl { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public string ModelId { get; init; } = string.Empty;
    public int TopDocumentCount { get; init; } = 3;

    public static AgentAppConfig Load(IConfiguration configuration)
    {
        var section = configuration.GetSection("Agent");
        return new AgentAppConfig
        {
            Provider = section["Provider"] ?? "azure-openai",
            BaseUrl = section["BaseUrl"] ?? string.Empty,
            ApiKey = section["ApiKey"] ?? string.Empty,
            ModelId = section["ModelId"] ?? string.Empty,
            TopDocumentCount = TryParseInt(section["TopDocumentCount"], fallback: 3)
        };
    }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(BaseUrl))
        {
            throw new InvalidOperationException("Agent:BaseUrl is required.");
        }

        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            throw new InvalidOperationException("Agent:ApiKey is required.");
        }

        if (string.IsNullOrWhiteSpace(ModelId))
        {
            throw new InvalidOperationException("Agent:ModelId is required.");
        }

        if (TopDocumentCount <= 0)
        {
            throw new InvalidOperationException("Agent:TopDocumentCount must be greater than zero.");
        }
    }

    public Uri GetChatEndpoint()
    {
        if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out var inputUri))
        {
            throw new InvalidOperationException("Agent:BaseUrl must be a valid absolute URI.");
        }

        var host = inputUri.Host;
        if (host.EndsWith(".openai.azure.com", StringComparison.OrdinalIgnoreCase))
        {
            return EnsureOpenAiPath(inputUri);
        }

        if (host.EndsWith(".services.ai.azure.com", StringComparison.OrdinalIgnoreCase))
        {
            var resourceName = host[..host.IndexOf(".services.ai.azure.com", StringComparison.OrdinalIgnoreCase)];
            return new Uri($"https://{resourceName}.openai.azure.com/openai/v1/");
        }

        return EnsureOpenAiPath(inputUri);
    }

    private static Uri EnsureOpenAiPath(Uri uri)
    {
        var builder = new UriBuilder(uri)
        {
            Path = "/openai/v1/"
        };

        return builder.Uri;
    }

    private static int TryParseInt(string? value, int fallback)
    {
        return int.TryParse(value, out var parsed) ? parsed : fallback;
    }
}
