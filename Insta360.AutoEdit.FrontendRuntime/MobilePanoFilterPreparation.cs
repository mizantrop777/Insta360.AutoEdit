using Insta360.AutoEdit.Core.Services;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterPreparationResult(string PipelineId,string BufferPath,string BufferSha256,
    int ProposalCount,int PositionCount,int InvalidBboxCount,string MainBufferSha256,string ForwardBufferSha256)
{
    [Newtonsoft.Json.JsonIgnore] public IReadOnlyList<MobilePanoMainProposal> Proposals {get;init;}=[];
}
/// <summary>Current JNI AnalyzeConfigPanoEditFilter.nativeSetConfig2eeb250:
/// source-FPS adjustment when larger, Completed, bbox check, Smooth20/2, then
/// hand over the complete map to Parser/Filter. No recording-end padding or
/// Hero/ForwardOrient generation occurs at this input boundary.</summary>
public static class MobilePanoFilterPreparation
{
    public const string PipelineId="mobile-2.34.7-filter-preparation-v1";
    public static async Task<MobilePanoFilterPreparationResult> PrepareAsync(string mainBufferPath,string expectedMainSha256,
        MobilePanoForwardProposalResult forward,double sourceFps,string outputDirectory,IProgress<string>? progress=null,CancellationToken cancellationToken=default)
    {
        return await Task.Run(async()=>
        {
            byte[] main=await File.ReadAllBytesAsync(mainBufferPath,cancellationToken).ConfigureAwait(false);
            string mainSha=Convert.ToHexString(SHA256.HashData(main));
            if(!mainSha.Equals(expectedMainSha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("MAIN buffer changed before Filter.");
            byte[] rawForward=await File.ReadAllBytesAsync(forward.BufferPath,cancellationToken).ConfigureAwait(false);
            if(Convert.ToHexString(SHA256.HashData(rawForward))!=forward.BufferSha256)throw new InvalidDataException("Forward buffer changed before Filter.");
            var inputs=MobilePanoMainBufferReader.ParsePreRender(main).Concat(MobilePanoMainBufferReader.ParsePreRender(rawForward)).ToArray();
            var map=inputs.GroupBy(p=>p.Id).ToDictionary(g=>g.Key,g=>g.Last());
            int[] rates=map.Values.Select(p=>p.FramesPerSecond).Distinct().ToArray();
            if(rates.Length!=1||!double.IsFinite(sourceFps)||sourceFps<=0)throw new InvalidDataException("Inconsistent recording proposal FPS.");
            int desired=checked((int)MathF.Round((float)sourceFps,MidpointRounding.AwayFromZero)),invalid=0;
            foreach(int id in map.Keys.ToArray())
            {
                cancellationToken.ThrowIfCancellationRequested();progress?.Report($"Подготовка фрагмента {id}");var p=map[id];
                if(desired>rates[0])
                {
                    float ratio=(float)desired/rates[0];var replacement=new MobilePanoMainProposal(p.Id,p.SourceWidth,p.SourceHeight,desired)
                    {TrackerId=p.TrackerId,StopStatus=p.StopStatus,VideoName=p.VideoName,OnChest=p.OnChest};
                    replacement.AddPositions(p.Positions.Select(v=>v with{FrameIndex=checked((int)((double)ratio*v.FrameIndex))}));map[id]=p=replacement;
                }
                MobilePanoPreRenderCompletion.Complete(p);
                if(!MobilePanoProposalSmoothing.CheckBboxSize(p)){invalid++;continue;}
                if(MobilePanoProposalSmoothing.Smooth(p,20,2)!=0)throw new InvalidDataException($"Proposal smoothing failed: {id}");
            }
            var proposals=map.Values.OrderBy(p=>p.Id).ToArray();byte[] buffer=MobilePanoMainBufferWriter.Serialize(proposals);cancellationToken.ThrowIfCancellationRequested();
            string directory=Path.GetFullPath(outputDirectory);Directory.CreateDirectory(directory);
            string key=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(PipelineId+mainSha+forward.BufferSha256+desired)));
            string path=Path.Combine(directory,key+".bin"),temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            var result=new MobilePanoFilterPreparationResult(PipelineId,path,Convert.ToHexString(SHA256.HashData(buffer)),proposals.Length,proposals.Sum(p=>p.Positions.Count),invalid,mainSha,forward.BufferSha256){Proposals=proposals};
            try
            {
                await File.WriteAllBytesAsync(temp,buffer,cancellationToken).ConfigureAwait(false);cancellationToken.ThrowIfCancellationRequested();File.Move(temp,path,true);
                await File.WriteAllTextAsync(temp,AnalysisJsonContracts.Serialize(AnalysisJsonContracts.Write(result)),cancellationToken).ConfigureAwait(false);cancellationToken.ThrowIfCancellationRequested();File.Move(temp,path+".json",true);
            }
            finally{if(File.Exists(temp))File.Delete(temp);}
            return result;
        },cancellationToken).ConfigureAwait(false);
    }
}
