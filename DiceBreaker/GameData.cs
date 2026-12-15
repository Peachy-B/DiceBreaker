using System.Text.Json;
using System.Text.Json.Serialization;
namespace DiceBreaker;
public sealed class StageDef
{
    public int Stage {get;set;} public string Name {get;set;} = ""; public int TargetSeconds {get;set;}
    public int Hp {get;set;} public int Attack {get;set;} public int ChargeAttack {get;set;} public int Reward {get;set;}
}
public sealed class StageTable { public int TargetMinutes {get;set;} public List<StageDef> Stages {get;set;} = []; }
public enum ItemId { Cracked, Double, NoOne, Both, Skip, Soup, Big, Reset, Swap, Quantum, Blood }
public sealed class ItemDef { public ItemId Id {get;set;} public string Name {get;set;}=""; public int Price {get;set;} public string Description {get;set;}=""; }
public static class GameData
{
    public static JsonSerializerOptions Options {get;} = new() { PropertyNamingPolicy=JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive=true, UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow, WriteIndented=true, Converters={new JsonStringEnumConverter()} };
    public static StageTable Table {get;private set;} = new();
    public static List<ItemDef> Items {get;private set;} = [];
    public static StageDef Stage(int index) => Table.Stages[index];
    public static void Load()
    {
        T Read<T>(string name) where T : class => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"data",name)),Options) ?? throw new InvalidDataException(name);
        Table=Read<StageTable>("stages.json"); Items=Read<List<ItemDef>>("items.json");
        if(Table.Stages.Count!=5 || Table.TargetMinutes<=0 || Table.Stages.Select((s,i)=>s.Stage==i+1 && s.Hp>0 && s.Attack>0 && s.ChargeAttack>0 && s.Reward>=0 && s.TargetSeconds>0).Any(ok=>!ok) || Table.Stages.Sum(s=>s.TargetSeconds)!=Table.TargetMinutes*60) throw new InvalidDataException("stages.json 값 확인");
        if(Items.Count!=Enum.GetValues<ItemId>().Length || Items.Select(i=>i.Id).Distinct().Count()!=Items.Count || Items.Any(i=>!Enum.IsDefined(i.Id)||i.Price<=0||string.IsNullOrWhiteSpace(i.Name))) throw new InvalidDataException("items.json 값 확인");
    }
}
