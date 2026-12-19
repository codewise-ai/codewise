
namespace Codewise.Application.Development.Usecases;

public sealed record RegisterComponentRequest(
    string ModuleId,
    string LayerId,
    string ComponentTypeId,
    string ComponentId,
    string ComponentName,
    string BoundaryBindingId,
    string SourcePath,
    string? VerifiedSourceSha256 = null);

public sealed record ComponentRegistrationResult(
    string ModuleId,
    string LayerId,
    string ComponentTypeId,
    string ComponentId,
    string ComponentName,
    string SourcePath);

/// <summary>Registers an existing project source file as a component in the architecture.</summary>
public sealed class RegisterComponent(
    IModuleRepository modules,
    IProjectSourceFileReader projectFiles)
{
    public ComponentRegistrationResult Execute(RegisterComponentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(projectFiles);
        if (!projectFiles.Exists(request.SourcePath))
        {
            throw new FileNotFoundException(
                "The source file must exist before registering the component.", request.SourcePath);
        }

        var module = modules.LoadModule(request.ModuleId);
        module.RegisterComponent(
            request.LayerId,
            request.ComponentTypeId,
            request.ComponentId,
            request.ComponentName,
            request.BoundaryBindingId,
            new SourceFile(
                request.SourcePath,
                request.VerifiedSourceSha256 ?? projectFiles.ComputeSha256(request.SourcePath)));
        modules.Save(module);

        return new ComponentRegistrationResult(
            request.ModuleId,
            request.LayerId,
            request.ComponentTypeId,
            request.ComponentId,
            request.ComponentName,
            request.SourcePath);
    }
}
