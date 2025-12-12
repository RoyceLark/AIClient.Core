using AIClient.Abstractions.FineTuning;
using AIClient.DependencyInjection;
using AIClient.Providers.OpenAI;
using Microsoft.Extensions.DependencyInjection;

namespace AIClient.Samples;

/// <summary>
/// Complete Fine-tuning demo
/// </summary>
public class FineTuningDemo
{
    public static async Task RunAsync()
    {
        Console.WriteLine("=== Fine-tuning Demo ===\n");

        var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "your-key";

        var services = new ServiceCollection();

        services.AddAIClient(options =>
        {
            options.AddOpenAIProvider(new OpenAIConfig { ApiKey = apiKey });
            options.UseFineTuning(apiKey);
        });

        var sp = services.BuildServiceProvider();

        // Demo 1: Build Training Dataset
        await Demo1_BuildTrainingDataset(sp);

        // Demo 2: Create Fine-tuning Job
        await Demo2_CreateFineTuningJob(sp);

        // Demo 3: Monitor Job
        await Demo3_MonitorJob(sp);

        // Demo 4: Evaluate Model
        await Demo4_EvaluateModel(sp);
    }

    private static async Task Demo1_BuildTrainingDataset(IServiceProvider sp)
    {
        Console.WriteLine("📊 Demo 1: Build Training Dataset\n");

        var datasetBuilder = sp.GetRequiredService<IFineTuningDatasetBuilder>();

        // Add examples for a customer support chatbot
        var dataset = datasetBuilder
            .AddExampleFromConversation(
                "How do I reset my password?",
                "To reset your password, click 'Forgot Password' on the login page and follow the instructions sent to your email.")
            .AddExampleFromConversation(
                "What are your business hours?",
                "Our business hours are Monday-Friday, 9 AM to 5 PM EST.")
            .AddExampleFromConversation(
                "How do I track my order?",
                "You can track your order by logging into your account and visiting the 'Orders' section.")
            .AddExampleFromConversation(
                "What is your return policy?",
                "We accept returns within 30 days of purchase. Items must be unused and in original packaging.")
            .AddExampleFromConversation(
                "Do you ship internationally?",
                "Yes, we ship to over 100 countries. Shipping costs vary by destination.")
            .Build();

        Console.WriteLine($"Dataset created with {dataset.Examples.Count} examples");

        // Export to file
        var outputPath = "training_data.jsonl";
        await datasetBuilder.ExportAsync(outputPath);
        Console.WriteLine($"Dataset exported to: {outputPath}\n");
    }

    private static async Task Demo2_CreateFineTuningJob(IServiceProvider sp)
    {
        Console.WriteLine("🚀 Demo 2: Create Fine-tuning Job\n");

        var fineTuningService = sp.GetRequiredService<IFineTuningService>();
        var datasetBuilder = sp.GetRequiredService<IFineTuningDatasetBuilder>();

        // Build dataset
        var dataset = datasetBuilder
            .AddExampleFromConversation("Hello", "Hi! How can I help you today?")
            .AddExampleFromConversation("Thanks", "You're welcome! Let me know if you need anything else.")
            .Build();

        Console.WriteLine("Uploading training data...");
        var fileId = await fineTuningService.UploadTrainingDataAsync(dataset);
        Console.WriteLine($"File uploaded: {fileId}");

        Console.WriteLine("\nCreating fine-tuning job...");
        var job = await fineTuningService.CreateJobAsync(new FineTuningRequest
        {
            BaseModel = "gpt-4o-mini",
            TrainingFileId = fileId,
            Hyperparameters = new FineTuningHyperparameters
            {
                NEpochs = 3,
                LearningRateMultiplier = 1.0
            },
            Suffix = "customer-support"
        });

        Console.WriteLine($"Job ID: {job.Id}");
        Console.WriteLine($"Status: {job.Status}");
        Console.WriteLine($"Base Model: {job.Model}\n");
    }

