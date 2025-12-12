namespace AIClient.Abstractions.FineTuning;

/// <summary>
/// Fine-tuning service interface
/// </summary>
public interface IFineTuningService
{
    Task<FineTuningJob> CreateJobAsync(FineTuningRequest request, CancellationToken cancellationToken = default);
    Task<FineTuningJob> GetJobAsync(string jobId, CancellationToken cancellationToken = default);
    Task<List<FineTuningJob>> ListJobsAsync(CancellationToken cancellationToken = default);
    Task<bool> CancelJobAsync(string jobId, CancellationToken cancellationToken = default);
    Task<string> UploadTrainingDataAsync(TrainingDataset dataset, CancellationToken cancellationToken = default);
}

/// <summary>
/// Fine-tuning request
/// </summary>
public class FineTuningRequest
{
    public string BaseModel { get; set; } = "gpt-4o-mini";
    public string TrainingFileId { get; set; } = string.Empty;
    public string? ValidationFileId { get; set; }
    public FineTuningHyperparameters? Hyperparameters { get; set; }
    public string? Suffix { get; set; }
}

/// <summary>
/// Fine-tuning hyperparameters
/// </summary>
public class FineTuningHyperparameters
{
    public int? NEpochs { get; set; }
    public double? LearningRateMultiplier { get; set; }
    public int? BatchSize { get; set; }
}

/// <summary>
/// Fine-tuning job
/// </summary>
public class FineTuningJob
{
    public string Id { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string FineTunedModel { get; set; } = string.Empty;
    public FineTuningStatus Status { get; set; }
    public string TrainingFile { get; set; } = string.Empty;
    public string? ValidationFile { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public FineTuningMetrics? Metrics { get; set; }
    public List<string> Events { get; set; } = new();
}

/// <summary>
/// Fine-tuning status
/// </summary>
public enum FineTuningStatus
{
    Pending,
    Running,
    Succeeded,
    Failed,
    Cancelled
}

/// <summary>
/// Fine-tuning metrics
/// </summary>
public class FineTuningMetrics
{
    public double TrainingLoss { get; set; }
    public double? ValidationLoss { get; set; }
    public double TrainingAccuracy { get; set; }
    public double? ValidationAccuracy { get; set; }
    public int TotalSteps { get; set; }
    public int CompletedSteps { get; set; }
}

/// <summary>
/// Training dataset
/// </summary>
public class TrainingDataset
{
    public List<TrainingExample> Examples { get; set; } = new();
    public string Format { get; set; } = "jsonl"; // jsonl, csv
}

/// <summary>
/// Training example
/// </summary>
public class TrainingExample
{
    public List<ChatMessage> Messages { get; set; } = new();
    public Dictionary<string, object>? Metadata { get; set; }
}


/// <summary>
/// Fine-tuning dataset builder
/// </summary>
public interface IFineTuningDatasetBuilder
{
    IFineTuningDatasetBuilder AddExample(List<ChatMessage> messages);
    IFineTuningDatasetBuilder AddExampleFromConversation(string userMessage, string assistantResponse);
    IFineTuningDatasetBuilder AddExamplesFromFile(string filePath);
    TrainingDataset Build();
    Task<string> ExportAsync(string outputPath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Model evaluation interface
/// </summary>
public interface IModelEvaluator
{
    Task<EvaluationResult> EvaluateAsync(string model, List<EvaluationExample> examples, CancellationToken cancellationToken = default);
}

/// <summary>
/// Evaluation example
/// </summary>
public class EvaluationExample
{
    public string Input { get; set; } = string.Empty;
    public string ExpectedOutput { get; set; } = string.Empty;
    public Dictionary<string, object>? Metadata { get; set; }
}

/// <summary>
/// Evaluation result
/// </summary>
public class EvaluationResult
{
    public double AverageScore { get; set; }
    public List<ExampleResult> Results { get; set; } = new();
    public Dictionary<string, double> Metrics { get; set; } = new();
}

/// <summary>
/// Individual example result
/// </summary>
public class ExampleResult
{
    public string Input { get; set; } = string.Empty;
    public string ExpectedOutput { get; set; } = string.Empty;
    public string ActualOutput { get; set; } = string.Empty;
    public double Score { get; set; }
}