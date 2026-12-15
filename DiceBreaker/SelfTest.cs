namespace DiceBreaker;
public static class SelfTest
{
    private static void Check(bool value,string name){if(!value)throw new InvalidOperationException("테스트 실패: "+name);}
    public static void Run(){var tests=new (int[],Hand,int)[]{([1,2,3,5,6],Hand.None,17),([2,2,3,5,6],Hand.Pair,27),([2,2,5,5,6],Hand.TwoPair,40),([3,3,3,5,6],Hand.Triple,50),([1,2,3,4,6],Hand.SmallStraight,48),([4,4,4,6,6],Hand.FullHouse,84),([5,5,5,5,2],Hand.Four,88),([2,3,4,5,6],Hand.LargeStraight,90),([6,6,6,6,6],Hand.Yacht,180)};foreach(var (dice,kind,score) in tests){var result=HandEvaluator.Evaluate(dice);Check(result.Kind==kind&&result.Score==score,kind.ToString());}var b=new BattleSystem();b.New();b.Roll();Check(b.State.Dice.RollsLeft==2&&b.State.Dice.Rolled,"최초 굴리기");b.Roll();Check(b.State.Dice.RollsLeft==2,"선택 없는 리롤");b.State.Dice.Selected[0]=true;b.Roll();Check(b.State.Dice.RollsLeft==1,"선택 리롤");b.State.Dice.Values=[6,6,6,6,6];b.State.Inventory.Add(ItemId.Double);b.Use(ItemId.Double,0);Check(b.Result(true)==360,"더블");b.Resolve(true);Check(b.State.Scene==Scene.Shop,"보스 처치");b.NextStage();Check(b.State.StageIndex==1&&b.State.Dice.RollsLeft==3,"다음 스테이지");Console.WriteLine("Self-test PASS");}
}
