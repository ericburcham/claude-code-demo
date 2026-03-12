using System.Linq;
using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.Tools.Docker;
using Nuke.Common.Tools.DotNet;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

class Build : NukeBuild
{
    /// Support plugins are available for:
    ///   - JetBrains ReSharper        https://nuke.build/resharper
    ///   - JetBrains Rider            https://nuke.build/rider
    ///   - Microsoft VisualStudio     https://nuke.build/visualstudio
    ///   - Microsoft VSCode           https://nuke.build/vscode

    public static int Main() => Execute<Build>(x => x.AllTests);

    [Parameter("Configuration to build - Default is 'Debug' (local) or 'Release' (server)")]
    readonly Configuration Configuration = IsLocalBuild ? Configuration.Debug : Configuration.Release;

    [Parameter("Docker registry for image tags")]
    readonly string DockerRegistry = "";

    AbsolutePath SourceDirectory => RootDirectory / "src";
    AbsolutePath SolutionFile => SourceDirectory / "MidstreamHub.sln";
    AbsolutePath LocalNuGetDirectory => RootDirectory / "local-nuget";

    string[] SharedPackageProjects =>
    [
        "MidstreamHub.Contracts.Messages",
        "MidstreamHub.Domain.Common",
        "MidstreamHub.Infrastructure.Common",
    ];

    string[] ApiServices =>
    [
        "Contracts",
        "Nominations",
        "Movements",
        "Accounting",
    ];

    Target Clean => _ => _
        .Description("Clean all bin/obj directories under src/")
        .Executes(() =>
        {
            foreach (var dir in SourceDirectory.GlobDirectories("**/bin", "**/obj"))
            {
                dir.DeleteDirectory();
            }
        });

    Target Restore => _ => _
        .Description("Restore NuGet packages")
        .DependsOn(Clean)
        .Executes(() =>
        {
            DotNetRestore(s => s
                .SetProjectFile(SolutionFile));
        });

    Target Compile => _ => _
        .Description("Build the solution")
        .DependsOn(Restore)
        .Executes(() =>
        {
            DotNetBuild(s => s
                .SetProjectFile(SolutionFile)
                .SetConfiguration(Configuration)
                .EnableNoRestore());
        });

    Target Test => _ => _
        .Description("Run unit tests")
        .DependsOn(Compile)
        .Executes(() =>
        {
            DotNetTest(s => s
                .SetProjectFile(SolutionFile)
                .SetConfiguration(Configuration)
                .EnableNoBuild()
                .SetFilter("Category=Unit"));
        });

    Target IntegrationTest => _ => _
        .Description("Run integration tests")
        .DependsOn(Compile)
        .Executes(() =>
        {
            DotNetTest(s => s
                .SetProjectFile(SolutionFile)
                .SetConfiguration(Configuration)
                .EnableNoBuild()
                .SetFilter("Category=Integration"));
        });

    Target AllTests => _ => _
        .Description("Run all tests (unit + integration)")
        .DependsOn(Test, IntegrationTest);

    Target Pack => _ => _
        .Description("Pack shared NuGet packages to local-nuget/")
        .DependsOn(Compile)
        .Executes(() =>
        {
            foreach (var project in SharedPackageProjects)
            {
                var projectPath = SourceDirectory.GlobFiles($"**/{project}/{project}.csproj").FirstOrDefault();
                if (projectPath != null)
                {
                    DotNetPack(s => s
                        .SetProject(projectPath)
                        .SetConfiguration(Configuration)
                        .EnableNoBuild()
                        .SetOutputDirectory(LocalNuGetDirectory));
                }
            }
        });

    Target DockerBuild => _ => _
        .Description("Build Docker images for API services and migration runners")
        .DependsOn(Compile)
        .Executes(() =>
        {
            foreach (var service in ApiServices)
            {
                var serviceSourceDir = SourceDirectory / service;
                if (!serviceSourceDir.DirectoryExists())
                    continue;

                var serviceLower = service.ToLowerInvariant();

                var apiDockerfile = RootDirectory / "Dockerfile.api";
                if (apiDockerfile.FileExists())
                {
                    var apiTag = string.IsNullOrEmpty(DockerRegistry)
                        ? $"midstreamhub-{serviceLower}-api:latest"
                        : $"{DockerRegistry}/midstreamhub-{serviceLower}-api:latest";

                    DockerTasks.DockerBuild(s => s
                        .SetFile(apiDockerfile)
                        .SetBuildArg($"SERVICE_NAME={service}")
                        .SetTag(apiTag)
                        .SetPath(RootDirectory));
                }

                var migrationsDockerfile = RootDirectory / "Dockerfile.migrations";
                if (migrationsDockerfile.FileExists())
                {
                    var migTag = string.IsNullOrEmpty(DockerRegistry)
                        ? $"midstreamhub-{serviceLower}-migrations:latest"
                        : $"{DockerRegistry}/midstreamhub-{serviceLower}-migrations:latest";

                    DockerTasks.DockerBuild(s => s
                        .SetFile(migrationsDockerfile)
                        .SetBuildArg($"SERVICE_NAME={service}")
                        .SetTag(migTag)
                        .SetPath(RootDirectory));
                }
            }
        });
}
