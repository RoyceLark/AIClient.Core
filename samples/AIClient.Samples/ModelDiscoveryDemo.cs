using AIClient.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace AIClient.Samples;

public static class ModelDiscoveryDemo
{
    public static async Task RunAsync(IServiceProvider sp)
    {
        Console.WriteLine("=== Dynamic Model Discovery Demo ===\n");

        var discovery = sp.GetRequiredService<IModelDiscovery>();

        // Demo 1: List all OpenAI models
        await ListOpenAIModels(discovery);

        // Demo 2: Get specific model info
        await GetModelInfo(discovery);

        // Demo 3: Find models by capability
        await FindModelsByCapability(discovery);

        // Demo 4: Compare model pricing
        await CompareModelPricing(discovery);

        // Demo 5: Check model limits
        await CheckModelLimits(discovery);

        // Demo 6: Find cheapest model with capability
        await FindCheapestModel(discovery);
    }

    private static async Task ListOpenAIModels(IModelDiscovery discovery)
    {
        Console.WriteLine("📋 Demo 1: List All OpenAI Models\n");

        var models = await discovery.GetAvailableModelsAsync("openai");
        
        Console.WriteLine($"Found {models.Count} OpenAI models:\n");
        
        foreach (var model in models.OrderBy(m => m.Id))
        {
            Console.WriteLine($"  • {model.Id}");
            Console.WriteLine($"    Name: {model.Name}");
            Console.WriteLine($"    Owner: {model.OwnedBy}");
            
            if (model.Pricing != null)
            {
                Console.WriteLine($"    Pricing: ${model.Pricing.PromptPricePer1K}/1K prompt, ${model.Pricing.CompletionPricePer1K}/1K completion");
            }
            
            Console.WriteLine($"    Capabilities: Chat={model.Capabilities.Chat}, Vision={model.Capabilities.Vision}, Functions={model.Capabilities.FunctionCalling}");
            Console.WriteLine();
        }
    }

    private static async Task GetModelInfo(IModelDiscovery discovery)
    {
        Console.WriteLine("🔍 Demo 2: Get Specific Model Info\n");

        var model = await discovery.GetModelInfoAsync("openai", "gpt-4o");
        
        if (model != null)
        {
            Console.WriteLine($"Model: {model.Id}");
            Console.WriteLine($"Provider: {model.Provider}");
            Console.WriteLine($"Name: {model.Name}");
            Console.WriteLine($"\nCapabilities:");
            Console.WriteLine($"  Chat: {model.Capabilities.Chat}");
            Console.WriteLine($"  Vision: {model.Capabilities.Vision}");
            Console.WriteLine($"  Audio: {model.Capabilities.Audio}");
            Console.WriteLine($"  Function Calling: {model.Capabilities.FunctionCalling}");
            Console.WriteLine($"  JSON Mode: {model.Capabilities.JsonMode}");
            Console.WriteLine($"  Streaming: {model.Capabilities.Streaming}");
            
            if (model.Pricing != null)
            {
                Console.WriteLine($"\nPricing:");
                Console.WriteLine($"  Prompt: ${model.Pricing.PromptPricePer1K} per 1K tokens");
                Console.WriteLine($"  Completion: ${model.Pricing.CompletionPricePer1K} per 1K tokens");
            }
            
            Console.WriteLine($"\nLimits:");
            Console.WriteLine($"  Max Tokens: {model.Limits.MaxTokens:N0}");
            Console.WriteLine($"  Max Output: {model.Limits.MaxOutputTokens:N0}");
            
            Console.WriteLine();
        }
    }

    private static async Task FindModelsByCapability(IModelDiscovery discovery)
    {
        Console.WriteLine("🎯 Demo 3: Find Models by Capability\n");

        // Find all vision-capable models
        var allModels = new List<ModelInfo>();
        allModels.AddRange(await discovery.GetAvailableModelsAsync("openai"));
        allModels.AddRange(await discovery.GetAvailableModelsAsync("anthropic"));
        allModels.AddRange(await discovery.GetAvailableModelsAsync("gemini"));

        var visionModels = allModels.Where(m => m.Capabilities.Vision).ToList();
        
        Console.WriteLine($"Found {visionModels.Count} models with vision capability:\n");
        
        foreach (var model in visionModels)
        {
            Console.WriteLine($"  • {model.Provider}/{model.Id}");
            if (model.Pricing != null)
            {
                var avgPrice = (model.Pricing.PromptPricePer1K + model.Pricing.CompletionPricePer1K) / 2;
                Console.WriteLine($"    Avg Price: ${avgPrice:F4} per 1K tokens");
            }
        }
        
        Console.WriteLine();
    }

