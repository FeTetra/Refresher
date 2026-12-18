using Refresher.Core.Patching.Pipelines;
using PatchGenerator;
using System.Reflection;
using Refresher.Core.Accessors;

namespace Refresher.Core.Patching.Steps.RPCS3;

public class InstallRPCS3PatchConfigStep : Step 
{
    public InstallRPCS3PatchConfigStep(Pipeline pipeline) : base(pipeline)
    {}

    public override string Name { get; } = "Generating Patchwork RPCS3 patch configuration";
    public override float Progress { get; protected set; }

    private List<PatchworkServer> _server = new();
    private List<PatchworkGameConfig> _gameDefs = [];

    public override Task ExecuteAsync(CancellationToken cancellationToken)
    {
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

        // In the future maybe we can find a way to add more servers, but for now this will just have to be awkward
        _server.Add(server);

        this.Progress = 0.33f;

        PatchFile patchFile = GeneratePatches();

        this.Progress = 0.66f;

        InstallPatch(patchFile);

        this.Progress = 1.0f;

        return Task.CompletedTask;
    }

    private PatchFile GeneratePatches()
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        string rpcs3ResourcePath = "Refresher.Core.Resources.rpcs3";

        // This sucks
        IEnumerable<string> lbpdefsResources = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith($"{rpcs3ResourcePath}.lbpdefs", StringComparison.Ordinal));

        foreach (string resource in lbpdefsResources)
        {
            StreamReader gameConfigStream = new StreamReader(
                assembly.GetManifestResourceStream(resource)!);
            this._gameDefs.Add(PatchworkGameConfig.From(gameConfigStream.ReadToEnd()));
        }

        using Stream prxStream = assembly.GetManifestResourceStream($"{rpcs3ResourcePath}.patchwork.prx")!;
        return PatchFile.From(prxStream, this._gameDefs, this._server);
    }

    private void InstallPatch(PatchFile patchFile)
    {
        PatchAccessor.Try(this, () => {
            using Stream outputFile = this.Pipeline.Accessor!
                .OpenWrite("../patches/patchwork_patch.yml"); // :nails:
            patchFile.WriteTo(outputFile);
        });
    }
}
