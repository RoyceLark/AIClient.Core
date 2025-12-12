using AIClient.Abstractions;
using AIClient.Abstractions.LangChain;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace AIClient.Core.LangChain;

/// <summary>
/// Sequential chain implementation
/// </summary>
public class SequentialChain : ISequentialChain
{
    private readonly List<IChainStep> _steps = new();
    private readonly IChainMemory? _memory;

    public SequentialChain(IChainMemory? memory = null)
    {
        _memory = memory;
    }

    public ISequentialChain AddStep(IChainStep step)
    {
        _steps.Add(step);
        return this;
    }

    public ISequentialChain AddStep(string name, Func<ChainInput, Task<ChainOutput>> stepFunc)
    {
        _steps.Add(new FunctionalChainStep(name, stepFunc));
        return this;
    }

    public async Task<ChainResponse> RunAsync(ChainInput input, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = new ChainResponse();

        input.Memory = _memory;
        var currentOutput = string.Empty;

        foreach (var step in _steps)
        {
            input.PreviousOutput = currentOutput;

            var stepOutput = await step.ExecuteAsync(input, cancellationToken);
            response.IntermediateSteps.Add(stepOutput);

            if (!stepOutput.Success)
            {
                response.Success = false;
                response.FinalOutput = stepOutput.Error ?? "Step failed";
                break;
            }

            currentOutput = stepOutput.Result;
        }

        if (response.Success)
        {
            response.FinalOutput = currentOutput;
        }

        stopwatch.Stop();
        response.ExecutionTime = stopwatch.Elapsed;

        return response;
    }
}

/// <summary>
/// Functional chain step wrapper
/// </summary>
public class FunctionalChainStep : IChainStep
{
    private readonly Func<ChainInput, Task<ChainOutput>> _stepFunc;

    public string Name { get; }

    public FunctionalChainStep(string name, Func<ChainInput, Task<ChainOutput>> stepFunc)
    {
        Name = name;
        _stepFunc = stepFunc;
    }

    public async Task<ChainOutput> ExecuteAsync(ChainInput input, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _stepFunc(input);
        }
        catch (Exception ex)
        {
            return new ChainOutput
            {
                Success = false,
                Error = ex.Message
            };
        }
    }
}

/// <summary>
/// LLM chain for working with language models
/// </summary>
public class LLMChain : ILLMChain
{
    private readonly IAIClient _client;
    private string _promptTemplate = "{input}";
    private string _model = "gpt-4o";
    private IOutputParser? _outputParser;

    public LLMChain(IAIClient client)
    {
        _client = client;
    }

    public ILLMChain WithPromptTemplate(string template)
    {
        _promptTemplate = template;
        return this;
    }

    public ILLMChain WithModel(string model)
    {
        _model = model;
        return this;
    }

    public ILLMChain WithOutputParser(IOutputParser parser)
    {
        _outputParser = parser;
        return this;
    }

    public async Task<ChainResponse> RunAsync(ChainInput input, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        // Fill prompt template with variables
        var prompt = FillTemplate(_promptTemplate, input.Variables);

        // Call LLM
        var response = await _client.ChatCompletionAsync(new ChatRequest
        {
            Model = _model,
            Messages = new List<ChatMessage>
            {
                new() { Role = "user", Content = prompt }
            }
        }, cancellationToken);

        var output = response.Content;

        // Parse output if parser is provided
        if (_outputParser != null)
        {
            var parsed = await _outputParser.ParseAsync<string>(output, cancellationToken);
            output = parsed ?? output;
        }

        stopwatch.Stop();

        return new ChainResponse
        {
            FinalOutput = output,
            ExecutionTime = stopwatch.Elapsed,
            Success = true
        };
    }

    private string FillTemplate(string template, Dictionary<string, object> variables)
    {
        var result = template;

        foreach (var (key, value) in variables)
        {
            result = result.Replace($"{{{key}}}", value?.ToString() ?? "");
        }

        return result;
    }
}

/// <summary>
/// In-memory chain memory
/// </summary>
public class InMemoryChainMemory : IChainMemory
{
    private readonly Dictionary<string, object> _memory = new();

    public Task SaveContextAsync(string key, object value, CancellationToken cancellationToken = default)
    {
        _memory[key] = value;
        return Task.CompletedTask;
    }

