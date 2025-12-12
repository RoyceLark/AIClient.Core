using AIClient.Abstractions;
using AIClient.Abstractions.LangChain;
using AIClient.DependencyInjection;
using AIClient.Providers.OpenAI;
using Microsoft.Extensions.DependencyInjection;

namespace AIClient.Samples;

/// <summary>
/// Complete LangChain integration demo
/// </summary>
public class LangChainDemo
{
    public static async Task RunAsync()
    {
        Console.WriteLine("=== LangChain Integration Demo ===\n");

        var services = new ServiceCollection();

        services.AddAIClient(options =>
        {
            options.AddOpenAIProvider(new OpenAIConfig
            {
                ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "your-key"
            });

            options.UseLangChain();
        });

        var sp = services.BuildServiceProvider();

        // Demo 1: Sequential Chain
        await Demo1_SequentialChain(sp);

        // Demo 2: LLM Chain with Templates
        await Demo2_LLMChainWithTemplates(sp);

        // Demo 3: Conditional Chain
        await Demo3_ConditionalChain(sp);

        // Demo 4: Chain with Memory
        await Demo4_ChainWithMemory(sp);
    }

    private static async Task Demo1_SequentialChain(IServiceProvider sp)
    {
        Console.WriteLine("📝 Demo 1: Sequential Chain\n");

        var chainBuilder = sp.GetRequiredService<IChainBuilder>();

        var chain = chainBuilder
            .AddLLMStep("summarize", "Summarize this in one sentence: {input}", "gpt-4o")
            .AddLLMStep("translate", "Translate to Spanish: {input}", "gpt-4o")
            .AddLLMStep("sentiment", "What is the sentiment (positive/negative/neutral)? {input}", "gpt-4o")
            .Build();

        var result = await chain.RunAsync(new ChainInput
        {
            Variables = new Dictionary<string, object>
            {
                ["input"] = "Artificial intelligence is revolutionizing healthcare by improving diagnostics and personalized treatment."
            }
        });

        Console.WriteLine($"Final Output: {result.FinalOutput}");
        Console.WriteLine($"Execution Time: {result.ExecutionTime.TotalMilliseconds}ms");
        Console.WriteLine($"Steps Executed: {result.IntermediateSteps.Count}");
        Console.WriteLine();
    }

    private static async Task Demo2_LLMChainWithTemplates(IServiceProvider sp)
    {
        Console.WriteLine("🎨 Demo 2: LLM Chain with Templates\n");

        var llmChain = sp.GetRequiredService<ILLMChain>()
            .WithPromptTemplate(@"You are an expert teacher. Explain {topic} to a {level} student in {style} style.")
            .WithModel("gpt-4o");

        var result = await llmChain.RunAsync(new ChainInput
        {
            Variables = new Dictionary<string, object>
            {
                ["topic"] = "quantum computing",
                ["level"] = "high school",
                ["style"] = "simple and engaging"
            }
        });

        Console.WriteLine($"Explanation:\n{result.FinalOutput}");
        Console.WriteLine();
    }

    private static async Task Demo3_ConditionalChain(IServiceProvider sp)
    {
        Console.WriteLine("🔀 Demo 3: Conditional Chain\n");

        var chainBuilder = sp.GetRequiredService<IChainBuilder>();

        // Create two different chains
        var technicalChain = chainBuilder
            .AddLLMStep("technical", "Provide a technical explanation: {input}", "gpt-4o")
            .Build();

        var simpleChain = chainBuilder
            .AddLLMStep("simple", "Provide a simple explanation for beginners: {input}", "gpt-4o")
            .Build();

        // Main chain with conditional routing
        var mainChain = chainBuilder
            .AddConditionalStep(
                "route",
                input => input.Contains("technical"),
                technicalChain,
                simpleChain)
            .Build();

        var result1 = await mainChain.RunAsync(new ChainInput
        {
            Variables = new Dictionary<string, object>(),
            PreviousOutput = "Explain technical machine learning"
        });

        Console.WriteLine($"Technical Route: {result1.FinalOutput.Substring(0, 100)}...");

        var result2 = await mainChain.RunAsync(new ChainInput
        {
            Variables = new Dictionary<string, object>(),
            PreviousOutput = "Explain machine learning"
        });

        Console.WriteLine($"Simple Route: {result2.FinalOutput.Substring(0, 100)}...");
        Console.WriteLine();
    }

    private static async Task Demo4_ChainWithMemory(IServiceProvider sp)
    {
        Console.WriteLine("🧠 Demo 4: Chain with Memory\n");

        var memory = sp.GetRequiredService<IChainMemory>();
        var chainBuilder = sp.GetRequiredService<IChainBuilder>();

        var chain = chainBuilder
            .WithMemory(memory)
            .AddLLMStep("chat", "Based on our conversation history, respond to: {input}", "gpt-4o")
            .Build();

        // First interaction
        var result1 = await chain.RunAsync(new ChainInput
        {
            Variables = new Dictionary<string, object>
            {
                ["input"] = "My name is Alice"
            }
        });

        await memory.SaveContextAsync("user_name", "Alice");

        Console.WriteLine($"Response 1: {result1.FinalOutput}");

        // Second interaction (should remember name)
        var result2 = await chain.RunAsync(new ChainInput
        {
            Variables = new Dictionary<string, object>
            {
                ["input"] = "What's my name?"
            }
        });

        Console.WriteLine($"Response 2: {result2.FinalOutput}");
        Console.WriteLine();
    }
}