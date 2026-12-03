namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original libc++ int/sharedProposal map order at load factor1.
/// Hero consumes this order before its stable segment sort. Duplicate assignment
/// retains the existing node, and rehash moves nodes using the native bucket runs.</summary>
public sealed class MobilePanoNativeIntMapOrder
{
    private readonly LinkedList<int> _order=new();
    private readonly HashSet<int> _keys=[];
    private readonly Dictionary<int,LinkedListNode<int>> _first=[];
    public int BucketCount {get;private set;}
    private int Bucket(int key)=>checked((int)(unchecked((ulong)(long)key)%(uint)BucketCount));
    private static bool Power(int n)=>n>2&&(n&(n-1))==0;
    private static int Buckets(int n)
    {
        if(n==1)return 2;if(Power(n))return n;
        if(n<2)return 0;
        for(int candidate=n;;candidate++)
        {
            bool prime=true;for(int divisor=2;divisor<=candidate/divisor;divisor++)if(candidate%divisor==0){prime=false;break;}
            if(prime)return candidate;
        }
    }
    private void Rehash(int count)
    {
        BucketCount=Buckets(count);_first.Clear();var nodes=new List<LinkedListNode<int>>();
        for(var node=_order.First;node is not null;node=node.Next)nodes.Add(node);
        if(nodes.Count==0)return;
        int previousBucket=Bucket(nodes[0].Value);_first.Add(previousBucket,nodes[0]);
        foreach(var node in nodes.Skip(1))
        {
            int bucket=Bucket(node.Value);
            if(bucket==previousBucket)continue;
            if(!_first.TryGetValue(bucket,out var first)){_first.Add(bucket,node);previousBucket=bucket;}
            else{_order.Remove(node);_order.AddBefore(first,node);_first[bucket]=node;}
        }
    }
    public void Insert(int key)
    {
        if(_keys.Contains(key))return;
        if(_keys.Count+1>BucketCount)Rehash(Math.Max(2*BucketCount+(Power(BucketCount)?0:1),_keys.Count+1));
        int bucket=Bucket(key);LinkedListNode<int> node;
        if(_first.TryGetValue(bucket,out var first))node=_order.AddBefore(first,key);else node=_order.AddFirst(key);
        _first[bucket]=node;_keys.Add(key);
    }
    public IReadOnlyList<int> Snapshot()=>Array.AsReadOnly(_order.ToArray());
    public static IReadOnlyList<int> ForInsertions(IEnumerable<int> keys)
    {var map=new MobilePanoNativeIntMapOrder();foreach(int key in keys)map.Insert(key);return map.Snapshot();}
}
