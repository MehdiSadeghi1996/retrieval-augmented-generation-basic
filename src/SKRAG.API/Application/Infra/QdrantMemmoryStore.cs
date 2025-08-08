using System.Collections.Immutable;
using Microsoft.SemanticKernel.Memory;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using System.Runtime.CompilerServices;
using Google.Protobuf.Collections;

namespace SKRAG.Services;

public class QdrantMemoryStore : IMemoryStore
{
    private readonly QdrantClient _client;

    public QdrantMemoryStore(QdrantClient client)
    {
        _client = client;
    }

    public async Task CreateCollectionAsync(string collectionName, CancellationToken cancellationToken = default)
    {
        var exists = await _client.CollectionExistsAsync(collectionName, cancellationToken);
        if (!exists)
        {
            await _client.CreateCollectionAsync(collectionName, new VectorParams()
            {
                Size = 1024,
                Distance = Distance.Cosine,
            }, cancellationToken: cancellationToken);
        }
    }

    public async IAsyncEnumerable<string> GetCollectionsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var collections = await _client.ListCollectionsAsync(cancellationToken);
        foreach (var collection in collections.AsEnumerable())
        {
            yield return collection;
        }
    }

    public async Task<bool> DoesCollectionExistAsync(string collectionName,
        CancellationToken cancellationToken = default)
    {
        return await _client.CollectionExistsAsync(collectionName, cancellationToken);
    }

    public async Task DeleteCollectionAsync(string collectionName, CancellationToken cancellationToken = default)
    {
        await _client.DeleteCollectionAsync(collectionName, cancellationToken: cancellationToken);
    }

    public async Task<string> UpsertAsync(string collectionName, MemoryRecord record,
        CancellationToken cancellationToken = default)
    {
        var pointId = record.Metadata.Id;
        var vector = record.Embedding.ToArray();

        var payload = new MapField<string, Value>()
        {
            ["text"] = record.Metadata.Text,
            ["description"] = record.Metadata.Description
        };

        await _client.UpsertAsync(collectionName, new[]
        {
            new PointStruct
            {
                Id = new PointId() { Uuid = pointId },
                Vectors = vector,
                Payload = { payload }
            },
        }, cancellationToken: cancellationToken);

        return pointId;
    }

    public async IAsyncEnumerable<string> UpsertBatchAsync(string collectionName, IEnumerable<MemoryRecord> records,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var points = records.Select(record => new PointStruct
        {
            Id = new PointId() { Uuid = record.Metadata.Id },
            Vectors = record.Embedding.ToArray(),
            Payload =
            {
                new MapField<string, Value>()
                {
                    ["text"] = record.Metadata.Text,
                    ["description"] = record.Metadata.Description
                }
            }
        }).ToArray();

        await _client.UpsertAsync(collectionName, points, cancellationToken: cancellationToken);

        foreach (var point in points)
        {
            yield return point.Id.Uuid;
        }
    }

    public async Task<MemoryRecord?> GetAsync(string collectionName, string key, bool withEmbedding = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _client.RetrieveAsync(
            collectionName: collectionName,
            ids: new List<PointId> { new PointId() { Uuid = key } },
            withPayload: true,
            withVectors: true,
            readConsistency: null,
            shardKeySelector: null,
            cancellationToken: cancellationToken
        );

        var point = result.FirstOrDefault();
        if (point == null) return null;

        var metadata = new MemoryRecordMetadata(
            isReference: false,
            id: point.Id.Uuid,
            text: point.Payload?["text"]?.ToString() ?? "",
            description: point.Payload?["description"]?.ToString() ?? "",
            externalSourceName: "",
            additionalMetadata: ""
        );

        return new MemoryRecord(metadata, ReadOnlyMemory<float>.Empty, key: point.Id.Uuid);
    }

    public async IAsyncEnumerable<MemoryRecord> GetBatchAsync(string collectionName, IEnumerable<string> keys,
        bool withEmbeddings = false, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var enumerable = keys.ToList();
        var keysList = enumerable.Select(x => new PointId()
        {
            Uuid = x
        }).ToList();

        var results = await _client.RetrieveAsync(
            collectionName: collectionName,
            ids: keysList,
            withPayload: true,
            withVectors: true,
            readConsistency: null,
            shardKeySelector: null,
            cancellationToken: cancellationToken
        );

        foreach (var point in results)
        {
            var metadata = new MemoryRecordMetadata(
                isReference: false,
                id: point.Id.Uuid,
                text: point.Payload?["text"]?.ToString() ?? "",
                description: point.Payload?["description"]?.ToString() ?? "",
                externalSourceName: "",
                additionalMetadata: ""
            );

            yield return new MemoryRecord(metadata, point.Vectors.Vector.Data.ToArray(),
                key: point.Id.Uuid);
        }
    }

    public async Task RemoveAsync(string collectionName, string key, CancellationToken cancellationToken = default)
    {
        await _client.DeleteAsync(collectionName, new PointId() { Uuid = key }, cancellationToken: cancellationToken);
    }

    public async Task RemoveBatchAsync(string collectionName, IEnumerable<string> keys,
        CancellationToken cancellationToken = default)
    {
        var enumerable = keys.ToList();
        var keysList = enumerable.Select(x => new PointId()
        {
            Uuid = x
        }).ToList();

        await _client.DeleteAsync(collectionName, keysList, cancellationToken: cancellationToken);
    }

    public async IAsyncEnumerable<(MemoryRecord, double)> GetNearestMatchesAsync(
        string collectionName,
        ReadOnlyMemory<float> embedding,
        int limit,
        double minRelevanceScore = 0,
        bool withEmbeddings = false,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var results = await _client.SearchAsync(
            collectionName: collectionName,
            vector: embedding,
            filter: null,
            searchParams: null,
            limit: (ulong)limit,
            offset: 0,
            payloadSelector: new WithPayloadSelector() { Enable = true },
            vectorsSelector: withEmbeddings
                ? new WithVectorsSelector() { Enable = true }
                : new WithVectorsSelector() { Enable = false },
            scoreThreshold: (float?)minRelevanceScore,
            vectorName: null,
            readConsistency: null,
            shardKeySelector: null,
            sparseIndices: null,
            timeout: null,
            cancellationToken: cancellationToken
        );

        foreach (var result in results)
        {
            var metadata = new MemoryRecordMetadata(
                isReference: false,
                id: result.Id.Uuid,
                text: result.Payload?["text"]?.ToString() ?? "",
                description: result.Payload?["description"]?.ToString() ?? "",
                externalSourceName: "",
                additionalMetadata: ""
            );

            var record = new MemoryRecord(
                metadata,
                result.Vectors?.Vector.Data.ToArray(),
                key: result.Id.Uuid
            );

            yield return (record, result.Score);
        }
    }


    public async Task<(MemoryRecord, double)?> GetNearestMatchAsync(
        string collectionName,
        ReadOnlyMemory<float> embedding,
        double minRelevanceScore = 0,
        bool withEmbedding = false,
        CancellationToken cancellationToken = default)
    {
        var results = await _client.SearchAsync(collectionName, embedding.ToArray(), null,
            cancellationToken: cancellationToken);

        var result = results.FirstOrDefault();
        if (result == null || result.Score < minRelevanceScore) return null;

        var metadata = new MemoryRecordMetadata(
            isReference: false,
            id: result.Id.Uuid,
            text: result.Payload?["text"]?.ToString() ?? "",
            description: result.Payload?["description"]?.ToString() ?? "",
            externalSourceName: "",
            additionalMetadata: ""
        );

        var record = new MemoryRecord(metadata, result.Vectors?.Vector.Data.ToArray(),
            key: result.Id.Uuid);
        return (record, result.Score);
    }
}