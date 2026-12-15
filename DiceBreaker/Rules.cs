namespace DiceBreaker;
public enum Hand { None, Pair, TwoPair, Triple, SmallStraight, FullHouse, Four, LargeStraight, Yacht }
public readonly record struct HandResult(Hand Kind, string Name, int TwiceMultiplier, int Mask, int Sum)
{
    public int Score => Sum*TwiceMultiplier/2;
    public bool Contains(int index) => (Mask & (1<<index))!=0;
}
public static class HandEvaluator
{
    public static HandResult Evaluate(int[] dice)
    {
        int[] count=new int[7]; foreach(int v in dice) count[v]++;
        int[] groups=Enumerable.Range(1,6).OrderByDescending(v=>count[v]).ThenByDescending(v=>v).ToArray();
        int a=groups[0], b=groups[1], sum=dice.Sum();
        int Mask(Func<int,bool> f) {int m=0;for(int i=0;i<5;i++)if(f(dice[i]))m|=1<<i;return m;}
        HandResult R(Hand h,string n,int mult,int m)=>new(h,n,mult,m,sum);
        int Straight(int len) {for(int start=7-len;start>=1;start--)if(Enumerable.Range(start,len).All(v=>count[v]>0)) {int m=0;for(int v=start;v<start+len;v++)m|=1<<Array.IndexOf(dice,v);return m;}return 0;}
        if(count[a]==5)return R(Hand.Yacht,"야추",12,31);
        int straight=Straight(5);if(straight!=0)return R(Hand.LargeStraight,"라지 스트레이트",9,straight);
        if(count[a]==4)return R(Hand.Four,"포카드",8,Mask(v=>v==a));
        if(count[a]==3&&count[b]==2)return R(Hand.FullHouse,"풀 하우스",7,31);
        straight=Straight(4);if(straight!=0)return R(Hand.SmallStraight,"스몰 스트레이트",6,straight);
        if(count[a]==3)return R(Hand.Triple,"트리플",5,Mask(v=>v==a));
        if(count[a]==2&&count[b]==2)return R(Hand.TwoPair,"투 페어",4,Mask(v=>v==a||v==b));
        if(count[a]==2)return R(Hand.Pair,"원 페어",3,Mask(v=>v==a));
        return R(Hand.None,"노 페어",2,0);
    }
}
public enum Scene { Title, Battle, Shop, Victory, Defeat }
public sealed class Player { public int MaxHp {get;set;}=150; public int Hp {get;set;}=150; public int Shield {get;set;} public int Gold {get;set;} }
public sealed class Boss { public int Hp {get;set;} public int Turn {get;set;}=1; public int NextDamage(StageDef stage)=>Turn%3==0?stage.ChargeAttack:stage.Attack; }
public sealed class Inventory
{
    public Dictionary<ItemId,int> Counts {get;set;}=[];
    public int Count(ItemId id)=>Counts.GetValueOrDefault(id);
    public void Add(ItemId id)=>Counts[id]=Count(id)+1;
    public bool Take(ItemId id){if(Count(id)<=0)return false;Counts[id]--;return true;}
}
public sealed class DiceSet
{
    public int[] Values {get;set;}=[0,0,0,0,0]; public bool[] Selected {get;set;}=new bool[5];
    public int RollsLeft {get;set;}=3; public bool Rolled {get;set;}
    public void Roll(bool all,bool noOne){for(int i=0;i<5;i++)if(all||Selected[i])Values[i]=Random.Shared.Next(noOne?2:1,7);Array.Clear(Selected);Rolled=true;}
}
public sealed class GameState
{
    public Scene Scene {get;set;}=Scene.Battle; public Player Player {get;set;}=new(); public Boss Boss {get;set;}=new(); public Inventory Inventory {get;set;}=new(); public DiceSet Dice {get;set;}=new();
    public int StageIndex {get;set;} public int Turn {get;set;}=1; public ItemId? ActiveItem {get;set;} public int ItemSlot {get;set;}=-1; public int PendingSwap {get;set;} public double PlaySeconds {get;set;}
}
public sealed class BattleSystem
{
    public GameState State {get;private set;}=new(); public StageDef Stage=>GameData.Stage(State.StageIndex); public string Message {get;private set;}="";
    public void Say(string message)=>Message=message;
    public void New(){State=new();State.Boss.Hp=Stage.Hp;Say("Space: 최초 전체 굴리기");}
    public void Restore(GameState state){State=state;Say("저장된 게임을 불러왔습니다.");}
    public void Roll(){var s=State;var d=s.Dice;if(s.PendingSwap!=0){Say("먼저 교체할 주사위를 확정하세요.");return;}if(d.RollsLeft==0){Say("남은 굴리기 기회가 없습니다.");return;}if(d.Rolled&&!d.Selected.Any(v=>v)){Say("리롤할 주사위를 먼저 선택하세요.");return;}d.Roll(!d.Rolled,s.ActiveItem==ItemId.NoOne);d.RollsLeft--;Say("주사위를 굴렸습니다.");}
    public HandResult EffectiveHand()
    {
        var s = State;
        var hand = HandEvaluator.Evaluate(s.Dice.Values);

        if (s.ActiveItem != ItemId.Cracked)
            return hand;

        return hand.Kind switch
        {
            Hand.None => hand with
            { Kind = Hand.Pair, Name = "원 페어", TwiceMultiplier = 3 },
            Hand.Pair => hand with
            { Kind = Hand.TwoPair, Name = "투 페어", TwiceMultiplier = 4 },
            Hand.TwoPair => hand with
            { Kind = Hand.Triple, Name = "트리플", TwiceMultiplier = 5 },
            Hand.Triple => hand with
            { Kind = Hand.SmallStraight, Name = "스몰 스트레이트", TwiceMultiplier = 6 },
            Hand.SmallStraight => hand with
            { Kind = Hand.FullHouse, Name = "풀 하우스", TwiceMultiplier = 7 },
            Hand.FullHouse => hand with
            { Kind = Hand.Four, Name = "포카드", TwiceMultiplier = 8 },
            Hand.Four => hand with
            { Kind = Hand.LargeStraight, Name = "라지 스트레이트", TwiceMultiplier = 9 },
            Hand.LargeStraight => hand with
            { Kind = Hand.Yacht, Name = "야추", TwiceMultiplier = 12 },
            _ => hand
        };
    }

