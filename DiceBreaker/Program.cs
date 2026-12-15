namespace DiceBreaker;
internal static class Program
{
    public static void Main(string[] args)
    {
        try{GameData.Load();if(args.Contains("--self-test")){SelfTest.Run();return;}if(!OperatingSystem.IsWindows()){Console.WriteLine("Windows 콘솔에서 실행하세요.");return;}using var terminal=new Terminal();var input=new InputState();var game=new GameApp();FixedLoop.Run(terminal,input,game);}
        catch(Exception e){Console.Error.WriteLine("실행 오류: "+e.Message);Environment.ExitCode=1;}
    }
}
