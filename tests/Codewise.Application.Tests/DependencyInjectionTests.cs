using Codewise.Cli;
using Microsoft.Extensions.DependencyInjection;

namespace Codewise.Application.Tests;

[TestClass]
public sealed class DependencyInjectionTests
{
    [TestMethod]
    public async Task CompositionRootResolvesEveryUseCaseAndReadPort()
    {
        using var project = new TemporaryProject();
        var dataDirectory = Path.Combine(project.Root, ".codewise");
        var services = new ServiceCollection();
        services.AddCodewise(new CodewiseServiceOptions(
            project.Root,
            Path.Combine(dataDirectory, "specifications"),
            dataDirectory,
            TestArchitecture.CreateRepository(project.Root),
            TestArchitecture.CreateBoundaryRepository(project.Root)));

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        Assert.IsNotNull(provider.GetRequiredService<CreateBoundary>());
        Assert.IsNotNull(provider.GetRequiredService<GetBoundary>());
        Assert.IsNotNull(provider.GetRequiredService<UpdateBoundary>());
        Assert.IsNotNull(provider.GetRequiredService<CreateModule>());
        Assert.IsNotNull(provider.GetRequiredService<CreateCapabilityType>());
        Assert.IsNotNull(provider.GetRequiredService<CreateCapabilitySlot>());
        Assert.IsNotNull(provider.GetRequiredService<UpdateCapabilitySlot>());
        Assert.IsNotNull(provider.GetRequiredService<DeleteCapabilitySlot>());
        Assert.IsNotNull(provider.GetRequiredService<SetCapability>());
        Assert.IsNotNull(provider.GetRequiredService<GetArchitectureModel>());
        Assert.IsNotNull(provider.GetRequiredService<QueryArchitectureModel>());
        Assert.IsNotNull(provider.GetRequiredService<IModelQuery>());
        Assert.IsNotNull(provider.GetRequiredService<GetSpecification>());
        Assert.IsNotNull(provider.GetRequiredService<SetSpecification>());
        Assert.IsNotNull(provider.GetRequiredService<GetSourceFileCoverage>());
        Assert.IsNotNull(provider.GetRequiredService<CreateComponentType>());
        Assert.IsNotNull(provider.GetRequiredService<GetComponentType>());
        Assert.IsNotNull(provider.GetRequiredService<UpdateComponentType>());
        Assert.IsNotNull(provider.GetRequiredService<GetComponentTypeContext>());
        Assert.IsNotNull(provider.GetRequiredService<PreviewComponent>());
        Assert.IsNotNull(provider.GetRequiredService<GetComponentTypeContentTemplate>());
        Assert.IsNotNull(provider.GetRequiredService<SetComponentTypeContentTemplate>());
        Assert.IsNotNull(provider.GetRequiredService<GetComponentTypePathTemplate>());
        Assert.IsNotNull(provider.GetRequiredService<SetComponentTypePathTemplate>());
        Assert.IsNotNull(provider.GetRequiredService<GetComponentTypeSample>());
        Assert.IsNotNull(provider.GetRequiredService<SetComponentTypeSample>());
        Assert.IsNotNull(provider.GetRequiredService<GetComponent>());
        Assert.IsNotNull(provider.GetRequiredService<UpdateComponent>());
        Assert.IsNotNull(provider.GetRequiredService<SetComponent>());
        Assert.IsNotNull(provider.GetRequiredService<RegisterComponent>());
        Assert.IsNotNull(provider.GetRequiredService<GetPlaceholderValue>());
        Assert.IsNotNull(provider.GetRequiredService<SetPlaceholderValue>());
        Assert.IsNotNull(provider.GetRequiredService<GetComponentPlaceholderValues>());
        Assert.IsNotNull(provider.GetRequiredService<CheckComponentSourceSync>());
        Assert.IsNotNull(provider.GetRequiredService<IModelItemSpecificationStore>());
        Assert.IsNotNull(provider.GetRequiredService<IComponentTypeTemplateStore>());
        Assert.IsNotNull(provider.GetRequiredService<IComponentTypeSampleStore>());
        Assert.IsNotNull(provider.GetRequiredService<CreateLayer>());
        Assert.IsNotNull(provider.GetRequiredService<GetLayer>());
        Assert.IsNotNull(provider.GetRequiredService<UpdateLayer>());
        Assert.IsNotNull(provider.GetRequiredService<Codewise.Cli.Shared.Authoring.ApplyArchitectureService>());
        Assert.IsNotNull(provider.GetRequiredService<Codewise.Cli.Shared.Authoring.ApplySystemDesignService>());
    }

    private sealed class TemporaryProject : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"codewise-di-{Guid.NewGuid():N}");

        public TemporaryProject() => Directory.CreateDirectory(Root);

        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
    }
}
