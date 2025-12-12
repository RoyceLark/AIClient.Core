namespace AIClient.Abstractions;

public interface IPromptManager
{
    void RegisterTemplate(string name, PromptTemplate template);
    PromptTemplate GetTemplate(string name, string? version = null);
    string RenderTemplate(string name, object variables);
    IEnumerable<string> ListTemplates();
}

public class PromptTemplate
{
    public string Name { get; init; } = string.Empty;
    public string Template { get; init; } = string.Empty;
    public string[] Variables { get; init; } = Array.Empty<string>();
    public string Version { get; init; } = "1.0";
    public Dictionary<string, object> Metadata { get; init; } = new();
}
