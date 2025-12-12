using AIClient.Abstractions;
using AIClient.Core.Pricing;
using Microsoft.Extensions.DependencyInjection;

namespace AIClient.Samples;

public static class DynamicFeaturesDemo
{
    public static async Task RunAsync(IServiceProvider sp)
    {
        Console.WriteLine("=== Dynamic Features Demo ===\n");

        // Demo 1: Dynamic Model Mapper
        await DemoDynamicModelMapper(sp);

        // Demo 2: Intelligent Graceful Degradation
        await DemoIntelligentDegradation(sp);

        // Demo 3: Dynamic Pricing
        await DemoDynamicPricing(sp);

        // Demo 4: Dynamic Health Check
        await DemoDynamicHealthCheck(sp);
    }

    private static async Task DemoDynamicModelMapper(IServiceProvider sp)
    {
        Console.WriteLine("🗺️ Demo 1: Dynamic Model Mapper\n");

        var mapper = sp.GetRequiredService<IModelMapper>();

        // Map generic names to actual models (determined dynamically!)
        var fast = await mapper.MapModelAsync("fast", "openai");
        var balanced = await mapper.MapModelAsync("balanced", "anthropic");
        var powerful = await mapper.MapModelAsync("powerful", "gemini");
        var vision = await mapper.MapModelAsync("vision", "openai");

        Console.WriteLine("Dynamic Model Mappings:");
        Console.WriteLine($"  fast → {fast}");
        Console.WriteLine($"  balanced → {balanced}");
        Console.WriteLine($"  powerful → {powerful}");
        Console.WriteLine($"  vision → {vision}");
        Console.WriteLine();
    }

    private static async Task DemoIntelligentDegradation(IServiceProvider sp)
    {
        Console.WriteLine("🛡️ Demo 2: Intelligent Graceful Degradation\n");

        var degradation = sp.GetRequiredService<IGracefulDegradation>();

        // Get dynamically-built fallback chains
        var gpt4Chain = await degradation.GetFallbackChainAsync("gpt-4o");
        var claudeChain = await degradation.GetFallbackChainAsync("claude-3-5-sonnet-20241022");

        Console.WriteLine("Intelligent Fallback Chains (built from discovery):");
        Console.WriteLine($"  gpt-4o → {string.Join(" → ", gpt4Chain)}");
        Console.WriteLine($"  claude-3-5-sonnet → {string.Join(" → ", claudeChain)}");
        Console.WriteLine();
    }

    private static async Task DemoDynamicPricing(IServiceProvider sp)
    {
        Console.WriteLine("💰 Demo 3: Dynamic Pricing (from config/API)\n");

        var pricing = sp.GetService<IPricingProvider>();
        
        if (pricing != null)
        {
            var gpt4Price = await pricing.GetPricingAsync("openai", "gpt-4o");
            var claudePrice = await pricing.GetPricingAsync("anthropic", "claude-3-5-sonnet-20241022");

            Console.WriteLine("Pricing (loaded from external source):");
            if (gpt4Price != null)
            {
                Console.WriteLine($"  GPT-4o: ${gpt4Price.PromptPricePer1K}/1K prompt, ${gpt4Price.CompletionPricePer1K}/1K completion");
            }
            if (claudePrice != null)
            {
                Console.WriteLine($"  Claude 3.5 Sonnet: ${claudePrice.PromptPricePer1K}/1K prompt, ${claudePrice.CompletionPricePer1K}/1K completion");
            }
        }
        else
        {
            Console.WriteLine("  Pricing provider not configured (optional)");
        }
        Console.WriteLine();
    }

    private static async Task DemoDynamicHealthCheck(IServiceProvider sp)
    {
        Console.WriteLine("🏥 Demo 4: Dynamic Health Check (uses cheapest model)\n");

        var healthCheck = sp.GetRequiredService<IProviderHealthCheck>();

        var openaiHealth = await healthCheck.CheckProviderAsync("openai");
        
        Console.WriteLine($"OpenAI Health Check:");
        Console.WriteLine($"  Status: {openaiHealth.Status}");
        Console.WriteLine($"  Response Time: {openaiHealth.ResponseTime.TotalMilliseconds:F0}ms");
        Console.WriteLine($"  Uses cheapest model dynamically");
        Console.WriteLine();
    }

    public static void ShowDynamicFeaturesSummary()
    {
        Console.WriteLine("\n=== Dynamic Features Summary ===\n");
        Console.WriteLine("✅ Model Mapper: Uses discovery, no hardcoded models");
        Console.WriteLine("✅ Graceful Degradation: Builds fallback chains intelligently");
        Console.WriteLine("✅ Pricing: Loads from external config/API");
        Console.WriteLine("✅ Health Check: Uses cheapest model from discovery");
        Console.WriteLine("✅ Model Discovery: Fetches from provider APIs");
        Console.WriteLine("\n🎉 ZERO HARDCODED VALUES!\n");
    }
}
