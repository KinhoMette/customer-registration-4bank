using YamlDotNet.RepresentationModel;

namespace CustomerRegistration.Api.Tests.Support;

/// <summary>Finds and loads docs/api/openapi.yaml (the frozen contract) for contract tests.</summary>
public static class ContractFile
{
    public static string FindPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "docs", "api", "openapi.yaml");
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        throw new FileNotFoundException("docs/api/openapi.yaml was not found above the test output folder.");
    }

    public static YamlMappingNode LoadRoot()
    {
        using var reader = new StreamReader(FindPath());
        var yaml = new YamlStream();
        yaml.Load(reader);
        return (YamlMappingNode)yaml.Documents[0].RootNode;
    }
}
