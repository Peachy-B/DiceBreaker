namespace DiceBreaker;
public sealed class GameApp
{
    private readonly BattleSystem battle=new();private bool title=true,options,inventory,help;private int menu,optionIndex,itemIndex,shopIndex,slot;private float flash,hitStop;private string notice="";
    public bool Exit{get;private set;}
    private GameState S=>battle.State;
    private bool Press(InputState input,GameAction action)=>input.WasPressed(action);
    private int Move(InputState input,int index,int count){if(input.Repeat(GameAction.Up))index=(index+count-1)%count;if(input.Repeat(GameAction.Down))index=(index+1)%count;return index;}
    private void Load(){try{battle.Restore(SaveService.Load());title=options=inventory=help=false;slot=0;shopIndex=0;notice="";}catch(Exception e){notice="불러오기 실패: "+e.Message;battle.Say(notice);}}
    public void Update(InputState input,float dt)
    {
        flash=Math.Max(0,flash-dt);hitStop=Math.Max(0,hitStop-dt);
        if(title){menu=Move(input,menu,3);if(Press(input,GameAction.Confirm)){switch(menu){case 0:battle.New();title=false;slot=0;notice="";break;case 1:Load();break;case 2:Exit=true;break;}}return;}
        if(options){optionIndex=Move(input,optionIndex,4);if(Press(input,GameAction.Cancel)||Press(input,GameAction.Pause)){options=false;return;}if(Press(input,GameAction.Confirm)){switch(optionIndex){case 0:options=false;break;case 1:try{SaveService.Save(S);notice="저장 완료";}catch(Exception e){notice="저장 실패: "+e.Message;}break;case 2:Load();break;case 3:title=true;options=inventory=help=false;menu=0;notice="";break;}}return;}
        if(help){S.PlaySeconds+=dt;if(Press(input,GameAction.Cancel)||Press(input,GameAction.Help)||Press(input,GameAction.Confirm))help=false;return;}
        if(S.Scene is Scene.Victory or Scene.Defeat){if(Press(input,GameAction.Confirm)||Press(input,GameAction.Cancel)){title=true;menu=0;}return;}
        if(Press(input,GameAction.Pause)){options=true;optionIndex=0;notice="";return;}
        if(inventory){S.PlaySeconds+=dt;itemIndex=Move(input,itemIndex,GameData.Items.Count);if(Press(input,GameAction.Cancel)||Press(input,GameAction.Inventory)){inventory=false;return;}if(Press(input,GameAction.Confirm)){battle.Use(GameData.Items[itemIndex].Id,slot);inventory=false;flash=.15f;}return;}
        if(Press(input,GameAction.Cancel)){options=true;optionIndex=0;notice="";return;}
        if(Press(input,GameAction.Help)){help=true;return;}
        if(hitStop>0)return;S.PlaySeconds+=dt;
        if(S.Scene==Scene.Shop){shopIndex=Move(input,shopIndex,GameData.Items.Count+1);if(Press(input,GameAction.Confirm)){if(shopIndex==GameData.Items.Count){battle.NextStage();slot=0;shopIndex=0;}else battle.Buy(GameData.Items[shopIndex]);flash=.15f;}return;}
        if(input.Repeat(GameAction.Left))slot=(slot+4)%5;if(input.Repeat(GameAction.Right))slot=(slot+1)%5;
        if(S.PendingSwap!=0){if(Press(input,GameAction.Confirm)||Press(input,GameAction.Toggle))battle.Swap(slot);return;}
        if(Press(input,GameAction.Inventory)){inventory=true;itemIndex=0;return;}
        if(Press(input,GameAction.Toggle)&&S.Dice.Rolled){S.Dice.Selected[slot]=!S.Dice.Selected[slot];return;}
        if(Press(input,GameAction.Roll)){battle.Roll();flash=.13f;return;}
        if(Press(input,GameAction.Attack)||Press(input,GameAction.Guard)){bool valid=S.Dice.Rolled;int old=S.Player.Hp; battle.Resolve(Press(input,GameAction.Attack));if(valid){flash=.20f;hitStop=S.Scene==Scene.Defeat?.3f:old>S.Player.Hp?.08f:0;}return;}
    }
    private static string Bar(int hp,int max,int size=24){int n=(int)Math.Ceiling(size*Math.Clamp(hp/(double)max,0,1));return "["+new string('#',n)+new string('-',size-n)+"]";}
    private static string Time(double seconds)=>$"{(int)seconds/60:00}:{(int)seconds%60:00}";
    private void MenuLine(Terminal t,int y,string label,bool selected,int x=4)=>t.Text(x,y,(selected?"> ":"  ")+label,selected?93:37);
    public void Draw(Terminal t)
    {
        if(title){t.Center(4,"D I C E   B R E A K E R",96);t.Center(6,"다이스 브레이커 - 주사위 턴제 보스 공략",37);string[] names=["새 시작","불러오기","게임 종료"];for(int i=0;i<3;i++)MenuLine(t,11+i*2,names[i],menu==i,t.Width/2-8);t.Center(19,"방향키 / WASD : 이동    Enter : 선택",90);t.Text(2,22,notice,91);return;}
        if(S.Scene is Scene.Victory or Scene.Defeat){t.Center(7,S.Scene==Scene.Victory?"V I C T O R Y":"G A M E   O V E R",S.Scene==Scene.Victory?92:91);t.Center(10,S.Scene==Scene.Victory?"모든 보스를 쓰러뜨렸습니다!":"플레이어가 쓰러졌습니다.");t.Center(13,$"도달 스테이지 {S.StageIndex+1} / 5   플레이 시간 {Time(S.PlaySeconds)}");t.Center(17,"Enter: 타이틀");return;}
        t.Text(2,1,$"DICE BREAKER   STAGE {S.StageIndex+1}/5",96);t.Right(1,"[O 옵션]",93);t.Text(2,2,$"HP {S.Player.Hp}/{S.Player.MaxHp}  SHIELD {S.Player.Shield}  GOLD {S.Player.Gold}  TIME {Time(S.PlaySeconds)}",S.Player.Hp<=30?91:92);
        if(options){t.Center(5,"[ 옵션 ]",93);string[] labels=["재개","저장하기","불러오기","타이틀로"];for(int i=0;i<4;i++)MenuLine(t,8+2*i,labels[i],i==optionIndex,t.Width/2-9);t.Text(2,20,notice,96);t.Text(2,24,"Esc / O: 재개");return;}
        if(help){t.Center(4,"[ 족보 및 전투 도움말 ]",93);string[] h=["노 페어 x1 / 원 페어 x1.5 / 투 페어 x2","트리플 x2.5 / 스몰 스트레이트 x3 (연속 4개)","풀 하우스 x3.5 / 포카드 x4 / 라지 스트레이트 x4.5","야추 x6 (모두 동일) / 전체 눈금 합에 배율 적용","Space: 전체 굴리기 또는 선택 리롤 / X: 선택 토글","좌우: 주사위 이동 / J: 공격 / K: 방어 / I: 인벤토리","방어막은 누적되며 최대 HP까지, 다음 스테이지에서 초기화","보스는 세 번째 행동마다 강공격 / 한 턴에 아이템 하나","깨진 주사위: 스트레이트 중복 눈은 왼쪽 첫 주사위만 포함","Esc 또는 H: 닫기"];for(int i=0;i<h.Length;i++)t.Text(3,7+i,h[i]);return;}
        if(inventory||S.Scene==Scene.Shop){bool shop=!inventory;t.Center(4,shop?"[ 스테이지 클리어 - 상점 ]":"[ 인벤토리 ]",93);for(int i=0;i<GameData.Items.Count;i++){var item=GameData.Items[i];MenuLine(t,6+i,$"{item.Name}  {(shop?$"{item.Price} G  ":"")}보유 {S.Inventory.Count(item.Id)}",i==(shop?shopIndex:itemIndex));}if(shop)MenuLine(t,17,"다음 스테이지 (HP 35% 회복)",shopIndex==GameData.Items.Count);int index=shop?shopIndex:itemIndex;if(index<GameData.Items.Count)t.Text(3,19,GameData.Items[index].Description,96);t.Text(3,21,shop?"Enter: 구매 / 다음 스테이지 선택":"Enter: 사용 / Esc: 닫기");t.Text(3,23,battle.Message,flash>0?97:93);return;}
        var stage=battle.Stage;var d=S.Dice;t.Text(3,4,$"BOSS: {stage.Name}  HP {S.Boss.Hp}/{stage.Hp}",91);t.Text(3,5,Bar(S.Boss.Hp,stage.Hp),91);t.Text(3,7,$"다음 보스 행동: {(S.Boss.Turn%3==0?"강공격":"일반 공격")} {S.Boss.NextDamage(stage)}   TURN {S.Turn}",S.Boss.Turn%3==0?93:37);
        int start=Math.Max(2,(t.Width-49)/2);for(int i=0;i<5;i++){int x=start+i*10;int color=i==slot?93:d.Selected[i]?96:37;string v=d.Rolled?d.Values[i].ToString():"?";t.Text(x,10,"+-------+",color);t.Text(x,11,$"|   {v}   |",color);t.Text(x,12,"+-------+",color);t.Text(x,13,i==slot?"   ^":d.Selected[i]?" SELECT":"",color);if(d.Selected[i]&&i==slot)t.Text(x,14," SELECT",96);}
        t.Text(3,16,$"남은 굴리기: {d.RollsLeft} / 3",96);if(d.Rolled){var hand=HandEvaluator.Evaluate(d.Values);t.Text(3,17,$"합계 {hand.Sum}   {hand.Name} x{hand.TwiceMultiplier/2.0:0.#}   공격 {battle.Result(true)} / 방어 {battle.Result(false)}",92);}else t.Text(3,17,"Space를 눌러 주사위를 굴리세요.");
        if(S.ActiveItem is ItemId id)t.Text(3,18,"사용 아이템: "+GameData.Items.First(i=>i.Id==id).Name,93);
        t.Text(3,20,S.PendingSwap!=0?$"밑장 빼기: {S.PendingSwap} / 좌우 이동 후 Enter로 교체":battle.Message,flash>0?97:93);
        t.Text(3,23,"[Space 굴리기] [X 리롤 선택] [J 공격] [K 방어]",96);t.Text(3,24,"[I 인벤토리] [H 도움말] [O / Esc 옵션]   좌우: 주사위 선택",37);
    }
}