    private static async Task Demo3_MonitorJob(IServiceProvider sp)
    {
        Console.WriteLine("📈 Demo 3: Monitor Job\n");

        var fineTuningService = sp.GetRequiredService<IFineTuningService>();

        // List all jobs
        var jobs = await fineTuningService.ListJobsAsync();
        Console.WriteLine($"Total jobs: {jobs.Count}\n");

        foreach (var job in jobs.Take(5))
        {
            Console.WriteLine($"Job: {job.Id}");
            Console.WriteLine($"  Status: {job.Status}");
            Console.WriteLine($"  Model: {job.Model}");

            if (job.Status == FineTuningStatus.Succeeded)
            {
                Console.WriteLine($"  Fine-tuned Model: {job.FineTunedModel}");
            }

            if (job.Metrics != null)
            {
                Console.WriteLine($"  Training Loss: {job.Metrics.TrainingLoss:F4}");
                Console.WriteLine($"  Progress: {job.Metrics.CompletedSteps}/{job.Metrics.TotalSteps}");
            }

            Console.WriteLine();
        }

        // Monitor a specific job
        if (jobs.Any())
        {
            var jobToMonitor = jobs.First();
            Console.WriteLine($"Monitoring job: {jobToMonitor.Id}");

            // In production, you would poll this periodically
            var updatedJob = await fineTuningService.GetJobAsync(jobToMonitor.Id);
            Console.WriteLine($"Current status: {updatedJob.Status}");

            if (updatedJob.Status == FineTuningStatus.Running)
            {
                Console.WriteLine("Job is still running. Check back later.");
            }
            else if (updatedJob.Status == FineTuningStatus.Succeeded)
            {
                Console.WriteLine($"Job completed! Model: {updatedJob.FineTunedModel}");
            }
            else if (updatedJob.Status == FineTuningStatus.Failed)
            {
                Console.WriteLine("Job failed. Check the events for details.");
            }

            Console.WriteLine();
        }
    }

    private static async Task Demo4_EvaluateModel(IServiceProvider sp)
    {
        Console.WriteLine("🎯 Demo 4: Evaluate Model\n");

        var evaluator = sp.GetRequiredService<IModelEvaluator>();
        var fineTuningService = sp.GetRequiredService<IFineTuningService>();

        // Get a successful fine-tuning job
        var jobs = await fineTuningService.ListJobsAsync();
        var successfulJob = jobs.FirstOrDefault(j => j.Status == FineTuningStatus.Succeeded);

        if (successfulJob == null)
        {
            Console.WriteLine("No successful fine-tuning jobs found yet.");
            Console.WriteLine("Create and complete a fine-tuning job first.\n");
            return;
        }

        Console.WriteLine($"Evaluating model: {successfulJob.FineTunedModel}\n");

        // Prepare test cases
        var testCases = new List<EvaluationExample>
        {
            new()
            {
                Input = "How do I contact support?",
                ExpectedOutput = "You can contact our support team via email at support@example.com or call 1-800-SUPPORT."
            },
            new()
            {
                Input = "What payment methods do you accept?",
                ExpectedOutput = "We accept Visa, Mastercard, American Express, and PayPal."
            },
            new()
            {
                Input = "Can I change my order?",
                ExpectedOutput = "You can modify your order within 1 hour of placing it. After that, please contact support."
            }
        };

        // Evaluate
        var result = await evaluator.EvaluateAsync(successfulJob.FineTunedModel, testCases);

        Console.WriteLine($"Average Score: {result.AverageScore:F2}");
        Console.WriteLine($"Total Examples: {result.Metrics["total_examples"]}");
        Console.WriteLine($"Passed Examples: {result.Metrics["passed_examples"]}\n");

        // Show individual results
        Console.WriteLine("Individual Results:");
        for (int i = 0; i < result.Results.Count; i++)
        {
            var exampleResult = result.Results[i];
            Console.WriteLine($"\nExample {i + 1}:");
            Console.WriteLine($"  Input: {exampleResult.Input}");
            Console.WriteLine($"  Expected: {exampleResult.ExpectedOutput}");
            Console.WriteLine($"  Actual: {exampleResult.ActualOutput}");
            Console.WriteLine($"  Score: {exampleResult.Score:F2}");
        }

        Console.WriteLine();

        // Comparison with base model
        Console.WriteLine("Comparing with base model...");
        var baseModelResult = await evaluator.EvaluateAsync("gpt-4o-mini", testCases);

        Console.WriteLine($"\nBase Model Score: {baseModelResult.AverageScore:F2}");
        Console.WriteLine($"Fine-tuned Model Score: {result.AverageScore:F2}");
        Console.WriteLine($"Improvement: {(result.AverageScore - baseModelResult.AverageScore):+0.00;-0.00}");
        Console.WriteLine();
    }
}