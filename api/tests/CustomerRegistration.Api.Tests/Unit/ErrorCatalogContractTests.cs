using CustomerRegistration.Api.Errors;
using CustomerErrorCodes = CustomerRegistration.Api.Domain.Customers.CustomerErrorCodes;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;
using CustomerRegistration.Api.Tests.Support;
using YamlDotNet.RepresentationModel;

namespace CustomerRegistration.Api.Tests.Unit;

/// <summary>Keeps CustomerErrorCodes.cs and x-error-codes in docs/api/openapi.yaml identical.</summary>
public class ErrorCatalogContractTests
{
    [Fact]
    public void Contract_and_code_list_the_same_error_codes()
    {
        var contractCodes = ReadContractCodes();
        var codeCodes = ErrorMessages.All.ToList();

        Assert.NotEmpty(contractCodes);
        Assert.Empty(contractCodes.GroupBy(c => c).Where(g => g.Count() > 1).Select(g => g.Key));

        var missingInCode = contractCodes.Except(codeCodes).OrderBy(c => c).ToList();
        var missingInContract = codeCodes.Except(contractCodes).OrderBy(c => c).ToList();

        Assert.True(missingInCode.Count == 0,
            "In openapi.yaml but not in CustomerErrorCodes.cs: " + string.Join(", ", missingInCode));
        Assert.True(missingInContract.Count == 0,
            "In CustomerErrorCodes.cs but not in openapi.yaml: " + string.Join(", ", missingInContract));
    }

    private static List<string> ReadContractCodes()
    {
        var root = ContractFile.LoadRoot();
        var node = root.Children[new YamlScalarNode("x-error-codes")];
        return ((YamlSequenceNode)node).Children
            .Select(c => ((YamlScalarNode)c).Value!)
            .ToList();
    }
}
