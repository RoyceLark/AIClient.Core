namespace AIClient.Abstractions.LangChain;

/// <summary>
/// LangChain-style chain interface for building AI workflows
/// </summary>
public interface IChain
{
    Task<ChainResponse> RunAsync(ChainInput input, CancellationToken cancellationToken = default);
}

/// <summary>
/// Sequential chain that runs multiple steps in order
/// </summary>
public interface ISequentialChain : IChain
{
    ISequentialChain AddStep(IChainStep step);
    ISequentialChain AddStep(string name, Func<ChainInput, Task<ChainOutput>> stepFunc);
}

/// <summary>
/// Individual step in a chain
/// </summary>
public interface IChainStep
{
    string Name { get; }
    Task<ChainOutput> ExecuteAsync(ChainInput input, CancellationToken cancellationToken = default);
}

/// <summary>
/// LLM chain for working with language models
/// </summary>
public interface ILLMChain : IChain
{
    ILLMChain WithPromptTemplate(string template);
    ILLMChain WithModel(string model);
    ILLMChain WithOutputParser(IOutputParser parser);
}

/// <summary>
/// Parser for LLM outputs
/// </summary>
public interface IOutputParser
{
    Task<T> ParseAsync<T>(string output, CancellationToken cancellationToken = default);
}

/// <summary>
/// Memory interface for maintaining conversation context
/// </summary>
public interface IChainMemory
{
    Task SaveContextAsync(string key, object value, CancellationToken cancellationToken = default);
    Task<object?> LoadContextAsync(string key, CancellationToken cancellationToken = default);
    Task ClearAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Chain input data
/// </summary>
public class ChainInput
{
    public Dictionary<string, object> Variables { get; set; } = new();
    public IChainMemory? Memory { get; set; }
    public string? PreviousOutput { get; set; }
}

/// <summary>
/// Chain output data
/// </summary>
public class ChainOutput
{
    public string Result { get; set; } = string.Empty;
    public Dictionary<string, object> Metadata { get; set; } = new();
    public bool Success { get; set; } = true;
    public string? Error { get; set; }
}

/// <summary>
/// Chain response
/// </summary>
public class ChainResponse
{
    public string FinalOutput { get; set; } = string.Empty;
    public List<ChainOutput> IntermediateSteps { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
    public bool Success { get; set; } = true;
}

/// <summary>
/// Chain builder for fluent API
/// </summary>
public interface IChainBuilder
{
    IChainBuilder AddLLMStep(string name, string promptTemplate, string model);
    IChainBuilder AddTransformStep(string name, Func<string, Task<string>> transform);
    IChainBuilder AddConditionalStep(string name, Func<string, bool> condition, IChain trueChain, IChain falseChain);
    IChainBuilder WithMemory(IChainMemory memory);
    IChain Build();
}