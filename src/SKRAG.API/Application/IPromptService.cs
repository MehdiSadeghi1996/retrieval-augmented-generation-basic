namespace SKRAG.Application;

public interface IPromptService
{
    Task<string> ProcessRagPromptAsync(string userPrompt,
        CancellationToken cancellationToken);

    Task AddToMemoryAsync(string text, CancellationToken cancellationToken);
}