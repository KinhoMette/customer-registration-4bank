using CustomerRegistration.Api.Errors;
using YamlDotNet.RepresentationModel;

namespace CustomerRegistration.Api.Tests.Unit;

/// <summary>Keeps ErrorCodes.cs and x-error-codes in docs/api/openapi.yaml identical.</summary>
public class ErrorCatalogContractTests
{
    [Fact]
    public void Contract_and_code_list_the_same_error_codes()
    {
        var contractCodes = ReadContractCodes();
        var codeCodes = ErrorCodes.All.ToList();

        Assert.NotEmpty(contractCodes);
        Assert.Empty(contractCodes.GroupBy(c => c).Where(g => g.Count() > 1).Select(g => g.Key));

        var missingInCode = contractCodes.Except(codeCodes).OrderBy(c => c).ToList();
        var missingInContract = codeCodes.Except(contractCodes).OrderBy(c => c).ToList();

        Assert.True(missingInCode.Count == 0,
            "In openapi.yaml but not in ErrorCodes.cs: " + string.Join(", ", missingInCode));
        Assert.True(missingInContract.Count == 0,
            "In ErrorCodes.cs but not in openapi.yaml: " + string.Join(", ", missingInContract));
    }

    private static List<string> ReadContractCodes()
    {
        var path = FindContractFile();
        using var reader = new StreamReader(path);
        var yaml = new YamlStream();
        yaml.Load(reader);

        var root = (YamlMappingNode)yaml.Documents[0].RootNode;
        var node = root.Children[new YamlScalarNode("x-error-codes")];
        return ((YamlSequenceNode)node).Children
            .Select(c => ((YamlScalarNode)c).Value!)
            .ToList();
    }

    private static string FindContractFile()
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
}
