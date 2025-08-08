using System.Text;
using System.Text.Json;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace SKRAG.Services;

public class OllamaChatCompletionService : IChatCompletionService
{
    public IReadOnlyDictionary<string, object?> Attributes { get; } = new Dictionary<string, object?>();
    private readonly IHttpClientFactory _clientFactory;

    public OllamaChatCompletionService(IHttpClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public async Task<IReadOnlyList<ChatMessageContent>> GetChatMessageContentsAsync(
        ChatHistory chatHistory,
        PromptExecutionSettings? executionSettings = null,
        Kernel? kernel = null,
        CancellationToken cancellationToken = default)
    {
        var prompt = string.Join("\n", chatHistory.Select(m => $"{m.Role}: {m.Content}")) + "\nassistant:";

        var request = new
        {
            model = "gemma3:latest",
            prompt = prompt,
            stream = false
        };

        var client = _clientFactory.CreateClient("ollama");

        var response = await client.PostAsync(
            "http://192.168.236.132:11434/api/generate",
            new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"),
            cancellationToken
        );

        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var json = JsonDocument.Parse(body);

        var completion = json.RootElement.GetProperty("response").GetString();

        var message = new ChatMessageContent(AuthorRole.Assistant, completion ?? string.Empty);
        return new List<ChatMessageContent> { message };
    }


    public IAsyncEnumerable<StreamingChatMessageContent> GetStreamingChatMessageContentsAsync(ChatHistory chatHistory,
        PromptExecutionSettings? executionSettings = null, Kernel? kernel = null,
        CancellationToken cancellationToken = new CancellationToken())
    {
        throw new NotImplementedException();
    }
}