using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class CategoryMapOrderNativeCheck
{
    internal static int RunErase(string fixture)
    {
        int count=0,snapshots=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            var map=new MobilePanoNativeCategoryMapOrder();
            foreach(var step in row.Required("steps").ArrayItems())
            {
                var operation=step.Required("operation");string key=operation.Required("key").StringValue()!;
                if(operation.Required("op").StringValue()=="insert")map.Insert(key);else map.Remove(key);
                if(map.BucketCount!=step.Required("bucketCount").Int32Value()||!step.Required("order").ArrayItems().Select(v=>v.StringValue()!).SequenceEqual(map.Snapshot()))throw new InvalidDataException($"Native category erase/rehash differs atcase{count}/snapshot{snapshots}");snapshots++;
            }
            count++;
        }
        if(count!=50||snapshots!=858)throw new InvalidDataException("Original category operation fixture count changed.");
        Console.WriteLine("PASS50original category insert/erase/reinsert sequences /858intermediate snapshots");return 0;
    }
    internal static int Run(string fixture)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(fixture));int count=0;
        foreach(var hash in root.Required("hashes").ObjectProperties())
        {
            ulong expected=ulong.Parse(hash.Value.StringValue()![2..],System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture);
            if(expected!=MobilePanoNativeCategoryMapOrder.Hash(hash.Name))throw new InvalidDataException("Original category hash differs.");
        }
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var map=new MobilePanoNativeCategoryMapOrder();foreach(var key in row.Required("insertions").ArrayItems())map.Insert(key.StringValue()!);
            if(map.BucketCount!=row.Required("bucketCount").Int32Value()||!row.Required("order").ArrayItems().Select(v=>v.StringValue()!).SequenceEqual(map.Snapshot()))throw new InvalidDataException($"Native category map order differs atcase{count}");count++;
        }
        if(count!=50)throw new InvalidDataException("Expected50original category maps.");
        Console.WriteLine("PASS50original category maps / all15nodehashes / rehash / duplicate / permutation / subset");return 0;
    }
}
