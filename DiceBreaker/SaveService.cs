using System.Text.Json;
namespace DiceBreaker;
public static class SaveService
{
    public static string PathName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DiceBreaker","save.json");
    public static void Save(GameState state){Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);string temp=PathName+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(state,GameData.Options));File.Move(temp,PathName,true);}
    public static GameState Load(){var s=JsonSerializer.Deserialize<GameState>(File.ReadAllText(PathName),GameData.Options)??throw new InvalidDataException("빈 저장 파일");if(s.StageIndex<0||s.StageIndex>=GameData.Table.Stages.Count||s.Scene is not (Scene.Battle or Scene.Shop)||s.Player.MaxHp<=0||s.Player.Hp<=0||s.Player.Hp>s.Player.MaxHp||s.Player.Shield<0||s.Player.Shield>s.Player.MaxHp||s.Player.Gold<0||s.Dice.Values.Length!=5||s.Dice.Selected.Length!=5||s.Dice.Values.Any(v=>s.Dice.Rolled?v<1||v>6:v!=0)||s.Dice.RollsLeft<0||s.Dice.RollsLeft>3||s.Boss.Hp<0||s.Boss.Turn<1||s.Turn<1||s.PendingSwap<0||s.PendingSwap>6||s.ItemSlot< -1||s.ItemSlot>4||s.Inventory.Counts.Any(p=>!Enum.IsDefined(p.Key)||p.Value<0)||s.ActiveItem is ItemId item&&!Enum.IsDefined(item))throw new InvalidDataException("저장 데이터가 올바르지 않습니다.");return s;}
}
