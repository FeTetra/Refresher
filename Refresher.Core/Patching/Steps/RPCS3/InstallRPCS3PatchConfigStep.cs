using Refresher.Core.Patching.Pipelines;
using PatchGenerator;
using System.Reflection;
using Refresher.Core.Accessors;
using FluentFTP;
using SPRXPatcher.Elf;

namespace Refresher.Core.Patching.Steps.RPCS3;

public class InstallRPCS3PatchConfigStep : Step 
{
    public InstallRPCS3PatchConfigStep(Pipeline pipeline) : base(pipeline)
    {}

    public override string Name { get; } = "Generating Patchwork RPCS3 patch configuration";
    public override float Progress { get; protected set; }

    public override Task ExecuteAsync(CancellationToken cancellationToken)
    {
        List<PatchworkServer> servers = [];
        List<PatchworkGameConfig> games = [];
        PatchworkJoinKeyConfig joinKey;

        if (string.IsNullOrEmpty(this.UserInputs.EnteredServerUrl))
            return this.Fail("You didn't specify the server URL to patch to! \n\nPatch was cancelled.");

        PatchworkServer server = new();

        if (this.Pipeline.AutoDiscover != null)
        {
            server.Name = this.Pipeline.AutoDiscover.ServerBrand;
            server.Description = this.Pipeline.AutoDiscover.ServerDescription;
            server.CustomDigest = this.Pipeline.AutoDiscover?.UsesCustomDigestKey ?? false
                ? "CustomServerDigest" : null;
        } 
        else
        {
            server.Name = $"LBP Custom Server: {this.UserInputs.EnteredServerUrl}"; // shrug
            server.Description = "No description provided";
            server.CustomDigest = null;
        }

        server.Owner = "Hugespaceship Team"; // TODO: Maybe we should have a server owner field in AutoDiscover
        server.PrimaryUrl = this.UserInputs.EnteredServerUrl;

        joinKey.EnableJoinKey = this.UserInputs.EnableJoinKey;
        joinKey.JoinKey = this.UserInputs.EnteredJoinKey;

        // In the future maybe we can find a way to add more servers, but since
        // the generator expects this it will just have to be awkward for now
        servers.Add(server);

        this.Progress = 0.33f;

        PatchFile? patchFile = GeneratePatches(games, servers, joinKey);
        if (patchFile == null)
            return this.Fail($"A resource for {this.Pipeline.Accessor?.GetType().Name} is missing from this build! " +
                $"Please tell a developer on Discord/GitHub! \n\nPatch was cancelled.");

        this.Progress = 0.66f;

        this.InstallPatch(patchFile.Value);

        this.Progress = 1.0f;

        return Task.CompletedTask;
    }

    private static PatchFile? GeneratePatches
    (
        List<PatchworkGameConfig> games, 
        List<PatchworkServer> servers, 
        PatchworkJoinKeyConfig? joinKey
    )
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        string rpcs3ResourcePath = "Refresher.Core.Resources.rpcs3";

        // This sucks
        IEnumerable<string> lbpdefsResources = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith($"{rpcs3ResourcePath}.lbpdefs", StringComparison.Ordinal));

        foreach (string resource in lbpdefsResources)
        {
            StreamReader gameConfigStream = new(
                assembly.GetManifestResourceStream(resource)!);
            if (gameConfigStream == null)
                return null;

            games.Add(PatchworkGameConfig.From(gameConfigStream.ReadToEnd()));
        }

        using Stream prxStream = assembly.GetManifestResourceStream($"{rpcs3ResourcePath}.patchwork.prx")!;
        if (prxStream == null)
            return null;

        return PatchFile.From(prxStream, games, servers, joinKey);
    }

    private void InstallPatch(PatchFile patchFile)
    {
        PatchAccessor.Try(this, () => {
            string patchPath = "../patches/patchwork_patch.yml";

            if (this.Pipeline.Accessor!.FileExists(patchPath))
                this.Pipeline.Accessor!.RemoveFile(patchPath);

            using Stream outputFile = 
                this.Pipeline.Accessor!.OpenWrite(patchPath); // :nails:
            patchFile.WriteTo(outputFile);
        });
    }
}
