using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Automation;
using System.Linq;

static class Desk {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out int id);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs,int size);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public UNION input; }
    [StructLayout(LayoutKind.Explicit)] struct UNION { [FieldOffset(0)] public KEY keyboard; [FieldOffset(0)] public MOUSE mouse; }
    [StructLayout(LayoutKind.Sequential)] struct KEY { public ushort code,scan; public uint flags,time;public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSE { public int x,y; public uint data,flags,time;public IntPtr extra; }
    internal static string Profile(string exe){
        switch(exe.ToLowerInvariant()){
            case "excel":return "Excel";case "powerpnt":return "PowerPoint";case "winword":return "Word";
            case "illustrator":return "Illustrator";case "resolve":return "Resolve";
            case "chrome":case "msedge":case "brave":case "firefox":return "Browser";
            case "code":case "code - insiders":return "VS Code";
            case "vlc":return "VLC";case "spotify":return "Spotify";
            case "acrobat":case "acrord32":return "Acrobat";
            case "photoshop":return "Photoshop";case "figma":return "Figma";case "notion":return "Notion";
            case "vivaldi":case "opera":case "arc":case "chromium":return "Browser";
            case "notepad":return "Notepad";default:return "Desktop";
        }
    }
    static readonly Dictionary<string,Dictionary<string,int[]>> Map=new Dictionary<string,Dictionary<string,int[]>>();
    const int Ctrl=17,Shift=16,Alt=18;
    static void Add(string app,string id,params int[] keys){
        if(!Map.ContainsKey(app))Map[app]=new Dictionary<string,int[]>();
        Map[app].Add(id,keys);
    }
    static Desk(){
        Add("*","play",179);Add("*","previous",177);Add("*","next",176);Add("*","mute",173);Add("*","louder",175);Add("*","softer",174);
        foreach(string app in new[]{"Excel","Word","PowerPoint","Illustrator","Notepad","Resolve"}){
            Add(app,"undo",Ctrl,'Z');Add(app,"save",Ctrl,'S');
            Add(app,"redo",Ctrl,(app=="Illustrator"||app=="Resolve")?Shift:'Y',(app=="Illustrator"||app=="Resolve")?'Z':0);
        }
        foreach(string app in new[]{"Excel","Word","PowerPoint"}){
            Add(app,"bold",Ctrl,'B');Add(app,"italic",Ctrl,'I');Add(app,"underline",Ctrl,'U');
        }
        foreach(string app in new[]{"Excel","Notepad","Word","Browser"}){
            Add(app,"find",Ctrl,'F');Add(app,"pgup",33);Add(app,"pgdn",34);
        }
        foreach(string app in new[]{"Browser","Illustrator","Notepad"}){
            Add(app,"zoomin",Ctrl,187);Add(app,"zoomout",Ctrl,189);Add(app,"resetzoom",Ctrl,'0');
        }
        Add("Browser","back",Alt,37);Add("Browser","forward",Alt,39);Add("Browser","newtab",Ctrl,'T');Add("Browser","nexttab",Ctrl,9);Add("Browser","prevtab",Ctrl,Shift,9);
        Add("Browser","reload",Ctrl,'R');Add("Browser","address",Ctrl,'L');
        Map["Canva home"]=Map["Browser"];
        foreach(var app in new[]{"Canva","Google Slides","Google Docs","Google Sheets"}){
            Add(app,"undo",Ctrl,'Z');Add(app,"redo",Ctrl,'Y');Add(app,"bold",Ctrl,'B');Add(app,"italic",Ctrl,'I');Add(app,"underline",Ctrl,'U');
        }
        foreach(var app in new[]{"Canva","Google Slides"}){
            Add(app,"duplicate",Ctrl,'D');
            foreach(var pair in new[]{new {id="west",key=37},new {id="north",key=38},new {id="east",key=39},new {id="south",key=40}}){
                Add(app,pair.id,pair.key);Add(app,"fast"+pair.id,Shift,pair.key);
            }
        }
        Add("Canva","group",Ctrl,'G');Add("Canva","ungroup",Ctrl,Shift,'G');
        Add("Canva","textbox",'T');Add("Canva","rectangle",'R');Add("Canva","circle",'C');Add("Canva","line",'L');
        Add("Canva","raise",Ctrl,221);Add("Canva","lower",Ctrl,219);
        Add("Google Slides","newslide",Ctrl,'M');Add("Google Slides","group",Ctrl,Alt,'G');Add("Google Slides","ungroup",Ctrl,Alt,Shift,'G');
        Add("Google Slides","slideback",33);Add("Google Slides","slideforward",34);
        Add("Google Docs","pgup",33);Add("Google Docs","pgdn",34);Add("Google Docs","find",Ctrl,'F');
        Add("Google Docs","center",Ctrl,Shift,'E');Add("Google Docs","left",Ctrl,Shift,'L');Add("Google Docs","right",Ctrl,Shift,'R');
        Add("Google Docs","bullets",Ctrl,Shift,'8');Add("Google Docs","numbers",Ctrl,Shift,'7');
        Add("Google Sheets","prevsheet",Alt,38);Add("Google Sheets","nextsheet",Alt,40);Add("Google Sheets","row",Shift,32);Add("Google Sheets","column",Ctrl,32);Add("Google Sheets","find",Ctrl,'F');
        Add("YouTube","video",'K');Add("YouTube","rewind",'J');Add("YouTube","skip",'L');Add("YouTube","captions",'C');
        Add("YouTube","vmute",'M');Add("YouTube","theater",'T');Add("YouTube","fullscreen",'F');
        foreach(var app in new[]{"Canva","Google Slides","Google Docs","Google Sheets","YouTube"}){
            Add(app,"prevtab",Ctrl,Shift,9);Add(app,"nexttab",Ctrl,9);
        }
        // All layouts share a fixed vocabulary. A phone can never supply virtual key codes.
        Add("Common","common.up",38);Add("Common","common.down",40);
        Add("Common","common.left",37);Add("Common","common.right",39);
        Add("Common","common.home",36);Add("Common","common.end",35);
        Add("Common","common.pageup",33);Add("Common","common.pagedown",34);
        Add("Common","common.copy",Ctrl,'C');Add("Common","common.select",Ctrl,'A');
        Add("Common","common.undo",Ctrl,'Z');Add("Common","common.redo",Ctrl,'Y');
        Add("Common","common.find",Ctrl,'F');Add("Common","common.escape",27);
        Add("Common","common.plus",Ctrl,187);Add("Common","common.minus",Ctrl,189);
        foreach(var app in new[]{"Figma","Notion","VS Code","Photoshop"}){
            Add(app,"undo",Ctrl,'Z');Add(app,"redo",Ctrl,Shift,'Z');
        }
        foreach(var app in new[]{"Figma","Notion","GitHub","Spotify Web"}){
            Add(app,"prevtab",Ctrl,Shift,9);Add(app,"nexttab",Ctrl,9);
        }
        foreach(string dir in new[]{"west","north","east","south"}){
            Add("Figma",dir,Map["Canva"][dir]);Add("Figma","fast"+dir,Map["Canva"]["fast"+dir]);
        }
        Add("Figma","group",Ctrl,'G');Add("Figma","ungroup",Ctrl,Shift,'G');Add("Figma","duplicate",Ctrl,'D');
        Add("Figma","fit",Shift,'1');Add("Figma","zoomselection",Shift,'2');Add("Figma","autolayout",Shift,'A');
        foreach(var id in new[]{"bold","italic","underline","find","pgup","pgdn"})Add("Notion",id,Map["Google Docs"][id]);
        Add("Notion","inline",Ctrl,'E');
        Add("GitHub","searchhub",'S');Add("GitHub","files",'T');Add("GitHub","permalink",'Y');
        foreach(var id in new[]{"find","pgup","pgdn","back","forward"})Add("GitHub",id,Map["Browser"][id]);
        foreach(var app in new[]{"Spotify","Spotify Web"}){
            Add(app,"toggle",32);Add(app,"playing",Alt,Shift,'J');Add(app,"playlists",Alt,Shift,'1');
        }
        Add("Spotify","searchmusic",Ctrl,'L');Add("Spotify","shuffle",Ctrl,'S');
        Add("VLC","toggle",32);Add("VLC","jumpback",Shift,37);Add("VLC","jumpahead",Shift,39);
        Add("VLC","fullscreen",'F');Add("VLC","vmute",'M');Add("VLC","normal",187);
        Add("VS Code","palette",Ctrl,Shift,'P');Add("VS Code","files",Ctrl,'P');Add("VS Code","sidebar",Ctrl,'B');
        Add("VS Code","searchall",Ctrl,Shift,'F');Add("VS Code","save",Ctrl,'S');Add("VS Code","find",Ctrl,'F');
        Add("VS Code","previssue",Shift,119);Add("VS Code","nextissue",119);
        foreach(var app in new[]{"Photoshop","Acrobat"}){
            Add(app,"zoomin",Ctrl,187);Add(app,"zoomout",Ctrl,189);Add(app,"actual",Ctrl,'1');Add(app,"fit",Ctrl,'0');
        }
        Add("Photoshop","newcopy",Ctrl,'J');Add("Photoshop","save",Ctrl,'S');
        Add("Photoshop","smaller",219);Add("Photoshop","bigger",221);
        Add("Acrobat","pgup",33);Add("Acrobat","pgdn",34);Add("Acrobat","find",Ctrl,'F');
        Add("Acrobat","startdoc",Ctrl,36);Add("Acrobat","enddoc",Ctrl,35);
        Add("Excel","filter",Ctrl,Shift,'L');Add("Excel","sum",Alt,187);Add("Excel","format",Ctrl,'1');Add("Excel","table",Ctrl,'T');Add("Excel","newsheet",Shift,122);
        Add("Excel","prevsheet",Ctrl,33);Add("Excel","nextsheet",Ctrl,34);
        Add("Word","center",Ctrl,'E');Add("Word","left",Ctrl,'L');Add("Word","right",Ctrl,'R');Add("Word","pagebreak",Ctrl,13);
        Add("PowerPoint","start",116);Add("PowerPoint","present",Shift,116);Add("PowerPoint","slideback",33);Add("PowerPoint","slideforward",34);Add("PowerPoint","stop",27);Add("PowerPoint","newslide",Ctrl,'M');Add("PowerPoint","duplicate",Ctrl,'D');
        Add("Notepad","newtab",Ctrl,'N');Add("Notepad","select",Ctrl,'A');
        Add("Illustrator","group",Ctrl,'G');Add("Illustrator","ungroup",Ctrl,Shift,'G');Add("Illustrator","front",Ctrl,Shift,221);Add("Illustrator","rear",Ctrl,Shift,219);
        Add("Resolve","playtimeline",32);Add("Resolve","frameleft",37);Add("Resolve","frameright",39);Add("Resolve","marker",'M');Add("Resolve","split",Ctrl,'B');Add("Resolve","in",'I');Add("Resolve","out",'O');
    }
    class Found{public string id,label;public AutomationElement el;}
    // Only allow pre-reviewed words, never arbitrary UI text, titles or document contents.
    static readonly HashSet<string> Safe=new HashSet<string>(("Bold|Italic|Underline|Align Left|Align Right|Center|Align Center|Wrap Text|Increase Font Size|Decrease Font Size|Find|Zoom In|Zoom Out|Zoom in|Zoom out|Fit to window|Fit to Window|Normal|Slide Sorter|Reading View|Copy|Paste Special|Format Painter|Insert Function|Sort Ascending|Sort Descending|Quick Print Preview|Rotate Left|Rotate Right|Rotate|Zoom|Actual size|Next page|Previous page|Play|Pause|Next|Previous|Fit page|Clear formatting|Strikethrough|Show gridlines|Zoom to fit").Split('|'),StringComparer.OrdinalIgnoreCase);
    static readonly object guard=new object();
    static List<Found> discovered=new List<Found>();
    static IntPtr scanWindow;static int busy;static DateTime scanTime;
    static int nextId;
    internal static List<AutomationElement> Inspect(IntPtr handle){
        var root=AutomationElement.FromHandle(handle);
        var filter=new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.MenuItem));
        var results=new List<AutomationElement>();
        var names=new HashSet<string>();
        var elements=root.FindAll(TreeScope.Descendants,filter);
        for(int i=0;i<Math.Min(220,elements.Count)&&results.Count<8;i++){
            try{
                var e=elements[i];var n=e.Current.Name;
                if(!Safe.Contains(n)||e.Current.IsOffscreen||!e.Current.IsEnabled||names.Contains(n))continue;
                object pattern;if(e.TryGetCurrentPattern(InvokePattern.Pattern,out pattern)){
                    results.Add(e);names.Add(n);
                }
            } catch(ElementNotAvailableException){}
        }
        return results;
    }
    static void Discover(IntPtr hwnd, string app){
        if(hwnd==IntPtr.Zero||app=="Browser"||!Discovery)return;
        lock(guard){
            if(scanWindow==hwnd&&DateTime.UtcNow<scanTime.AddSeconds(4))return;
            if(Interlocked.Exchange(ref busy,1)!=0)return;
        }
        ThreadPool.QueueUserWorkItem(delegate{
            try{
                var items=Inspect(hwnd).Select(e=>new {el=e,name=e.Current.Name}).ToList();var list=new List<Found>();
                lock(guard){
                    foreach(var item in items){
                        var el=item.el;string name=item.name;if(!Safe.Contains(name))continue;
                        var old=scanWindow==hwnd?discovered.Find(a=>a.label==name):null;
                        list.Add(new Found{id=old==null?"ui"+(++nextId):old.id,el=el,label=name});
                    }
                    scanWindow=hwnd;scanTime=DateTime.UtcNow;discovered=list;
                }
            }catch{lock(guard){scanWindow=hwnd;scanTime=DateTime.UtcNow;discovered.Clear();}}
            finally{Interlocked.Exchange(ref busy,0);}
        });
    }
    internal static volatile bool Discovery=true;
    internal static volatile string Current="Desktop", LastAction="Waiting for input";
    static Live live=new Live();
    static Live.Scene Scene(){
        if(profile=="Practice")return Practice.GetScene();
#if !TEST
        if(profile=="PowerPoint")return OfficeSelection.Read(previous);
#endif
        return null;
    }
    // Unknown applications and sites get separate layouts without sending their names to the phone.
    static byte[] LayoutSecret(){
#if !TEST
        try{
            var folder=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ControlPad");
            var file=System.IO.Path.Combine(folder,"layouts.key");
            System.IO.Directory.CreateDirectory(folder);
            if(!System.IO.File.Exists(file)){
                var bytes=System.Text.Encoding.ASCII.GetBytes(Link.Secret());
                using(var stream=new System.IO.FileStream(file,System.IO.FileMode.CreateNew,System.IO.FileAccess.Write))stream.Write(bytes,0,bytes.Length);
            }
            var saved=System.IO.File.ReadAllBytes(file);
            if(saved.Length==32)return saved;
        }catch{}
#endif
        return System.Text.Encoding.ASCII.GetBytes(Link.Secret());
    }
    static readonly byte[] salt=LayoutSecret();
    static string Scope(string raw){
        if(String.IsNullOrEmpty(raw))return "";
        using(var h=new System.Security.Cryptography.HMACSHA256(salt))
            return BitConverter.ToString(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(raw)),0,12).Replace("-","");
    }
    static bool restricted;
    static string layoutId="";
    static WebApps web=WebApps.None;
    static IntPtr previous;static string profile,context;
    internal static string Snapshot(JavaScriptSerializer json){
        IntPtr w=GetForegroundWindow();int pid;GetWindowThreadProcessId(w,out pid);
        string app="Desktop",exe="";
        try{using(var proc=Process.GetProcessById(pid))exe=proc.ProcessName.ToLowerInvariant();}catch{}
        app=Profile(exe);
        if(Practice.Matches(w))app="Practice";
        #if TEST
        if(Tests.App!=""){app=Tests.App;exe=Tests.Exe;}
#endif
        var tab=app=="Browser"?WebApps.Current(w):WebApps.None;
        if(tab.App!="")app=tab.App;
        restricted=app=="Desktop"&&(exe==""||new[]{"cmd","powershell","powershell_ise","pwsh","windowsterminal","openconsole","conhost","mintty","wsl","bash","controlpad","consent","credentialuibroker","logonui","lockapp"}.Contains(exe));
        string scope=app=="Desktop"?Scope("app/"+exe):Scope(tab.Site);
        if(layoutId!=scope||w!=previous||app!=profile||context==null||!web.Same(tab)){layoutId=scope;web=tab;previous=w;profile=app;live=new Live();context=Link.Secret().Substring(0,12);}
        Current=app;if(!restricted&&tab.App==""&&app!="Practice"&&app!="PowerPoint")Discover(w,app);
        var selection=live.Describe(Scene());
        lock(guard){
            var found=tab.App==""&&Discovery&&!restricted&&app!="Practice"&&app!="PowerPoint"&&app!="Browser"&&scanWindow==w?discovered:new List<Found>();
            return json.Serialize(new{status="state",app=app,context=context,selection=selection,scope=layoutId,browser=tab.App!="",limited=restricted,
                common=restricted||app=="Practice"?new string[0]:Map["Common"].Keys.ToArray(),
                keys=Map.ContainsKey(app)?Map[app].Keys.ToArray():new string[0],
                extra=found.Select(v=>new{v.id,v.label}).ToArray()});
        }
    }
    internal static bool Execute(string ctx,string id){
                if(context==null||ctx!=context)return false;
#if TEST
        if(Tests.App!=(web.App==""?profile:"Browser"))return false;
#else
        if(previous==IntPtr.Zero||GetForegroundWindow()!=previous)return false;
#endif
        bool scroll=id=="scroll.up"||id=="scroll.down";
        bool common=Map["Common"].ContainsKey(id);
        if((scroll||common)&&(profile=="Practice"||restricted))return false;
        if(web.App!=""&&!Map["*"].ContainsKey(id)){
            if(!common&&!scroll&&!Map[profile].ContainsKey(id))return false;
            if((common||web.Editor)&&!scroll&&id!="prevtab"&&id!="nexttab"&&!WebApps.PageFocused(previous,profile,id))return false;
            if(!web.Same(WebApps.Current(previous)))return false;
#if !TEST
            if(GetForegroundWindow()!=previous)return false;
#endif
        }
        if(scroll){
#if TEST
            if(Tests.Focus!="page"&&Tests.Focus!="type")return false;
            Tests.Record(id);
#else
            if(!Wheel(previous,id=="scroll.up"?120:-120))return false;
#endif
            LastAction=profile+"   /   "+id;return true;
        }
        if(!web.Editor&&web.App==""&&(common||profile=="Figma"||profile=="Notion"||profile=="VLC"||profile=="Photoshop"||profile=="Spotify")){
#if TEST
            if(Tests.Focus=="password")return false;
#else
            try{
                var focus=AutomationElement.FocusedElement;
                if(focus==null||focus.Current.IsPassword)return false;
                if(focus.Current.ControlType==ControlType.Edit&&!common&&
                    (profile=="VLC"||profile=="Spotify"||id=="smaller"||id=="bigger"||id=="autolayout"||id=="fit"||id=="zoomselection"))return false;
            }catch{return false;}
            if(GetForegroundWindow()!=previous)return false;
#endif
        }
        if(id.StartsWith("pp.",StringComparison.Ordinal)){
            bool verified=live.Apply(id,Scene,delegate{
#if TEST
                return Tests.App==profile;
#else
                return previous==GetForegroundWindow();
#endif
            });
            if(verified)LastAction=profile+"   /   "+id.Split('.').ElementAtOrDefault(2);
            return verified;
        }
        int[] keys;
        if(Map["*"].TryGetValue(id,out keys)||Map["Common"].TryGetValue(id,out keys)||(Map.ContainsKey(profile)&&Map[profile].TryGetValue(id,out keys))){
            #if TEST
            bool ok=true;Tests.Record(id);
#else
            bool ok=Send(keys);
#endif
            if(ok)LastAction=profile+"   /   "+id;return ok;
        }
        Found entry;
        lock(guard){entry=discovered.Find(a=>a.id==id);if(restricted||profile=="Practice"||profile=="PowerPoint"||!Discovery||entry==null||scanWindow!=previous)return false;}
        try{
            var e=entry.el;
            if(e.Current.IsOffscreen||!e.Current.IsEnabled||e.Current.Name!=entry.label||!Safe.Contains(entry.label))return false;
            var inv=(InvokePattern)e.GetCurrentPattern(InvokePattern.Pattern);
            if(GetForegroundWindow()!=previous)return false;
            inv.Invoke();LastAction=profile+"   /   "+entry.label;return true;
        }catch{return false;}
    }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out System.Drawing.Point point);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr w,uint flag);
    static bool Wheel(IntPtr expected,int delta){
        System.Drawing.Point cursor;
        if(!GetCursorPos(out cursor)||GetAncestor(WindowFromPoint(cursor),2)!=expected)return false;
        foreach(int k in new[]{16,17,18,91,92})if((GetAsyncKeyState(k)&0x8000)!=0)return false;
        var input=new INPUT{type=0};
        input.input.mouse.flags=0x0800;
        input.input.mouse.data=unchecked((uint)delta);
        return GetForegroundWindow()==expected&&SendInput(1,new[]{input},Marshal.SizeOf(typeof(INPUT)))==1;
    }
    static bool Send(int[] keys){
        foreach(int k in new[]{16,17,18,91,92})if((GetAsyncKeyState(k)&0x8000)!=0)return false;
        var list=new List<INPUT>();
        foreach(int key in keys)if(key!=0){
            var input=new INPUT{type=1};input.input.keyboard.code=(ushort)key;
            if((key>=33&&key<=40)||key>=173&&key<=179)input.input.keyboard.flags=1;
            list.Add(input);
        }
        for(int i=list.Count-1;i>=0;i--){var input=list[i];input.input.keyboard.flags|=2;list.Add(input);}
        var a=list.ToArray();return SendInput((uint)a.Length,a,Marshal.SizeOf(typeof(INPUT)))==a.Length;
    }
}

