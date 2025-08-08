using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace SKRAG.Services;

public class OllamaEmbeddingService : IEmbeddingGenerator<string, Embedding<float>>
{
    private readonly IHttpClientFactory _clientFactory;

    public OllamaEmbeddingService(IHttpClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        return null;
    }


    public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(values);

        var client = _clientFactory.CreateClient("embed");
        var results = new List<Embedding<float>>();

        foreach (var text in values)
        {
            var request = new
            {
                model = "bge-m3:latest",
                prompt = $"query: {text}"
            };

            var response = await client.PostAsync(
                "http://192.168.236.132:11434/api/embeddings",
                new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"),
                cancellationToken
            );

            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var json = JsonDocument.Parse(body);
            var floatArray = json.RootElement
                .GetProperty("embedding")
                .EnumerateArray()
                .Select(x => x.GetSingle())
                .ToArray();

            results.Add(new Embedding<float>(floatArray));
        }

        return new GeneratedEmbeddings<Embedding<float>>(results);
    }


    public void Dispose()
    {
        //
    }
}