    private static async Task CompareModelPricing(IModelDiscovery discovery)
    {
        Console.WriteLine("💰 Demo 4: Compare Model Pricing\n");

        var allModels = new List<ModelInfo>();
        allModels.AddRange(await discovery.GetAvailableModelsAsync("openai"));
        allModels.AddRange(await discovery.GetAvailableModelsAsync("anthropic"));
        allModels.AddRange(await discovery.GetAvailableModelsAsync("gemini"));

        var modelsWithPricing = allModels
            .Where(m => m.Pricing != null && m.Capabilities.Chat)
            .OrderBy(m => m.Pricing!.PromptPricePer1K)
            .ToList();

        Console.WriteLine("Models sorted by prompt price (cheapest first):\n");
        Console.WriteLine($"{"Model",-40} {"Provider",-12} {"Prompt/1K",-12} {"Completion/1K",-15}");
        Console.WriteLine(new string('-', 80));
        
        foreach (var model in modelsWithPricing.Take(10))
        {
            Console.WriteLine($"{model.Id,-40} {model.Provider,-12} ${model.Pricing!.PromptPricePer1K,-11:F6} ${model.Pricing.CompletionPricePer1K,-14:F6}");
        }
        
        Console.WriteLine();
    }

    private static async Task CheckModelLimits(IModelDiscovery discovery)
    {
        Console.WriteLine("📏 Demo 5: Check Model Limits\n");

        var allModels = new List<ModelInfo>();
        allModels.AddRange(await discovery.GetAvailableModelsAsync("openai"));
        allModels.AddRange(await discovery.GetAvailableModelsAsync("anthropic"));
        allModels.AddRange(await discovery.GetAvailableModelsAsync("gemini"));

        var sortedByContext = allModels
            .Where(m => m.Limits.MaxTokens > 0)
            .OrderByDescending(m => m.Limits.MaxTokens)
            .Take(10)
            .ToList();

        Console.WriteLine("Models with largest context windows:\n");
        Console.WriteLine($"{"Model",-40} {"Provider",-12} {"Max Tokens",-15}");
        Console.WriteLine(new string('-', 70));
        
        foreach (var model in sortedByContext)
        {
            Console.WriteLine($"{model.Id,-40} {model.Provider,-12} {model.Limits.MaxTokens,-15:N0}");
        }
        
        Console.WriteLine();
    }

    private static async Task FindCheapestModel(IModelDiscovery discovery)
    {
        Console.WriteLine("💡 Demo 6: Find Cheapest Model with Vision\n");

        var allModels = new List<ModelInfo>();
        allModels.AddRange(await discovery.GetAvailableModelsAsync("openai"));
        allModels.AddRange(await discovery.GetAvailableModelsAsync("anthropic"));
        allModels.AddRange(await discovery.GetAvailableModelsAsync("gemini"));

        var cheapestVision = allModels
            .Where(m => m.Capabilities.Vision && m.Pricing != null)
            .OrderBy(m => m.Pricing!.PromptPricePer1K + m.Pricing.CompletionPricePer1K)
            .FirstOrDefault();

        if (cheapestVision != null)
        {
            Console.WriteLine($"Cheapest vision-capable model: {cheapestVision.Provider}/{cheapestVision.Id}");
            Console.WriteLine($"  Prompt: ${cheapestVision.Pricing!.PromptPricePer1K:F6} per 1K tokens");
            Console.WriteLine($"  Completion: ${cheapestVision.Pricing.CompletionPricePer1K:F6} per 1K tokens");
            Console.WriteLine($"  Total: ${(cheapestVision.Pricing.PromptPricePer1K + cheapestVision.Pricing.CompletionPricePer1K):F6} per 1K tokens");
            Console.WriteLine($"  Max Context: {cheapestVision.Limits.MaxTokens:N0} tokens");
        }
        
        Console.WriteLine();
    }

    public static async Task ShowProviderSummary(IModelDiscovery discovery)
    {
        Console.WriteLine("\n=== Provider Model Summary ===\n");

        var providers = new[] { "openai", "anthropic", "gemini" };

        foreach (var provider in providers)
        {
            var models = await discovery.GetAvailableModelsAsync(provider);
            
            Console.WriteLine($"{provider.ToUpper()}:");
            Console.WriteLine($"  Total Models: {models.Count}");
            Console.WriteLine($"  Vision Models: {models.Count(m => m.Capabilities.Vision)}");
            Console.WriteLine($"  Audio Models: {models.Count(m => m.Capabilities.Audio)}");
            Console.WriteLine($"  Function Calling: {models.Count(m => m.Capabilities.FunctionCalling)}");
            
            if (models.Any(m => m.Pricing != null))
            {
                var avgPrompt = models.Where(m => m.Pricing != null).Average(m => m.Pricing!.PromptPricePer1K);
                var avgCompletion = models.Where(m => m.Pricing != null).Average(m => m.Pricing!.CompletionPricePer1K);
                Console.WriteLine($"  Avg Prompt Price: ${avgPrompt:F6}/1K");
                Console.WriteLine($"  Avg Completion Price: ${avgCompletion:F6}/1K");
            }
            
            Console.WriteLine();
        }
    }
}
