
namespace Codewise.Application.Shared.Usecases;

public sealed record GetSpecificationRequest(string Key);

/// <summary>
/// Reads the Markdown specification of any model item by its stable model key. The key is the
/// identity exposed by GraphQL; the storage layout stays behind the port. An absent
/// specification is an empty outcome, not a failure.
/// </summary>
public sealed class GetSpecification(IModelItemSpecificationStore specifications)
{
    public ApplicationResult<SpecificationAsset?> Execute(GetSpecificationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            return specifications.Read(request.Key);
        }
        catch (SpecificationAssetNotFoundException)
        {
            return ApplicationResult<SpecificationAsset?>.Ok(null);
        }
    }
}
