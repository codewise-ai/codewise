namespace Codewise.Application.SoftwareArchitecture.Usecases;

/// <summary>Removes a module. A module with components must be emptied first.</summary>
public sealed class DeleteModule(IModuleRepository modules)
{
    public void Execute(string moduleId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleId);

        var all = modules.Load();
        var module = all.SingleOrDefault(item => item.Id == moduleId)
            ?? throw new KeyNotFoundException($"Module '{moduleId}' was not found.");
        if (module.Components.Count > 0)
        {
            throw new InvalidOperationException(
                $"Module '{moduleId}' still has components and cannot be removed.");
        }

        modules.SaveAll(all.Where(item => item.Id != moduleId).ToArray());
    }
}