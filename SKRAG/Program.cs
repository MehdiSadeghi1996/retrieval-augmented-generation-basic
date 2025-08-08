using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Qdrant.Client;
using SKRAG.Services;
using Microsoft.SemanticKernel.Memory;
using SKRAG.Application;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        }
    );
builder.Configuration
    .AddJsonFile($"appsettings.json", true, false)
    .AddEnvironmentVariables();

/*
builder.Services.AddSingleton<QdrantClient>(sp => new QdrantClient(host: "192.168.236.132", port: 6334, https: false));
*/


builder.Services.AddSingleton<Kernel>(sp =>
{
    var kernelBuilder = Kernel.CreateBuilder();

    kernelBuilder.Services.AddHttpClient("ollama", c => { c.BaseAddress = new Uri("http://192.168.236.132:11434/"); });
    kernelBuilder.Services.AddHttpClient("embed", c => { c.BaseAddress = new Uri("http://192.168.236.132:11434/"); });
    kernelBuilder.Services.AddSingleton<IChatCompletionService, OllamaChatCompletionService>();
    kernelBuilder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>, OllamaEmbeddingService>();

    kernelBuilder.Services.AddSingleton<QdrantClient>(serviceProvider =>
        new QdrantClient(host: "192.168.236.132", port: 6334, https: false));
    /*kernelBuilder.Services
        .AddQdrantVectorStore(host: "192.168.236.132", port: 6334, https: false);*/

    kernelBuilder.Services.AddSingleton<IMemoryStore, QdrantMemoryStore>();
    return kernelBuilder
        .Build();
});

builder.Services.AddSingleton<IPromptService, PromptService>();

var app = builder.Build();

app.Services.GetRequiredService<Kernel>().Services.GetRequiredService<IMemoryStore>()
    .CreateCollectionAsync(Information.Appname);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();