    public Task<object?> LoadContextAsync(string key, CancellationToken cancellationToken = default)
    {
        _memory.TryGetValue(key, out var value);
        return Task.FromResult(value);
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        _memory.Clear();
        return Task.CompletedTask;
    }
}

/// <summary>
/// JSON output parser
/// </summary>
public class JsonOutputParser : IOutputParser
{
    public Task<T> ParseAsync<T>(string output, CancellationToken cancellationToken = default)
    {
        try
        {
            // Extract JSON from markdown code blocks if present
            var jsonMatch = Regex.Match(output, @"```(?:json)?\s*(\{[\s\S]*?\})\s*```");
            var json = jsonMatch.Success ? jsonMatch.Groups[1].Value : output;

            var result = System.Text.Json.JsonSerializer.Deserialize<T>(json);
            return Task.FromResult(result!);
        }
        catch
        {
            return Task.FromResult<T>(default!);
        }
    }
}

/// <summary>
/// Chain builder
/// </summary>
public class ChainBuilder : IChainBuilder
{
    private readonly IAIClient _client;
    private readonly List<IChainStep> _steps = new();
    private IChainMemory? _memory;

    public ChainBuilder(IAIClient client)
    {
        _client = client;
    }

    public IChainBuilder AddLLMStep(string name, string promptTemplate, string model)
    {
        _steps.Add(new LLMChainStep(_client, name, promptTemplate, model));
        return this;
    }

    public IChainBuilder AddTransformStep(string name, Func<string, Task<string>> transform)
    {
        _steps.Add(new TransformChainStep(name, transform));
        return this;
    }

    public IChainBuilder AddConditionalStep(string name, Func<string, bool> condition, IChain trueChain, IChain falseChain)
    {
        _steps.Add(new ConditionalChainStep(name, condition, trueChain, falseChain));
        return this;
    }

    public IChainBuilder WithMemory(IChainMemory memory)
    {
        _memory = memory;
        return this;
    }

    public IChain Build()
    {
        var chain = new SequentialChain(_memory);
        foreach (var step in _steps)
        {
            chain.AddStep(step);
        }
        return chain;
    }
}

// Helper chain steps
internal class LLMChainStep : IChainStep
{
    private readonly IAIClient _client;
    private readonly string _promptTemplate;
    private readonly string _model;

    public string Name { get; }

    public LLMChainStep(IAIClient client, string name, string promptTemplate, string model)
    {
        _client = client;
        Name = name;
        _promptTemplate = promptTemplate;
        _model = model;
    }

    public async Task<ChainOutput> ExecuteAsync(ChainInput input, CancellationToken cancellationToken = default)
    {
        var prompt = _promptTemplate.Replace("{input}", input.PreviousOutput ?? "");

        foreach (var (key, value) in input.Variables)
        {
            prompt = prompt.Replace($"{{{key}}}", value?.ToString() ?? "");
        }

        var response = await _client.ChatCompletionAsync(new ChatRequest
        {
            Model = _model,
            Messages = new List<ChatMessage> { new() { Role = "user", Content = prompt } }
        }, cancellationToken);

        return new ChainOutput
        {
            Result = response.Content,
            Success = true
        };
    }
}

internal class TransformChainStep : IChainStep
{
    private readonly Func<string, Task<string>> _transform;

    public string Name { get; }

    public TransformChainStep(string name, Func<string, Task<string>> transform)
    {
        Name = name;
        _transform = transform;
    }

    public async Task<ChainOutput> ExecuteAsync(ChainInput input, CancellationToken cancellationToken = default)
    {
        var result = await _transform(input.PreviousOutput ?? "");
        return new ChainOutput { Result = result, Success = true };
    }
}

internal class ConditionalChainStep : IChainStep
{
    private readonly Func<string, bool> _condition;
    private readonly IChain _trueChain;
    private readonly IChain _falseChain;

    public string Name { get; }

    public ConditionalChainStep(string name, Func<string, bool> condition, IChain trueChain, IChain falseChain)
    {
        Name = name;
        _condition = condition;
        _trueChain = trueChain;
        _falseChain = falseChain;
    }

    public async Task<ChainOutput> ExecuteAsync(ChainInput input, CancellationToken cancellationToken = default)
    {
        var chain = _condition(input.PreviousOutput ?? "") ? _trueChain : _falseChain;
        var response = await chain.RunAsync(input, cancellationToken);

        return new ChainOutput
        {
            Result = response.FinalOutput,
            Success = response.Success
        };
    }
}