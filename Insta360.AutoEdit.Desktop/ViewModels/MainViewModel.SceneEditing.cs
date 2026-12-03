using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.Desktop.ViewModels;
public sealed partial class MainViewModel
{
    public async Task MoveSelectedClipAsync(int offset)
    {
        if(!HasRenderedMontage){MoveSelectedClip(offset);return;}
        if(offset is not (-1 or 1)||offset<0&&!CanMoveClipEarlier||offset>0&&!CanMoveClipLater)return;
        await EditGeneratedSceneAsync(offset,false);
    }
    public async Task RemoveSelectedClipAsync()
    {
        if(!HasRenderedMontage){RemoveSelectedClip();return;}
        if(!CanEditClip)return;
        await EditGeneratedSceneAsync(0,true);
    }
    private async Task EditGeneratedSceneAsync(int offset,bool deleting)
    {
        if(_activeMontage is null||_montageSource is null||SelectedClip is null)return;
        var before=_activeMontage;var template=_activeTemplate;int index=SelectedGeneratedIndex;
        var selected=Media.FirstOrDefault(m=>m.Bundle?.RecordingKey==_montageSource.RecordingKey)??throw new InvalidOperationException("Исходная запись недоступна.");
        int selectedUiIndex=PlanClips.IndexOf(SelectedClip);bool completed=false;
        StopPreview();BeginOperation();var operation=_operation!;WorkspaceStage=AutoEditWorkspaceStage.Synthesizing;SynthesisProgress=0;
        try
        {
            Stage="Подготовка монтажа";Status=deleting?"Удаление сцены…":"Изменение порядка сцен…";
            MobileAutoFrameTimeline timeline;
            if(deleting&&index==-1&&template?.StartVideo is not null)
            {
                timeline=before;template=template.DeleteIntro(timeline);
            }
            else
            {
                var edit=await Task.Run(()=>deleting?MobileAutoFrameSceneEditing.Delete(before.Movie,before.Movie.Shots[index].FineShotId):
                    MobileAutoFrameSceneEditing.Move(before.Movie,index,index+offset),operation.Token);
                if(edit.Status!=0)throw new InvalidDataException($"Не удалось изменить сцену ({edit.Status}).");
                timeline=MobileAutoFrameTimeline.CreateFinal(edit.Movie);
                template=deleting?template?.Reapply(timeline):template?.Reorder(before,timeline);
            }
            operation.Token.ThrowIfCancellationRequested();
            var options=MediaSdkOptions.Discover() with{FrameWorkspaceDirectory=Path.Combine(ApplicationStoragePaths.Work,"scene-edit",Guid.NewGuid().ToString("N"))};
            await PrepareMontagePreviewAsync(selected,timeline,options,operation.Token,template,_montageAnalysisRevision);
            Stage="Монтаж готов";Status=deleting?"Сцена удалена из монтажа":"Порядок сцен изменён";completed=true;
        }
        catch(OperationCanceledException){Status="Изменение монтажа отменено";}
        catch(Exception error){Status=error.Message;}
        finally{EndOperation();WorkspaceStage=AutoEditWorkspaceStage.Editor;RaisePlanState();}
        if(completed&&PlanClips.Count>0)
        {
            // applySwap explicitly restores the new clip start plus one output
            // frame. Delete has no restoreToClipIndex in the mobile ViewModel.
            int restore=deleting?0:Math.Clamp(selectedUiIndex+offset,0,PlanClips.Count-1);
            await SelectClipAsync(PlanClips[restore]);
            if(!deleting)await SeekPreviewAsync(PlanClips[restore].Clip.TimelineStart.TotalSeconds+1d/30);
        }
    }
}
