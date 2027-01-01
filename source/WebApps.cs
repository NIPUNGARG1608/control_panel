using System;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using System.Runtime.InteropServices;

// Only the desktop knows the current address. Never pass a URL to the phone or write it to a log.
internal sealed class WebApps {
    public static volatile bool Enabled=true;
    readonly string key;
    internal readonly string Site;
    internal readonly string App;
    WebApps(string app,string identity,string site=""){App=app;key=identity;Site=site;}
    internal static readonly WebApps Plain=new WebApps("Browser","");
    internal static readonly WebApps None=new WebApps("","");
    internal bool Same(WebApps other){return other!=null&&other.App==App&&key==other.key&&Site==other.Site;}
    internal bool Editor {get{return App!=""&&App!="Browser"&&App!="Canva home";}}
    internal static WebApps Parse(string value){
        if(String.IsNullOrWhiteSpace(value)||value.Length>8192)return Plain;
        var raw=value.Trim();
        if(raw.IndexOfAny(new[]{'\\','\n','\r','\t',' '})>=0)return Plain;
        if(!raw.Contains("://"))raw="https://"+raw;
        Uri u;
        if(!Uri.TryCreate(raw,UriKind.Absolute,out u)||(u.Scheme!="https"&&u.Scheme!="http")||u.UserInfo.Length!=0||String.IsNullOrEmpty(u.Host))return Plain;
        string host=u.IdnHost.ToLowerInvariant(),path=u.AbsolutePath;
        // Keep the origin and exact page local. Only a keyed layout ID leaves this process.
        var fallback=new WebApps("Browser",u.AbsoluteUri,u.GetLeftPart(UriPartial.Authority));
        if(u.Scheme!="https"||!u.IsDefaultPort)return fallback;
        if(host=="www.figma.com"||host=="figma.com"){
            if(Regex.IsMatch(path,@"^/(design|file)/[\w-]+(?:/|$)"))return new WebApps("Figma",path);
        }
        if((host=="www.notion.so"||host=="notion.so")&&path!="/"&&Regex.IsMatch(path,@"[a-fA-F0-9]{32}/?$"))
            return new WebApps("Notion",path);
        if(host=="github.com"&&Regex.IsMatch(path,@"^/[\w.-]+/[\w.-]+(?:/(?:tree|blob)/.+)?/?$")&&
           !Regex.IsMatch(path,@"^/(settings|features|orgs|users|marketplace|topics|search|collections|login|security|notifications)/"))
            return new WebApps("GitHub",path);
        if(host=="open.spotify.com")return new WebApps("Spotify Web",path);
        if(host=="www.canva.com"||host=="canva.com"){
            if(Regex.IsMatch(path,@"^/design/[a-zA-Z0-9_-]+/(?:[a-zA-Z0-9_-]+/)?edit/?$"))
                return new WebApps("Canva",path);
            return new WebApps("Canva home","");
        }
        if(host=="docs.google.com"){
            var m=Regex.Match(path,@"^/(document|presentation|spreadsheets)/(?:u/\d+/)?d/[\w-]+/edit/?$");
            if(m.Success)return new WebApps(m.Groups[1].Value=="document"?"Google Docs":m.Groups[1].Value=="presentation"?"Google Slides":"Google Sheets",path);
        }
        if((host=="www.youtube.com"||host=="youtube.com")&&path=="/watch"){
            var m=Regex.Match(u.Query,@"[?&]v=([A-Za-z0-9_-]+)(?:&|$)");
            if(m.Success)return new WebApps("YouTube",m.Groups[1].Value);
        }
        if((host=="youtube.com"||host=="www.youtube.com")&&Regex.IsMatch(path,@"^/(shorts|live)/[\w-]+/?$"))
            return new WebApps("YouTube",path);
        return fallback;
    }
#if !TEST
    static IntPtr cachedWindow;
    static AutomationElement bar;
    static DateTime nextProbe;
    static readonly Condition barFilter=new AndCondition(
        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),
        new OrCondition(
            new PropertyCondition(AutomationElement.AutomationIdProperty,"urlbar-input"),
            new PropertyCondition(AutomationElement.AutomationIdProperty,"view_1012"),
            new PropertyCondition(AutomationElement.AutomationIdProperty,"view_1017"),
            new PropertyCondition(AutomationElement.AutomationIdProperty,"addressEditBox"),
            new PropertyCondition(AutomationElement.NameProperty,"Address and search bar"),
            new PropertyCondition(AutomationElement.NameProperty,"Search or enter web address")));
#endif
    // Reject web content pretending to be a browser toolbar. Check structure before reading any value.
    internal static bool ValidBar(AutomationElement field,IntPtr hwnd){
        bool toolbar=false;
        var p=field;
        for(int depth=0;depth<24&&p!=null;depth++,p=TreeWalker.RawViewWalker.GetParent(p)){
            var c=p.Current;
            if(c.ControlType==ControlType.Document||c.IsPassword)return false;
            if(c.ControlType==ControlType.ToolBar)toolbar=true;
            if(c.NativeWindowHandle==hwnd.ToInt32())return toolbar;
        }
        return false;
    }
    internal static WebApps Current(IntPtr hwnd){
        if(!Enabled)return Plain;
#if TEST
        return Parse(Tests.Address);
#else
        try{
            if(cachedWindow!=hwnd){bar=null;cachedWindow=hwnd;nextProbe=DateTime.MinValue;}
            if(bar==null){
                if(DateTime.UtcNow<nextProbe)return Plain;
                nextProbe=DateTime.UtcNow.AddSeconds(2);
                var field=AutomationElement.FromHandle(hwnd).FindFirst(TreeScope.Descendants,barFilter);
                if(field==null||!ValidBar(field,hwnd))return Plain;
                bar=field;
            }
            if(bar.Current.IsOffscreen||bar.Current.HasKeyboardFocus)return Plain;
            object v=bar.GetCurrentPropertyValue(ValuePattern.ValueProperty,true);
            return Parse(v as string);
        }catch{bar=null;return Plain;}
#endif
    }
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr w,uint flag);
    // Only dispatch editor shortcuts while focus is in this browser's page, never the toolbar.
    internal static bool PageFocused(IntPtr hwnd,string app,string id){
#if TEST
        return Tests.Focus=="page"||(Tests.Focus=="type"&&CanType(app,id));
#else
        try{
            var p=AutomationElement.FocusedElement;
            bool page=false,typing=false;
            for(int i=0;i<64&&p!=null;i++,p=TreeWalker.RawViewWalker.GetParent(p)){
                var c=p.Current;
                if(c.IsPassword)return false;
                if(!page){
                    if(c.ControlType==ControlType.Document)page=true;
                    else if(c.ControlType==ControlType.Edit||c.ControlType==ControlType.ComboBox)typing=true;
                    else if(c.ControlType==ControlType.TabItem||c.ControlType==ControlType.MenuItem)return false;
                }
                if(page&&c.NativeWindowHandle!=0&&GetAncestor(new IntPtr(c.NativeWindowHandle),2)==hwnd)return !typing||CanType(app,id);
            }
        }catch{}
        return false;
#endif
    }
    static bool CanType(string app,string id){
        if(app=="Google Docs"||app=="Google Sheets")return true;
        return id=="common.copy"||id=="common.select"||id=="common.undo"||id=="common.find"||id=="common.redo"||
            id=="inline"||id=="find"||id=="undo"||id=="redo"||id=="bold"||id=="italic"||id=="underline";
    }
}
