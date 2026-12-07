using Refresher.Core.Patching.Pipelines;
using System.Net;
using System.Security.Cryptography;

namespace Refresher.Core.Patching.Steps.Common;

public class UpdatePatchworkModuleStep : Step
{
    public UpdatePatchworkModuleStep(Pipeline pipeline) : base(pipeline)
    {}
    
    public override string Name { get; } = "Downloading latest Patchwork SPRX module";
    public override float Progress { get; protected set; }

    private readonly int PatchworkMajor = 0;
    private readonly int PatchworkMinor = 0;

    private readonly string UpdateServerUrl = "http://127.0.0.1:8000";
    
    public override Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        HttpClient httpClient = new();
        HttpRequestMessage request = new() {
            Method = HttpMethod.Get,
            RequestUri = new($"{UpdateServerUrl}/ps3-update"),
        };
        request.Headers.Add("X-Patchwork-Client-Version", $"{PatchworkMajor}.{PatchworkMinor}");

        HttpResponseMessage response = httpClient.Send(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            this.Fail("Update server indicated failiure");
            return Task.CompletedTask;
        }

        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return Task.CompletedTask;
        }

        this.Progress = 0.5f;

        if (response.StatusCode == HttpStatusCode.OK)
        {   
            Stream responseStream = response.Content.ReadAsStream(cancellationToken);
            Stream outputFile = File.Create("patchwork.sprx");
            responseStream.CopyTo(outputFile);
            outputFile.Position = 0;

            string fileHash = Convert.ToHexString(SHA256.HashData(outputFile));
            if (!response.Headers.TryGetValues("X-Patchwork-Sprx-Hash", out IEnumerable<string>? responseHash))
            {
                this.Fail("Could not read response hash");
                return Task.CompletedTask;
            }

            if (!string.Equals(fileHash, responseHash.First(), StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine(fileHash);
                Console.WriteLine(responseHash.First());
                this.Fail("The hash of the downloaded file did not match");
                return Task.CompletedTask;
            }
            
        }

        return Task.CompletedTask;
    }
}
