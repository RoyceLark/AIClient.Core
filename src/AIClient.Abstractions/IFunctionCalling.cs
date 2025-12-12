namespace AIClient.Abstractions;

public class Function
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public object Parameters { get; init; } = new { };
}

public class FunctionCall
{
    public string Name { get; init; } = string.Empty;
    public string Arguments { get; init; } = string.Empty;
}

public class Tool
{
    public string Type { get; init; } = "function";
    public Function Function { get; init; } = new();
}

public class ChatRequestWithFunctions : ChatRequest
{
    public List<Function>? Functions { get; init; }
    public List<Tool>? Tools { get; init; }
    public string? ToolChoice { get; init; }
}

public class ChatResponseWithFunctions : ChatResponse
{
    public FunctionCall? FunctionCall { get; init; }
    public List<ToolCall>? ToolCalls { get; init; }
}

public class ToolCall
{
    public string Id { get; init; } = string.Empty;
    public string Type { get; init; } = "function";
    public FunctionCall Function { get; init; } = new();
}
