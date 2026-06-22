using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace EyfReform.Web.Infrastructure;

public static class RedirectsLoader
{
    public static IReadOnlyList<RedirectRule> Load(string filePath, ILogger logger)
    {
        if (!File.Exists(filePath))
        {
            logger.LogWarning("Redirect file not found at {FilePath}", filePath);
            return [];
        }

        try
        {
            var yaml = File.ReadAllText(filePath);
            var deserializer = new DeserializerBuilder()
                .WithNamingConvention(UnderscoredNamingConvention.Instance)
                .IgnoreUnmatchedProperties()
                .Build();

            var root = deserializer.Deserialize<RedirectRoot>(yaml);
            return root?.Redirects?
                .Where(rule => !string.IsNullOrWhiteSpace(rule.Old) && !string.IsNullOrWhiteSpace(rule.New))
                .DistinctBy(rule => rule.Old)
                .ToArray() ?? [];
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to load redirects from {FilePath}", filePath);
            return [];
        }
    }
}

public sealed class RedirectRoot
{
    public List<RedirectRule> Redirects { get; set; } = [];
}

public sealed class RedirectRule
{
    public string Old { get; set; } = string.Empty;

    public string New { get; set; } = string.Empty;
}
