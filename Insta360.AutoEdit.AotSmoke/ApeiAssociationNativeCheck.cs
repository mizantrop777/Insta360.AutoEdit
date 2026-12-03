using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MobileCompat.FlatBuffers;
internal static class ApeiAssociationNativeCheck
{
    internal static int Run(string fixture, bool hero,bool forward=false)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            var input=row.Required("inputs").ArrayItems().Single();
            string targetCategory=forward?"forward_orient":hero?"hero":"doing_highlight";
            var normal=row.Required("normalInputs").ArrayItems().Single(v=>v.Required("category").StringValue()==targetCategory);
            string activity=row.Required("activity").StringValue()!;
            var stored=input.Required("storedView").ArrayItems().Select(v=>v.SingleValue()).ToArray();
            var frames=input.Required("frames").ArrayItems().Select(v=>v.Int32Value()).ToArray();
            int marked=hero?row.Required("orientationFlagCount").Int32Value():forward?row.Required("forwardWeightOneCount").Int32Value():0;
            MobilePanoMainProposal Track(bool apei)
            {
                int id=apei?input.Required("proposalId").Int32Value():normal.Required("proposalId").Int32Value();
                var p=new MobilePanoMainProposal(id,1280,640,30){VideoName="input.insv"};
                int first=apei?frames[0]:normal.Required("begin").Int32Value(),last=apei?frames[^1]:normal.Required("end").Int32Value();
                for(int frame=first;frame<=last;frame++)
                {
                    var pos=p.Append(frame,new(100,200,100,80),"input.insv",3,forward&&!apei?new Dictionary<int,float>{{7,frame-first<marked?1f:0f}}:new Dictionary<int,float>(),false,[],forward:!apei&&hero&&frame-first<marked);
                    if(apei)
                    {
                        var view=(float[])stored.Clone();view[0]=(float)(frame/30d*1000);
                        p.ReplacePositions(p.Positions.Take(p.Positions.Count-1).Append(pos with{StoredRenderView=new MobilePanoStoredRenderView(true,frame,Array.AsReadOnly(view))}));
                    }
                }
                return p;
            }
            int shotId=row.Required("nextShotId").Int32Value();
            var a=new MobilePanoFilterShot(shotId,Track(true),activity,"apei_focus",0,6);
            var b=new MobilePanoFilterShot(normal.Required("id").Int32Value(),Track(false),activity,targetCategory,0,6);
            var native=row.Required("after").ArrayItems().First().Required("apei_focus").ArrayItems().Single();
            bool expected=native.Required("associated").StringValue()==targetCategory;
            bool actual=forward?MobilePanoApeiAssociationRules.CanAssociateForward(a,b):hero?MobilePanoApeiAssociationRules.CanAssociateHero(a,b,row.Required("onChest").BooleanValue()):MobilePanoApeiAssociationRules.HasEnoughOverlap(MobilePanoApeiViewOverlap.Compare(a,b));
            if(expected!=actual)throw new InvalidDataException($"Original association predicate mismatch: case {count}, expected {expected}, actual {actual}.");
            count++;
        }
        if(count!=((hero||forward)?24:32))throw new InvalidDataException("Association fixture count changed.");
        Console.WriteLine($"PASS {count} original whole-ProcessAPEI {(forward?"Forward key7 density/onChest":hero?"Hero orientation/onChest":"Doing overlap/similarity boundary")} predicates; complete pipeline not claimed");return 0;
    }
}
