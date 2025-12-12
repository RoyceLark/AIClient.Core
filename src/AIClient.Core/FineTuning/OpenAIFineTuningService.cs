using AIClient.Abstractions;
using AIClient.Abstractions.FineTuning;
using System.Text;
using System.Text.Json;

namespace AIClient.Core.FineTuning;

/// <summary>
/// OpenAI fine-tuning service implementation
/// </summary>
public class OpenAIFineTuningService : IFineTuningService
{
    private readonly IAIClient _client;
    private readonly string _apiKey;
    private readonly HttpClient _httpClient;

    public OpenAIFineTuningService(IAIClient client, string apiKey)
    {
        _client = client;
        _apiKey = apiKey;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri("https://api.openai.com/v1/")
        };
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
    }

    public async Task<FineTuningJob> CreateJobAsync(FineTuningRequest request, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            model = request.BaseModel,
            training_file = request.TrainingFileId,
            validation_file = request.ValidationFileId,
            hyperparameters = request.Hyperparameters != null ? new
            {
                n_epochs = request.Hyperparameters.NEpochs,
                learning_rate_multiplier = request.Hyperparameters.LearningRateMultiplier,
                batch_size = request.Hyperparameters.BatchSize
            } : null,
            suffix = request.Suffix
        };

        var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync("fine_tuning/jobs", content, cancellationToken);

        response.EnsureSuccessStatusCode();

        var responseData = await response.Content.ReadAsStringAsync(cancellationToken);
        var job = JsonSerializer.Deserialize<OpenAIFineTuningJobResponse>(responseData);

        return MapToFineTuningJob(job!);
    }

    public async Task<FineTuningJob> GetJobAsync(string jobId, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync($"fine_tuning/jobs/{jobId}", cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseData = await response.Content.ReadAsStringAsync(cancellationToken);
        var job = JsonSerializer.Deserialize<OpenAIFineTuningJobResponse>(responseData);

        return MapToFineTuningJob(job!);
    }

    public async Task<List<FineTuningJob>> ListJobsAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync("fine_tuning/jobs", cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseData = await response.Content.ReadAsStringAsync(cancellationToken);
        var jobsResponse = JsonSerializer.Deserialize<OpenAIFineTuningJobsListResponse>(responseData);

        return jobsResponse?.data?.Select(MapToFineTuningJob).ToList() ?? new List<FineTuningJob>();
    }

    public async Task<bool> CancelJobAsync(string jobId, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsync($"fine_tuning/jobs/{jobId}/cancel", null, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task<string> UploadTrainingDataAsync(TrainingDataset dataset, CancellationToken cancellationToken = default)
    {
        // Convert dataset to JSONL format
        var jsonl = ConvertToJsonL(dataset);

        // Create temporary file
        var tempFile = Path.GetTempFileName();
        await File.WriteAllTextAsync(tempFile, jsonl, cancellationToken);

        try
        {
            // Upload file to OpenAI
            using var fileStream = File.OpenRead(tempFile);
            using var formData = new MultipartFormDataContent();
            formData.Add(new StreamContent(fileStream), "file", "training_data.jsonl");
            formData.Add(new StringContent("fine-tune"), "purpose");

            var response = await _httpClient.PostAsync("files", formData, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseData = await response.Content.ReadAsStringAsync(cancellationToken);
            var fileResponse = JsonSerializer.Deserialize<OpenAIFileResponse>(responseData);

            return fileResponse?.id ?? string.Empty;
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    private string ConvertToJsonL(TrainingDataset dataset)
    {
        var sb = new StringBuilder();

        foreach (var example in dataset.Examples)
        {
            var jsonObj = new
            {
                messages = example.Messages.Select(m => new { role = m.Role, content = m.Content }).ToList()
            };

            sb.AppendLine(JsonSerializer.Serialize(jsonObj));
        }

        return sb.ToString();
    }

    private FineTuningJob MapToFineTuningJob(OpenAIFineTuningJobResponse response)
    {
        return new FineTuningJob
        {
            Id = response.id,
            Model = response.model,
            FineTunedModel = response.fine_tuned_model ?? string.Empty,
            Status = MapStatus(response.status),
            TrainingFile = response.training_file,
            ValidationFile = response.validation_file,
            CreatedAt = DateTimeOffset.FromUnixTimeSeconds(response.created_at).DateTime,
            FinishedAt = response.finished_at.HasValue ? DateTimeOffset.FromUnixTimeSeconds(response.finished_at.Value).DateTime : null
        };
    }

    private FineTuningStatus MapStatus(string status)
    {
        return status.ToLower() switch
        {
            "pending" => FineTuningStatus.Pending,
            "running" => FineTuningStatus.Running,
            "succeeded" => FineTuningStatus.Succeeded,
            "failed" => FineTuningStatus.Failed,
            "cancelled" => FineTuningStatus.Cancelled,
            _ => FineTuningStatus.Pending
        };
    }

    // Response models
    private class OpenAIFineTuningJobResponse
    {
        public string id { get; set; } = string.Empty;
        public string model { get; set; } = string.Empty;
        public string? fine_tuned_model { get; set; }
        public string status { get; set; } = string.Empty;
        public string training_file { get; set; } = string.Empty;
        public string? validation_file { get; set; }
        public long created_at { get; set; }
        public long? finished_at { get; set; }
    }

    private class OpenAIFineTuningJobsListResponse
    {
        public List<OpenAIFineTuningJobResponse>? data { get; set; }
    }

    private class OpenAIFileResponse
    {
        public string id { get; set; } = string.Empty;
    }
}

/// <summary>
/// Fine-tuning dataset builder
/// </summary>
public class FineTuningDatasetBuilder : IFineTuningDatasetBuilder
{
    private readonly List<TrainingExample> _examples = new();

    public IFineTuningDatasetBuilder AddExample(List<ChatMessage> messages)
    {
        _examples.Add(new TrainingExample { Messages = messages });
        return this;
    }

    public IFineTuningDatasetBuilder AddExampleFromConversation(string userMessage, string assistantResponse)
    {
        _examples.Add(new TrainingExample
        {
            Messages = new List<ChatMessage>
            {
                new() { Role = "user", Content = userMessage },
                new() { Role = "assistant", Content = assistantResponse }
            }
        });
        return this;
    }

    public IFineTuningDatasetBuilder AddExamplesFromFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        var lines = File.ReadAllLines(filePath);

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            try
            {
                var example = JsonSerializer.Deserialize<TrainingExample>(line);
                if (example != null)
                {
                    _examples.Add(example);
                }
            }
            catch
            {
                // Skip invalid lines
            }
        }

        return this;
    }

    public TrainingDataset Build()
    {
        return new TrainingDataset
        {
            Examples = new List<TrainingExample>(_examples)
        };
    }

    public async Task<string> ExportAsync(string outputPath, CancellationToken cancellationToken = default)
    {
        var sb = new StringBuilder();

        foreach (var example in _examples)
        {
            var jsonObj = new
            {
                messages = example.Messages.Select(m => new { role = m.Role, content = m.Content }).ToList()
            };

            sb.AppendLine(JsonSerializer.Serialize(jsonObj));
        }

        await File.WriteAllTextAsync(outputPath, sb.ToString(), cancellationToken);
        return outputPath;
    }
}

/// <summary>
/// Model evaluator
/// </summary>
public class ModelEvaluator : IModelEvaluator
{
    private readonly IAIClient _client;

    public ModelEvaluator(IAIClient client)
    {
        _client = client;
    }

    public async Task<EvaluationResult> EvaluateAsync(string model, List<EvaluationExample> examples, CancellationToken cancellationToken = default)
    {
        var results = new List<ExampleResult>();

        foreach (var example in examples)
        {
            var response = await _client.ChatCompletionAsync(new ChatRequest
            {
                Model = model,
                Messages = new List<AIClient.Abstractions.ChatMessage>
                {
                    new() { Role = "user", Content = example.Input }
                }
            }, cancellationToken);

            var score = CalculateSimilarity(example.ExpectedOutput, response.Content);

            results.Add(new ExampleResult
            {
                Input = example.Input,
                ExpectedOutput = example.ExpectedOutput,
                ActualOutput = response.Content,
                Score = score
            });
        }

        var averageScore = results.Average(r => r.Score);

        return new EvaluationResult
        {
            AverageScore = averageScore,
            Results = results,
            Metrics = new Dictionary<string, double>
            {
                ["average_score"] = averageScore,
                ["total_examples"] = results.Count,
                ["passed_examples"] = results.Count(r => r.Score > 0.8)
            }
        };
    }

    private double CalculateSimilarity(string expected, string actual)
    {
        // Simple word overlap similarity
        var expectedWords = expected.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var actualWords = actual.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

        var intersection = expectedWords.Intersect(actualWords).Count();
        var union = expectedWords.Union(actualWords).Count();

        return union > 0 ? (double)intersection / union : 0;
    }
}