    public int Result(bool attack)
    {
        var s = State;

        if (!s.Dice.Rolled)
            return 0;

        int result = EffectiveHand().Score;

        if (attack && s.ActiveItem == ItemId.Double)
            result *= 2;

        return result;
    }
    public void Use(ItemId id,int slot)
    {
        var s=State;if(s.ActiveItem!=null){Say("한 턴에 아이템은 하나만 사용 가능합니다.");return;}
        if(!s.Dice.Rolled && id!=ItemId.NoOne && id!=ItemId.Soup){Say("최초 굴리기 후 사용하세요.");return;}
        if((id==ItemId.NoOne)&&s.Dice.RollsLeft==0){Say("남은 리롤이 없습니다.");return;}
        if(!s.Inventory.Take(id)){Say("아이템이 없습니다.");return;}s.ActiveItem=id;s.ItemSlot=slot;Say(GameData.Items.First(i=>i.Id==id).Name+" 사용!");
        switch(id){case ItemId.Soup: Heal(s.Player.MaxHp*30/100);break;
            case ItemId.Big:
                s.Dice.Values[slot] = 6;
                Say("대물 주사위: 선택한 주사위의 눈금을 6으로 변경!");
                break;
            case ItemId.Reset:s.Dice.Roll(true,false);break;case ItemId.Swap:s.PendingSwap=Random.Shared.Next(1,7);break;case ItemId.Quantum:
            int old=s.Dice.Values[slot], other=Random.Shared.Next(1,6);if(other>=old)other++;var before=HandEvaluator.Evaluate(s.Dice.Values);s.Dice.Values[slot]=other;var after=HandEvaluator.Evaluate(s.Dice.Values);if((int)after.Kind<(int)before.Kind||after.Kind==before.Kind&&after.Score<before.Score)s.Dice.Values[slot]=old;Say($"양자역학: {old} / {other} 중 {s.Dice.Values[slot]} 선택");break;}
    }
    public void Swap(int slot){var s=State;if(s.PendingSwap==0)return;s.Dice.Values[slot]=s.PendingSwap;s.PendingSwap=0;Say("주사위를 교체했습니다.");}
    private void Heal(int n)=>State.Player.Hp=Math.Min(State.Player.MaxHp,State.Player.Hp+n);
    public void Resolve(bool attack)
    {
        var s=State;if(!s.Dice.Rolled||s.PendingSwap!=0){Say("굴리기 또는 교체를 먼저 완료하세요.");return;}
        bool hit=attack||s.ActiveItem==ItemId.Both, guard=!attack||s.ActiveItem==ItemId.Both;
        int damage=hit?Math.Min(s.Boss.Hp,Result(true)):0;int shield=guard?Result(false):0;
        s.Boss.Hp-=damage;s.Player.Shield=Math.Min(s.Player.MaxHp,s.Player.Shield+shield);
        if(hit&&s.ActiveItem==ItemId.Blood)Heal(damage);
        if(s.Boss.Hp<=0){s.Player.Gold+=Stage.Reward;s.Scene=s.StageIndex==GameData.Table.Stages.Count-1?Scene.Victory:Scene.Shop;Say($"보스 격파! +{Stage.Reward} 골드");return;}
        int received=0,blocked=0;bool skipped=s.ActiveItem==ItemId.Skip;
        if(!skipped){int incoming=s.Boss.NextDamage(Stage);blocked=Math.Min(incoming,s.Player.Shield);s.Player.Shield-=blocked;received=incoming-blocked;s.Player.Hp=Math.Max(0,s.Player.Hp-received);s.Boss.Turn++;}
        Say($"피해 {damage} / 방어막 +{shield} / "+(skipped?"보스 행동 취소":$"방어 {blocked}, HP 피해 {received}"));
        if(s.Player.Hp==0){s.Scene=Scene.Defeat;return;}
        s.Turn++;s.Dice=new();s.ActiveItem=null;s.ItemSlot=-1;
    }
    public void Buy(ItemDef item){if(State.Player.Gold<item.Price){Say("골드가 부족합니다.");return;}State.Player.Gold-=item.Price;State.Inventory.Add(item.Id);Say(item.Name+" 구매 완료");}
    public void NextStage(){var s=State;s.StageIndex++;s.Boss=new(){Hp=Stage.Hp};s.Player.Shield=0;Heal(s.Player.MaxHp*35/100);s.Turn=1;s.Dice=new();s.ActiveItem=null;s.ItemSlot=-1;s.PendingSwap=0;s.Scene=Scene.Battle;Say("새 스테이지! HP 35% 회복");}
}
