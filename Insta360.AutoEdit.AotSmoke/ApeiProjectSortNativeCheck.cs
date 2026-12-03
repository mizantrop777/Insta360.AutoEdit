using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class ApeiProjectSortNativeCheck
{
    internal static int Run(string fixture)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            int id=0;var shots=new List<MobilePanoFilterShot>();
            foreach(var v in row.Required("inputs").ArrayItems())
            {
                var p=new MobilePanoMainProposal(17+id,1280,640,30);
                foreach(int frame in new[]{v.Required("first").Int32Value(),v.Required("last").Int32Value()})p.Append(frame,new(100,200,100,100),"",v.Required("score").SingleValue(),new Dictionary<int,float>(),false,[]);
                shots.Add(new MobilePanoFilterShot(id++,p,"",v.Required("category").StringValue()!,v.Required("priority").Int32Value(),MobilePanoFilterShotCore.Duration(p)){AssociatedCategory=v.Required("associated").StringValue()!});
            }
            var priority=MobilePanoFilterProjectSort.Priority(shots);Equal(row.Required("priorityOrder").ArrayItems().Select(v=>v.Int32Value()),priority.Select(v=>v.Id));
            Equal(row.Required("timeOrder").ArrayItems().Select(v=>v.Int32Value()),MobilePanoFilterProjectSort.Time(priority).Select(v=>v.Id));count++;
        }
        if(count!=96)throw new InvalidDataException("Original project sorter fixture count changed.");
        Console.WriteLine("PASS96original whole project priority+time sorts / APEI-first / associated ranks / ties / unrelated priority and flags");return 0;
    }
    private static void Check(bool value,string message){if(!value)throw new InvalidDataException(message);}
    private static void Same(object expected,object actual)=>Check(ReferenceEquals(expected,actual),"Shared raw-shot identity changed.");
    private static void Equal<T>(T expected,T actual)
    {
        if(expected is System.Collections.IEnumerable left && actual is System.Collections.IEnumerable right && expected is not string)
        {Check(left.Cast<object?>().SequenceEqual(right.Cast<object?>()),"Original collection differs.");return;}
        Check(EqualityComparer<T>.Default.Equals(expected,actual),$"Original value differs: expected={expected}, actual={actual}");
    }
}
