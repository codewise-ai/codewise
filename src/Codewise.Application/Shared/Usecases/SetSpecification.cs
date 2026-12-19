
namespace Codewise.Application.Shared.Usecases;

public sealed record SetSpecificationRequest(string Key, SpecificationUpdate Update);

/// <summary>
/// Creates or updates the Markdown specification of any model item by its stable model key. A
/// null expected hash creates the asset; otherwise the write is an optimistic-concurrency update.
/// Expected storage conflicts become application errors so the boundary can answer 409.
/// </summary>
public sealed class SetSpecification(IModelItemSpecificationStore specifications)
{
    public ApplicationResult<string> Execute(SetSpecificationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            var asset = request.Update.ExpectedSha256 is null
                ? specifications.Create(request.Key, request.Update.Content)
                : specifications.Update(request.Key, request.Update);
            return asset.Sha256;
        }
        catch (SpecificationAssetAlreadyExistsException exception)
        {
            return new ApplicationError("conflict", exception.Message);
        }
        catch (SpecificationAssetConflictException exception)
        {
            return new ApplicationError("conflict", exception.Message);
        }
        catch (SpecificationAssetNotFoundException exception)
        {
            return new ApplicationError("notfound", exception.Message);
        }
    }
}
