using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
namespace DiceBreaker;
internal static class Native
{
    [DllImport("kernel32.dll",SetLastError=true)] internal static extern IntPtr GetStdHandle(int n);
    [DllImport("kernel32.dll",SetLastError=true)] internal static extern bool GetConsoleMode(IntPtr h,out uint mode);
    [DllImport("kernel32.dll",SetLastError=true)] internal static extern bool SetConsoleMode(IntPtr h,uint mode);
    [DllImport("kernel32.dll",SetLastError=true)] internal static extern bool GetNumberOfConsoleInputEvents(IntPtr h,out uint count);
    [DllImport("kernel32.dll",EntryPoint="ReadConsoleInputW",SetLastError=true)] internal static extern bool ReadConsoleInput(IntPtr h,[Out] InputRecord[] records,uint length,out uint read);
    [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
    [DllImport("winmm.dll")] internal static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")] internal static extern uint timeEndPeriod(uint period);
    [StructLayout(LayoutKind.Explicit,Size=20)] internal struct InputRecord { [FieldOffset(0)] public ushort Type; [FieldOffset(4)] public int KeyDown; [FieldOffset(10)] public ushort VirtualKey; [FieldOffset(4)] public int Focus; }
}
public enum GameAction { Left,Right,Up,Down,Confirm,Cancel,Roll,Toggle,Attack,Guard,Inventory,Pause,Help }
public sealed class InputState
{
    private readonly Dictionary<int,GameAction> bindings=[];
    private readonly HashSet<int> keys=[];
    private readonly HashSet<GameAction> down=[],pressed=[],released=[];
    private readonly Dictionary<GameAction,float> held=[],previous=[];
    private readonly IntPtr input=Native.GetStdHandle(-10);
    public InputState(){Bind(GameAction.Left,0x25,0x41);Bind(GameAction.Right,0x27,0x44);Bind(GameAction.Up,0x26,0x57);Bind(GameAction.Down,0x28,0x53);Bind(GameAction.Confirm,0x0D);Bind(GameAction.Cancel,0x1B);Bind(GameAction.Roll,0x20);Bind(GameAction.Toggle,0x58);Bind(GameAction.Attack,0x4A);Bind(GameAction.Guard,0x4B);Bind(GameAction.Inventory,0x49);Bind(GameAction.Pause,0x4F);Bind(GameAction.Help,0x48);}
    public void Bind(GameAction action,params int[] virtualKeys){foreach(int key in virtualKeys)bindings[key]=action;}
    public void Update(float dt)
    {
        pressed.Clear();released.Clear();var old=new HashSet<GameAction>(down);
        var records=new Native.InputRecord[64];
        while(Native.GetNumberOfConsoleInputEvents(input,out uint n)&&n>0&&Native.ReadConsoleInput(input,records,Math.Min(n,64u),out uint read)&&read>0)
        {
            for(int i=0;i<read;i++){var r=records[i];if(r.Type==16&&r.Focus==0){keys.Clear();continue;}if(r.Type==1&&r.KeyDown!=0&&bindings.TryGetValue(r.VirtualKey,out var a)&&keys.Add(r.VirtualKey)&&!old.Contains(a))pressed.Add(a);}
        }
        keys.RemoveWhere(k=>(Native.GetAsyncKeyState(k)&0x8000)==0);down.Clear();foreach(int k in keys)down.Add(bindings[k]);
        foreach(var a in Enum.GetValues<GameAction>()){if(old.Contains(a)&&!down.Contains(a)||pressed.Contains(a)&&!down.Contains(a))released.Add(a);previous[a]=held.GetValueOrDefault(a);held[a]=down.Contains(a)?(old.Contains(a)?previous[a]+dt:dt):0;}
    }
    public bool IsDown(GameAction a)=>down.Contains(a);public bool WasPressed(GameAction a)=>pressed.Contains(a);public bool WasReleased(GameAction a)=>released.Contains(a);public float HeldTime(GameAction a)=>held.GetValueOrDefault(a);
    public bool Repeat(GameAction a,float delay=.18f,float interval=.06f){if(WasPressed(a))return true;float t=HeldTime(a),p=previous.GetValueOrDefault(a);return IsDown(a)&&t>=delay&&(p<delay||(int)((t-delay)/interval)>(int)((p-delay)/interval));}
    public Vector2 MoveAxis(){var v=new Vector2((IsDown(GameAction.Right)?1:0)-(IsDown(GameAction.Left)?1:0),(IsDown(GameAction.Down)?1:0)-(IsDown(GameAction.Up)?1:0));return v.LengthSquared()>1?Vector2.Normalize(v):v;}
}
public static class TextWidth
{
    public static int Of(char c)=>c>=0x1100&&c<=0x115f||c>=0x2e80&&c<=0xa4cf||c>=0xac00&&c<=0xd7a3||c>=0xf900&&c<=0xfaff||c>=0xff01&&c<=0xff60?2:1;
    public static int Of(string text)=>text.Sum(c=>Of(c));
}
public readonly record struct Cell(char Character,int Foreground,int Background,bool Continuation=false);
public sealed class Terminal:IDisposable
{
    private readonly Stream output=Console.OpenStandardOutput();private readonly IntPtr input=Native.GetStdHandle(-10),stdout=Native.GetStdHandle(-11);
    private uint oldIn,oldOut;private bool hasIn,hasOut,active,disposed;private readonly Encoding oldEncoding=Console.OutputEncoding;
    private Cell[] back=[],front=[];private bool redraw=true;
    public int Width{get;private set;} public int Height{get;private set;} public bool ExitRequested{get;private set;}
    public Terminal()
    {
        try{hasIn=Native.GetConsoleMode(input,out oldIn);hasOut=Native.GetConsoleMode(stdout,out oldOut);if(!hasIn||!hasOut||!Native.SetConsoleMode(stdout,oldOut|4)||!Native.SetConsoleMode(input,(oldIn|0x80u|0x08u)&~0x40u))throw new InvalidOperationException("Windows 콘솔의 VT 모드를 활성화하지 못했습니다.");Console.OutputEncoding=new UTF8Encoding(false);Console.CancelKeyPress+=Cancel;Native.timeBeginPeriod(1);active=true;Write("\e[?1049h\e[?25l\e[2J");Resize();}catch{Dispose();throw;}
    }
    private void Cancel(object? sender,ConsoleCancelEventArgs e){e.Cancel=true;ExitRequested=true;}
    private void Write(string s){byte[] bytes=Encoding.UTF8.GetBytes(s);output.Write(bytes);output.Flush();}
    public void Resize(){int w=Math.Max(1,Console.WindowWidth-1),h=Math.Max(1,Console.WindowHeight);if(w==Width&&h==Height)return;Width=w;Height=h;back=new Cell[w*h];front=new Cell[w*h];redraw=true;}
    public void Clear()=>Array.Fill(back,new Cell(' ',37,40));
    public void Text(int x,int y,string text,int fg=37,int bg=40){if(y<0||y>=Height)return;foreach(char c in text){int width=TextWidth.Of(c);if(x>=0&&x+width<=Width){back[y*Width+x]=new(c,fg,bg);if(width==2)back[y*Width+x+1]=new(' ',fg,bg,true);}x+=width;if(x>=Width)break;}}
    public void Center(int y,string text,int fg=37)=>Text((Width-TextWidth.Of(text))/2,y,text,fg);
    public void Right(int y,string text,int fg=37)=>Text(Width-TextWidth.Of(text)-1,y,text,fg);
    public void Present()
    {
        var sb=new StringBuilder("\e[?2026h");int fg=-1,bg=-1;bool changed=false;
        for(int y=0;y<Height;y++){int offset=y*Width;if(!redraw&&back.AsSpan(offset,Width).SequenceEqual(front.AsSpan(offset,Width)))continue;changed=true;sb.Append($"\e[{y+1};1H");for(int x=0;x<Width;x++){var c=back[offset+x];if(c.Continuation)continue;if(c.Foreground!=fg||c.Background!=bg){fg=c.Foreground;bg=c.Background;sb.Append($"\e[{fg};{bg}m");}sb.Append(c.Character);}}
        if(changed){sb.Append("\e[0m\e[?2026l");Write(sb.ToString());Array.Copy(back,front,back.Length);}redraw=false;
    }
    public void Dispose(){if(disposed)return;disposed=true;try{if(active)Write("\e[0m\e[?25h\e[?1049l");}finally{if(active)Native.timeEndPeriod(1);Console.CancelKeyPress-=Cancel;if(hasIn)Native.SetConsoleMode(input,oldIn);if(hasOut)Native.SetConsoleMode(stdout,oldOut);Console.OutputEncoding=oldEncoding;}}
}
public static class FixedLoop
{
    public const float Dt=1f/60f;
    public static void Run(Terminal terminal,InputState input,GameApp game){var clock=Stopwatch.StartNew();double tick=Stopwatch.Frequency/60.0,next=clock.ElapsedTicks;while(!terminal.ExitRequested&&!game.Exit){terminal.Resize();input.Update(Dt);bool fits=terminal.Width>=79&&terminal.Height>=28;if(fits)game.Update(input,Dt);terminal.Clear();if(fits)game.Draw(terminal);else terminal.Text(0,0,"창을 키워 주세요 (80 x 28)",93);terminal.Present();next+=tick;if(clock.ElapsedTicks-next>=5*tick)next=clock.ElapsedTicks+tick;while(clock.ElapsedTicks<next&&!terminal.ExitRequested){double ms=(next-clock.ElapsedTicks)*1000/Stopwatch.Frequency;if(ms>2)Thread.Sleep(Math.Max(1,(int)ms-1));else Thread.SpinWait(32);}}}
}
