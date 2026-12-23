using Refresher.Core.Accessors;
using Refresher.Core.Patching.Pipelines;

namespace Refresher.Core.Patching.Steps.RPCS3;

public class RevertAllEbootsFromBackupsStep : Step
{
    public RevertAllEbootsFromBackupsStep(Pipeline pipeline) : base(pipeline)
    {}
    
    public override string Name { get; } = "Reverting all EBOOTs from backups";
    public override float Progress { get; protected set; }
    public override Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        PatchAccessor.Try(this, () =>
        {
            List<string> games = this.Pipeline.Accessor!.GetDirectoriesInDirectory("game")
                .Where(p => Path.GetFileName(p).Length == "NPUA80662".Length)
                .ToList();

            this.Progress = 0.5f;

            // This would revert non-lbp patches done by Refresher which isn't good but who is doing that
            foreach (string game in games)
            {
                string usrDir = Path.Combine(game, "USRDIR");
                string eboot = Path.Combine(usrDir, "EBOOT.BIN");
                string backup = Path.Combine(usrDir, "EBOOT.BIN.ORIG");

                if (!this.Pipeline.Accessor!.FileExists(backup))
                    continue;

                if (this.Pipeline.Accessor!.FileExists(eboot))
                    this.Pipeline.Accessor.RemoveFile(eboot);

                this.Pipeline.Accessor.CopyFile(backup, eboot);
            }
        });

        this.Progress = 1.0f;
        return Task.CompletedTask;
    }
}