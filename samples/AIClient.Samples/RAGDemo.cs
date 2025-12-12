using AIClient.Abstractions.RAG;
using AIClient.DependencyInjection;
using AIClient.Providers.OpenAI;
using Microsoft.Extensions.DependencyInjection;

namespace AIClient.Samples;

/// <summary>
/// Complete RAG (Retrieval-Augmented Generation) demo
/// </summary>
public class RAGDemo
{
    public static async Task RunAsync()
    {
        Console.WriteLine("=== RAG (Retrieval-Augmented Generation) Demo ===\n");

        var services = new ServiceCollection();

        services.AddAIClient(options =>
        {
            options.AddOpenAIProvider(new OpenAIConfig
            {
                ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "your-key"
            });

            options.UseRAG(new RAGConfig
            {
                ChunkSize = 500,
                ChunkOverlap = 100,
                TopK = 3,
                DefaultModel = "gpt-4o"
            });
        });

        var sp = services.BuildServiceProvider();

        // Demo 1: Basic RAG
        await Demo1_BasicRAG(sp);

        // Demo 2: Multi-Document RAG
        await Demo2_MultiDocumentRAG(sp);

        // Demo 3: RAG with Citations
        await Demo3_RAGWithCitations(sp);

        // Demo 4: Conversational RAG
        await Demo4_ConversationalRAG(sp);
    }

    private static async Task Demo1_BasicRAG(IServiceProvider sp)
    {
        Console.WriteLine("📚 Demo 1: Basic RAG\n");

        var ragEngine = sp.GetRequiredService<IRAGEngine>();

        // Index knowledge
        var knowledge = @"
            Python is a high-level, interpreted programming language known for its simplicity 
            and readability. It was created by Guido van Rossum and first released in 1991. 
            Python supports multiple programming paradigms including procedural, object-oriented, 
            and functional programming. It has a large standard library and an extensive ecosystem 
            of third-party packages.
        ";

        await ragEngine.IndexDocumentAsync(knowledge, new Dictionary<string, object>
        {
            ["source"] = "Python Documentation"
        });

        // Query
        var response = await ragEngine.QueryAsync(new RAGRequest
        {
            Query = "Who created Python and when?",
            Model = "gpt-4o"
        });

        Console.WriteLine($"Question: Who created Python and when?\n");
        Console.WriteLine($"Answer: {response.Answer}\n");
        Console.WriteLine($"Retrieval Time: {response.RetrievalTime.TotalMilliseconds}ms");
        Console.WriteLine($"Generation Time: {response.GenerationTime.TotalMilliseconds}ms");
        Console.WriteLine();
    }

    private static async Task Demo2_MultiDocumentRAG(IServiceProvider sp)
    {
        Console.WriteLine("📖 Demo 2: Multi-Document RAG\n");

        var ragEngine = sp.GetRequiredService<IRAGEngine>();

        // Index multiple documents
        var documents = new[]
        {
            @"Machine learning is a method of data analysis that automates analytical model building. 
              It uses algorithms that iteratively learn from data, allowing computers to find hidden 
              insights without being explicitly programmed.",

            @"Deep learning is a subset of machine learning based on artificial neural networks. 
              The learning process is deep because the structure of ANNs consists of multiple input, 
              output, and hidden layers.",

            @"Natural language processing (NLP) is a branch of AI that helps computers understand, 
              interpret, and manipulate human language. NLP draws from many disciplines including 
              computer science and computational linguistics."
        };

        foreach (var doc in documents)
        {
            await ragEngine.IndexDocumentAsync(doc, new Dictionary<string, object>
            {
                ["category"] = "AI Concepts"
            });
        }

        // Query across all documents
        var response = await ragEngine.QueryAsync(new RAGRequest
        {
            Query = "Compare machine learning and deep learning",
            TopK = 2,
            IncludeSources = true
        });

        Console.WriteLine($"Question: Compare machine learning and deep learning\n");
        Console.WriteLine($"Answer:\n{response.Answer}\n");
        Console.WriteLine($"Sources Used: {response.Sources.Count}");
        Console.WriteLine();
    }

    private static async Task Demo3_RAGWithCitations(IServiceProvider sp)
    {
        Console.WriteLine("📝 Demo 3: RAG with Citations\n");

        var ragEngine = sp.GetRequiredService<IRAGEngine>();

        // Index with sources
        var documents = new Dictionary<string, string>
        {
            ["Wikipedia"] = "Quantum computing uses quantum-mechanical phenomena such as superposition and entanglement.",
            ["IBM Research"] = "Quantum computers can solve certain computational problems exponentially faster than classical computers.",
            ["Nature Journal"] = "Quantum supremacy was achieved when a quantum computer solved a specific problem faster than the best classical computer."
        };

        foreach (var (source, content) in documents)
        {
            await ragEngine.IndexDocumentAsync(content, new Dictionary<string, object>
            {
                ["source"] = source,
                ["type"] = "reference"
            });
        }

        // Query with citations
        var response = await ragEngine.QueryAsync(new RAGRequest
        {
            Query = "What is quantum computing and why is it important?",
            TopK = 3,
            IncludeSources = true,
            SystemPrompt = "Answer the question and cite your sources using [Source: X] format."
        });

        Console.WriteLine($"Question: What is quantum computing and why is it important?\n");
        Console.WriteLine($"Answer:\n{response.Answer}\n");

        Console.WriteLine("Sources:");
        foreach (var source in response.Sources)
        {
            var sourceName = source.Metadata.ContainsKey("source") ? source.Metadata["source"] : "Unknown";
            Console.WriteLine($"  [{sourceName}] (Relevance: {source.RelevanceScore:F2})");
            Console.WriteLine($"  {source.Content.Substring(0, Math.Min(100, source.Content.Length))}...\n");
        }
    }

    private static async Task Demo4_ConversationalRAG(IServiceProvider sp)
    {
        Console.WriteLine("💬 Demo 4: Conversational RAG\n");

        var ragEngine = sp.GetRequiredService<IRAGEngine>();

        // Index company policies
        var policies = @"
            Company Working Hours: Employees are expected to work from 9 AM to 5 PM, Monday through Friday.
            Remote Work Policy: Employees can work remotely up to 3 days per week with manager approval.
            Vacation Policy: All full-time employees receive 15 days of paid vacation per year.
            Sick Leave: Employees are entitled to 10 days of paid sick leave annually.
        ";

        await ragEngine.IndexDocumentAsync(policies, new Dictionary<string, object>
        {
            ["category"] = "HR Policies"
        });

        // Simulate conversation
        var questions = new[]
        {
            "What are the working hours?",
            "How many vacation days do I get?",
            "Can I work from home?"
        };

        foreach (var question in questions)
        {
            var response = await ragEngine.QueryAsync(new RAGRequest
            {
                Query = question,
                TopK = 2,
                IncludeSources = false
            });

            Console.WriteLine($"Q: {question}");
            Console.WriteLine($"A: {response.Answer}\n");
        }
    }
}