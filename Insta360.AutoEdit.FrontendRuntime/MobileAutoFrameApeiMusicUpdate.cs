using System.Globalization;
using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original UniTransResult.UpdateApeiUnitrans366fa10: rebuild camera
/// states from every retained PanoRenderView, ordinal timing and adjacent linear
/// edges. Object states, source interval, speed and other animation data stay intact.</summary>
internal static class MobileAutoFrameApeiMusicUpdate
{
    internal static JToken Update(JToken animation,MobilePanoMainProposal proposal)
    {
        var result=(JObject)animation.DeepClone();var states=new JArray();var transitions=new JArray();int count=proposal.Positions.Count;
        for(int i=0;i<count;i++)
        {
            var view=proposal.Positions[i].StoredRenderView;
            IReadOnlyList<float> fields=view?.FloatFields1To7??new float[]{-1,-1,-1,-1,-1,-1,-1};
            if(fields.Count!=7)throw new InvalidDataException("Stored PanoRenderView requires seven float slots.");
            string id="id"+(i+1).ToString(CultureInfo.InvariantCulture);
            // Native copies slot7 into camera.roll; slot4 is not used here.
            states.Add(new JObject{["camera_id"]=id,["timeRatio"]=count==1?JValue.CreateNull():new JValue((double)((float)i/(count-1))),
                ["pitch"]=(double)fields[1],["yaw"]=(double)fields[2],["roll"]=(double)fields[6],["fov"]=(double)fields[4],["distance"]=(double)fields[5]});
            if(i<count-1)transitions.Add(new JObject{["fromState"]=id,["toState"]="id"+(i+2).ToString(CultureInfo.InvariantCulture),["bezierCubic"]=new JArray(.5,.5,.5,.5)});
        }
        // Native ToJson leaves empty vector properties null, including a singleton having no edges.
        result["cameraStates"]=count==0?JValue.CreateNull():states;result["cameraTransitions"]=count<=1?JValue.CreateNull():transitions;return result;
    }
}