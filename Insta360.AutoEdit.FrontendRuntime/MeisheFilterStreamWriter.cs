using System.Diagnostics;
using Newtonsoft.Json;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.Templates;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Bounded RGB transport to the owned offscreen Meishe process.
/// One acknowledgement per encoded frame keeps progress and failures truthful.</summary>
public sealed class MeisheFilterStreamWriter:IDualVideoFrameWriter
{
    private readonly MeisheFilterStreamJob _job;
    private readonly CancellationToken _token;
    private Process? _process;private Task<string>? _stderr;private CancellationTokenRegistration _cancellation;
    private int _frames;private bool _finished,_disposed;
    public MeisheFilterStreamWriter(string workerPath,MeisheFilterStreamJob job,CancellationToken token=default)
    {
        _job=job;_token=token;
        if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException("Meishe worker requires Windows.");
        if(!File.Exists(workerPath))throw new FileNotFoundException("Meishe render worker is missing.",workerPath);
        Directory.CreateDirectory(job.WorkDirectory);
        string manifest=Path.Combine(job.WorkDirectory,"stream-job.json");File.WriteAllBytes(manifest,MeisheFilterStreamJobCodec.Write(job));
        var start=new ProcessStartInfo(Path.GetFullPath(workerPath))
        {UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetFullPath(job.WorkDirectory),RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
        start.ArgumentList.Add("--filter-stream");start.ArgumentList.Add(Path.GetFullPath(manifest));
        try
        {
            token.ThrowIfCancellationRequested();_process=Process.Start(start)??throw new InvalidOperationException("Could not start Meishe worker.");
            _stderr=_process.StandardError.ReadToEndAsync();
            _cancellation=token.Register(Kill);
            var ready=ReadMessage();
            if(ready.Event!="ready")throw new InvalidDataException("Meishe worker did not become ready.");
        }
        catch{Dispose();throw;}
    }
    public void WriteRgb24(byte[] rgb24)=>WriteFrame(rgb24,null);
    public void WriteRgb24Pair(byte[] outgoing,byte[] incoming)=>WriteFrame(outgoing,incoming);
    private void WriteFrame(byte[] rgb24,byte[]? second)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);_token.ThrowIfCancellationRequested();
        if(_finished||_frames>=_job.TotalFrames)throw new InvalidOperationException("Meishe stream is already complete.");
        if(rgb24.Length!=checked(_job.Width*_job.Height*3))throw new ArgumentException("Wrong RGB frame size.",nameof(rgb24));
        bool needsPair=(_job.Transitions??[]).Any(t=>t.IncludesFrame(_frames,_job.FrameRate));
        if(needsPair!=(second is not null))throw new InvalidOperationException("Transition frame input count does not match the job timeline.");
        if(second is not null&&second.Length!=rgb24.Length)throw new ArgumentException("Wrong second RGB frame size.",nameof(second));
        try
        {
            _process!.StandardInput.BaseStream.WriteAsync(rgb24,_token).AsTask().WaitAsync(TimeSpan.FromMinutes(2),_token).GetAwaiter().GetResult();
            if(second is not null)_process.StandardInput.BaseStream.WriteAsync(second,_token).AsTask().WaitAsync(TimeSpan.FromMinutes(2),_token).GetAwaiter().GetResult();
            _process.StandardInput.BaseStream.Flush();
        }
        catch(IOException error)
        {
            _token.ThrowIfCancellationRequested();
            // A managed worker emits its precise SDK failure before closing.
            // Preserve it instead of displaying only a broken-pipe message.
            try{ReadMessage();}
            catch(InvalidOperationException){throw;}
            catch(EndOfStreamException){}
            throw new IOException("Meishe worker closed the video stream.",error);
        }
        var ack=ReadMessage();
        if(ack.Event!="frame"||ack.Count!=_frames+1)
            throw new InvalidDataException("Meishe worker frame acknowledgement does not match input.");
        _frames++;
    }
    public void Finish()
    {
        ObjectDisposedException.ThrowIf(_disposed,this);if(_finished)return;
        if(_frames!=_job.TotalFrames)throw new InvalidOperationException("Meishe stream is incomplete.");
        _process!.StandardInput.Close();var done=ReadMessage();
        if(done.Event!="done"||done.Frames!=_frames)
            throw new InvalidDataException("Meishe worker did not finalize all frames.");
        _process.WaitForExitAsync(_token).WaitAsync(TimeSpan.FromSeconds(30),_token).GetAwaiter().GetResult();
        if(_process.ExitCode!=0)throw new InvalidOperationException("Meishe worker exited with code "+_process.ExitCode);
        if(!File.Exists(_job.OutputPath)||new FileInfo(_job.OutputPath).Length==0)throw new InvalidDataException("Meishe worker produced no video.");
        _finished=true;
    }
    private MeisheStreamMessage ReadMessage()
    {
        for(int skipped=0;skipped<256;skipped++)
        {
            _token.ThrowIfCancellationRequested();
            string? line=_process!.StandardOutput.ReadLineAsync(_token).AsTask().WaitAsync(TimeSpan.FromMinutes(2),_token).GetAwaiter().GetResult();
            if(line is null)throw new EndOfStreamException("Meishe worker stopped before acknowledging the stream.");
            if(!line.StartsWith('{'))continue;MeisheStreamMessage message;
            try{message=MeisheStreamMessageCodec.Read(line);}catch(JsonException){continue;}
            if(message.Event is null)continue;
            if(message.Event=="error")
            {string error=message.Message??"Meishe render failed.";throw new InvalidOperationException(error);}
            return message;
        }
        throw new InvalidDataException("Meishe worker returned no stream message.");
    }
    private void Kill()
    {
        try{if(_process is {HasExited:false})_process.Kill(entireProcessTree:true);}catch(InvalidOperationException){}
    }
    public void Dispose()
    {
        if(_disposed)return;_disposed=true;
        if(!_finished)Kill();_cancellation.Dispose();
        if(_process is not null)
        {
            try{_process.WaitForExit(5000);if(_stderr?.IsCompletedSuccessfully==true)File.WriteAllText(Path.Combine(_job.WorkDirectory,"worker-stderr.log"),_stderr.Result);}
            finally{_process.Dispose();_process=null;}
        }
    }
}
