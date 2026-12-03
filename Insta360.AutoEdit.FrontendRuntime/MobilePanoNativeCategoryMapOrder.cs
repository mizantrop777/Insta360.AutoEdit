namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original 2.34.7 libc++ category/sharedShot map order at load factor1.
/// Hashes below are original node hashes for the fixed CategoryOrder domain.
/// ProcessAPEI consumes this order before association tie selection. Duplicate assignment
/// retains the existing node, and rehash moves nodes using the native bucket runs.</summary>
public sealed class MobilePanoNativeCategoryMapOrder
{
    private static readonly IReadOnlyDictionary<string,ulong> Hashes=new Dictionary<string,ulong>(StringComparer.Ordinal)
    {
        ["hero"]=0xaae15f878fef2413UL,
        ["forward_orient"]=0x5c2bdabd2e6d1db2UL,
        ["main_role_and_partners"]=0x8cecb073e8e1ceefUL,
        ["baby_kid"]=0xcce0f9116746bdf7UL,
        ["baby_kid_interaction"]=0x67d70cf9276051eeUL,
        ["animal"]=0x1c1906506e9a73dbUL,
        ["animal_interaction"]=0x930328e2269b2733UL,
        ["doing_highlight"]=0xc0f9ebd95eb8c400UL,
        ["special_building"]=0x8bcbc87538e8227aUL,
        ["landscape"]=0xba39284073a24730UL,
        ["cutted_forward"]=0x84ffa1bfefd6a84dUL,
        ["other"]=0xa5d04bac4b3515d6UL,
        ["scene"]=0xda369300415ff5fbUL,
        ["apei_focus"]=0xd221afadc4a1287dUL,
        ["apei_landscape"]=0x51e8b20deb1735cdUL,
    };
    public static ulong Hash(string key)=>Hashes.TryGetValue(key,out ulong hash)?hash:throw new ArgumentException("Unknown original category hash: "+key,nameof(key));
    private readonly LinkedList<string> _order=new();
    private readonly HashSet<string> _keys=new(StringComparer.Ordinal);
    private readonly Dictionary<int,LinkedListNode<string>> _first=[];
    public int BucketCount {get;private set;}
    private int Bucket(string key)=>checked((int)(Hash(key)%(uint)BucketCount));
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
        BucketCount=Buckets(count);_first.Clear();var nodes=new List<LinkedListNode<string>>();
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
    public void Insert(string key)
    {
        if(_keys.Contains(key))return;
        if(_keys.Count+1>BucketCount)Rehash(Math.Max(2*BucketCount+(Power(BucketCount)?0:1),_keys.Count+1));
        int bucket=Bucket(key);LinkedListNode<string> node;
        if(_first.TryGetValue(bucket,out var first))node=_order.AddBefore(first,key);else node=_order.AddFirst(key);
        _first[bucket]=node;_keys.Add(key);
    }
    public MobilePanoNativeCategoryMapOrder Copy()
    {
        var map=new MobilePanoNativeCategoryMapOrder{BucketCount=BucketCount};
        foreach(string key in _order)
        {
            var node=map._order.AddLast(key);map._keys.Add(key);map._first.TryAdd(map.Bucket(key),node);
        }
        return map;
    }
    public bool Remove(string key)
    {
        if(!_keys.Contains(key))return false;
        var node=_order.Find(key)!;int bucket=Bucket(key);
        if(ReferenceEquals(_first[bucket],node))
        {
            var next=node.Next;
            if(next is not null&&Bucket(next.Value)==bucket)_first[bucket]=next;
            else _first.Remove(bucket);
        }
        _order.Remove(node);_keys.Remove(key);return true;
    }
    public IReadOnlyList<string> Snapshot()=>Array.AsReadOnly(_order.ToArray());
    public static IReadOnlyList<string> ForInsertions(IEnumerable<string> keys)
    {var map=new MobilePanoNativeCategoryMapOrder();foreach(string key in keys)map.Insert(key);return map.Snapshot();}
}
