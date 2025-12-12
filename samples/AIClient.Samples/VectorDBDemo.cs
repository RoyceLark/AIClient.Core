using AIClient.Abstractions.VectorDB;
using AIClient.Core.RAG;
using AIClient.DependencyInjection;
using AIClient.Providers.OpenAI;
using Microsoft.Extensions.DependencyInjection;

namespace AIClient.Samples;

/// <summary>
/// Complete Vector Database demo
/// </summary>
public class VectorDBDemo
{
    public static async Task RunAsync()
    {
        Console.WriteLine("=== Vector Database Demo ===\n");

        var services = new ServiceCollection();

        services.AddAIClient(options =>
        {
            options.AddOpenAIProvider(new OpenAIConfig
            {
                ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "your-key"
            });

            options.UseVectorDatabase(new VectorDBConfig
            {
                Provider = VectorDBProvider.InMemory,
                Dimension = 1536
            });
        });

        var sp = services.BuildServiceProvider();

        // Demo 1: Basic CRUD
        await Demo1_BasicCRUD(sp);

        // Demo 2: Semantic Search
        await Demo2_SemanticSearch(sp);

        // Demo 3: Metadata Filtering
        await Demo3_MetadataFiltering(sp);

        // Demo 4: Document Chunking
        await Demo4_DocumentChunking(sp);
    }

    private static async Task Demo1_BasicCRUD(IServiceProvider sp)
    {
        Console.WriteLine("📝 Demo 1: Basic CRUD Operations\n");

        var vectorDB = sp.GetRequiredService<IVectorDatabase>();
        var embeddingGen = sp.GetRequiredService<IEmbeddingGenerator>();

        // Create
        var text = "Machine learning is a subset of AI";
        var embedding = await embeddingGen.GenerateEmbeddingAsync(text);

        var docId = await vectorDB.UpsertAsync(new VectorDocument
        {
            Content = text,
            Vector = embedding,
            Metadata = new Dictionary<string, object>
            {
                ["category"] = "AI",
                ["author"] = "Demo"
            }
        });

        Console.WriteLine($"Created document: {docId}");

        // Read
        var doc = await vectorDB.GetAsync(docId);
        Console.WriteLine($"Retrieved: {doc?.Content}");

        // Delete
        var deleted = await vectorDB.DeleteAsync(docId);
        Console.WriteLine($"Deleted: {deleted}");
        Console.WriteLine();
    }

    private static async Task Demo2_SemanticSearch(IServiceProvider sp)
    {
        Console.WriteLine("🔍 Demo 2: Semantic Search\n");

        var vectorDB = sp.GetRequiredService<IVectorDatabase>();
        var embeddingGen = sp.GetRequiredService<IEmbeddingGenerator>();

        // Index knowledge base
        var documents = new[]
        {
            "Python is a high-level programming language",
            "JavaScript is used for web development",
            "Machine learning models learn from data",
            "Deep learning uses neural networks",
            "React is a JavaScript library for building UIs"
        };

        Console.WriteLine("Indexing documents...");
        foreach (var doc in documents)
        {
            var embedding = await embeddingGen.GenerateEmbeddingAsync(doc);
            await vectorDB.UpsertAsync(new VectorDocument
            {
                Content = doc,
                Vector = embedding
            });
        }

        // Search
        var query = "What is used for creating websites?";
        Console.WriteLine($"\nQuery: {query}\n");

        var results = await vectorDB.SearchAsync(new VectorSearchRequest
        {
            QueryText = query,
            TopK = 3
        });

        Console.WriteLine("Results:");
        foreach (var result in results.Results)
        {
            Console.WriteLine($"  Score: {result.Score:F4} - {result.Document.Content}");
        }
        Console.WriteLine();
    }

    private static async Task Demo3_MetadataFiltering(IServiceProvider sp)
    {
        Console.WriteLine("🏷️ Demo 3: Metadata Filtering\n");

        var vectorDB = sp.GetRequiredService<IVectorDatabase>();
        var embeddingGen = sp.GetRequiredService<IEmbeddingGenerator>();

        // Index with categories
        var documents = new[]
        {
            ("Python basics", "beginner"),
            ("Advanced Python patterns", "advanced"),
            ("JavaScript fundamentals", "beginner"),
            ("React advanced concepts", "advanced")
        };

        foreach (var (text, level) in documents)
        {
            var embedding = await embeddingGen.GenerateEmbeddingAsync(text);
            await vectorDB.UpsertAsync(new VectorDocument
            {
                Content = text,
                Vector = embedding,
                Metadata = new Dictionary<string, object>
                {
                    ["level"] = level
                }
            });
        }

        // Search with filter
        var query = "programming";
        var results = await vectorDB.SearchAsync(new VectorSearchRequest
        {
            QueryText = query,
            TopK = 5,
            MetadataFilter = new Dictionary<string, object>
            {
                ["level"] = "beginner"
            }
        });

        Console.WriteLine($"Query: {query} (filtered by level=beginner)\n");
        Console.WriteLine("Results:");
        foreach (var result in results.Results)
        {
            Console.WriteLine($"  {result.Document.Content}");
        }
        Console.WriteLine();
    }

    private static async Task Demo4_DocumentChunking(IServiceProvider sp)
    {
        Console.WriteLine("📄 Demo 4: Document Chunking\n");

        var vectorDB = sp.GetRequiredService<IVectorDatabase>();
        var embeddingGen = sp.GetRequiredService<IEmbeddingGenerator>();

        var chunker = new DocumentChunker(chunkSize: 100, chunkOverlap: 20);

        var longDocument = @"
            Machine learning is a subset of artificial intelligence that focuses on building 
            systems that learn from data. Deep learning is a specific approach to machine learning 
            that uses neural networks with multiple layers. These networks can automatically learn 
            hierarchical representations of data. Natural language processing is another important 
            area that helps computers understand and generate human language.
        ";

        var chunks = chunker.ChunkDocument(longDocument, new Dictionary<string, object>
        {
            ["source"] = "AI textbook"
        });

        Console.WriteLine($"Document split into {chunks.Count} chunks");

        // Index chunks
        foreach (var chunk in chunks)
        {
            var embedding = await embeddingGen.GenerateEmbeddingAsync(chunk.Content);
            chunk.Vector = embedding;
            await vectorDB.UpsertAsync(chunk);
        }

        // Search
        var query = "What is deep learning?";
        var results = await vectorDB.SearchAsync(new VectorSearchRequest
        {
            QueryText = query,
            TopK = 2
        });

        Console.WriteLine($"\nQuery: {query}\n");
        Console.WriteLine("Relevant chunks:");
        foreach (var result in results.Results)
        {
            var chunkIndex = result.Document.Metadata["chunk_index"];
            Console.WriteLine($"  Chunk {chunkIndex}: {result.Document.Content.Trim()}");
        }
        Console.WriteLine();
    }
}