using AIClient.Abstractions;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace AIClient.Core;

public class PromptManager : IPromptManager
{
    private readonly ConcurrentDictionary<string, List<PromptTemplate>> _templates = new();

    public void RegisterTemplate(string name, PromptTemplate template)
    {
        _templates.AddOrUpdate(
            name,
            _ => new List<PromptTemplate> { template },
            (_, list) =>
            {
                list.Add(template);
                return list;
            });
    }

    public PromptTemplate GetTemplate(string name, string? version = null)
    {
        if (!_templates.TryGetValue(name, out var templates))
        {
            throw new KeyNotFoundException($"Template '{name}' not found");
        }

        if (version != null)
        {
            var versionedTemplate = templates.FirstOrDefault(t => t.Version == version);
            if (versionedTemplate == null)
            {
                throw new KeyNotFoundException($"Template '{name}' version '{version}' not found");
            }
            return versionedTemplate;
        }

        // Return latest version
        return templates.OrderByDescending(t => t.Version).First();
    }

    public string RenderTemplate(string name, object variables)
    {
        var template = GetTemplate(name);
        var result = template.Template;

        // Simple variable substitution
        var props = variables.GetType().GetProperties();
        foreach (var prop in props)
        {
            var value = prop.GetValue(variables)?.ToString() ?? "";
            result = result.Replace($"{{{prop.Name}}}", value);
        }

        return result;
    }

    public IEnumerable<string> ListTemplates()
    {
        return _templates.Keys;
    }
}
