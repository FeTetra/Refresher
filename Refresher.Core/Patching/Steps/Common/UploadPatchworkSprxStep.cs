using System.Reflection;
using Refresher.Core.Accessors;
using Refresher.Core.Patching.Pipelines;
using Refresher.Core.Platform;

namespace Refresher.Core.Patching.Steps.Common;

public class UploadPatchworkSprxStep : Step
{
    public UploadPatchworkSprxStep(Pipeline pipeline) : base(pipeline)
    {}

    public override string Name { get; } = "Uploading Patchwork module";
    public override float Progress { get; protected set; }
    public override Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        PatchAccessor.Try(this, () =>
        {
            const string pluginsFolder = "plugins/";
            const string sprxName = "patchwork.sprx";
            const string sprxNameEmulator = "patchwork-fake-signed.sprx";
            const string sprxPath = pluginsFolder + sprxName;

            this.Pipeline.Accessor!.CreateDirectoryIfNotExists(pluginsFolder);

            if (this.Pipeline.Accessor.FileExists(sprxPath))
                this.Pipeline.Accessor.RemoveFile(sprxPath);
            
            this.Progress = 0.5f;
            
            string localSprxName = this.Pipeline.Accessor is EmulatorPatchAccessor
                ? sprxNameEmulator
                : sprxName;

            /* TODO: Since this code replaces the bit to choose between the embedded prx and a local 
                file, we might want a pipeline that can patch any title with any selected prx module */
            if (File.Exists(localSprxName))
            {
                this.Pipeline.Accessor.UploadFile(localSprxName, sprxPath);
            }
        });

        return Task.CompletedTask;
    }
}