using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Memory;

namespace SKRAG.Application;

public class PromptService(Kernel kernel) : IPromptService
{
    public async Task<string> ProcessRagPromptAsync(string userPrompt,
        CancellationToken cancellationToken)
    {
        var relevantChunks = await RetrieveRelevantChunksAsync(Information.Appname, userPrompt);

        var context = string.Join("\n", relevantChunks.Select(r => r.Metadata.Text));

        var fullPrompt = "You are a helpful assistant. " +
                         "Use ONLY the context below to answer the user's question. " +
                         "If the answer is not found in the context, say \"I don't know.\" " +
                         $"Context: {context} User: {userPrompt} Answer:";

        var func = kernel.CreateFunctionFromPrompt(fullPrompt);

        var result = await kernel.InvokeAsync(func, cancellationToken: cancellationToken);

        return result.GetValue<string>() ?? string.Empty;
    }

    public async Task AddToMemoryAsync(string text,CancellationToken cancellationToken)
    {
        var memoryStore = kernel.GetRequiredService<IMemoryStore>();
        
        var embeddingService = kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();

        var embedding = await embeddingService.GenerateAsync(text, cancellationToken: cancellationToken);

        var record =
            new MemoryRecord(
                new MemoryRecordMetadata(false, Guid.NewGuid().ToString(), text, "", "", ""),
                embedding.Vector,
                string.Empty
            );

        await memoryStore.UpsertAsync(Information.Appname, record, cancellationToken);
    }

    private async Task<IList<MemoryQueryResult>> RetrieveRelevantChunksAsync(string collectionName, string query,
        int topK = 3)
    {
        var memoryStore = kernel.GetRequiredService<IMemoryStore>();
        var embeddingService = kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();

        var queryEmbedding = await embeddingService.GenerateAsync(query);

        var results = memoryStore.GetNearestMatchesAsync(
            collectionName: collectionName,
            embedding: queryEmbedding.Vector,
            limit: topK,
            minRelevanceScore: 0.7
        );

        return await results
            .Select(r => MemoryQueryResult.FromMemoryRecord(r.Item1, r.Item2)).ToListAsync();
    }
}