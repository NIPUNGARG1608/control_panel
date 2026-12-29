using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Globalization;

// Keep object identities and document handles on the PC. Send only bounded control values.
sealed class Live {
    internal sealed class Box {
        public int id;
        public double x,y,w,h;
        public Box Copy(){return (Box)MemberwiseClone();}
    }
    internal sealed class Scene {
        public string identity;
        public double width,height,size;
        public int bold,italic;
        public Box[] boxes;
        public bool Text {get{return boxes==null;}}
        public Action<Scene> write;
        public Scene Copy(){
            var s=(Scene)MemberwiseClone();s.write=null;
            if(boxes!=null)s.boxes=boxes.Select(b=>b.Copy()).ToArray();
            return s;
        }
    }
    internal static bool Same(Scene a,Scene b){
        if(a==null||b==null||a.identity!=b.identity||a.Text!=b.Text)return false;
        if(a.Text)return Math.Abs(a.size-b.size)<.06&&a.bold==b.bold&&a.italic==b.italic;
        return a.boxes.Length==b.boxes.Length&&a.boxes.All(x=>b.boxes.Any(y=>x.id==y.id&&Math.Abs(x.x-y.x)<.06&&Math.Abs(x.y-y.y)<.06&&Math.Abs(x.w-y.w)<.06&&Math.Abs(x.h-y.h)<.06));
    }
    static double Pos(Box b,bool v){return v?b.y:b.x;}
    static double Span(Box b,bool v){return v?b.h:b.w;}
    static Box[] Order(Scene s,bool v){return s.boxes.OrderBy(b=>Pos(b,v)).ThenBy(b=>b.id).ToArray();}
    static int Max(Scene s,bool v){
        double left=(v?s.height:s.width)-s.boxes.Min(b=>Pos(b,v))-s.boxes.Sum(b=>Span(b,v));
        return Math.Min(240,(int)Math.Floor(left/(s.boxes.Length-1)+.001));
    }
    static double? Gap(Scene s,bool v){
        var a=Order(s,v);double? g=null;
        for(int i=1;i<a.Length;i++){
            double step=Pos(a[i],v)-Pos(a[i-1],v)-Span(a[i-1],v);
            if(g.HasValue&&Math.Abs(step-g.Value)>.06)return null;
            g=step;
        }
        return Math.Round(g.Value,1);
    }
    internal static Scene Plan(Scene s,string action){
        Scene t=s.Copy();
        var parts=action.Split('.');
        int val;
        if(parts.Length==2&&Int32.TryParse(parts[1],NumberStyles.None,CultureInfo.InvariantCulture,out val)){
            if(t.Text){
                if(parts[0]=="size"&&val>=6&&val<=144)t.size=val;
                else if(parts[0]=="bold"&&val<=1)t.bold=-val;
                else if(parts[0]=="italic"&&val<=1)t.italic=-val;
                else return null;
            }else{
                bool v=parts[0]=="gy";
                if((!v&&parts[0]!="gx")||val>Max(t,v))return null;
                var order=Order(t,v);double cursor=Pos(order[0],v);
                foreach(var b in order){if(v)b.y=cursor;else b.x=cursor;cursor+=Span(b,v)+val;}
            }
        }else if(!t.Text&&new[]{"left","right","middle","center","top","bottom"}.Contains(action)){
            bool v=action=="top"||action=="bottom"||action=="middle";
            double lo=t.boxes.Min(b=>Pos(b,v)),hi=t.boxes.Max(b=>Pos(b,v)+Span(b,v));
            foreach(var b in t.boxes){
                double p=action=="left"||action=="top"?lo:action=="bottom"||action=="right"?hi-Span(b,v):(lo+hi-Span(b,v))/2;
                if(v)b.y=p;else b.x=p;
            }
        }else return null;
        return t;
    }

    Scene last,undo;string token="",prior="";DateTime priorTime;
    internal object Describe(Scene s){
        if(s==null||last==null||s.identity!=last.identity){token=Link.Secret().Substring(0,12);undo=null;prior="";}
        if(!Same(s,last)){undo=null;prior="";}
        last=s==null?null:s.Copy();
        if(s==null)return null;
        if(s.Text)return new {mode="text",token=token,size=s.size,bold=s.bold,italic=s.italic,undo=undo!=null};
        return new {mode="shapes",token=token,count=s.boxes.Length,x=Gap(s,false),y=Gap(s,true),mx=Max(s,false),my=Max(s,true),vertical=s.boxes.Max(b=>b.y)-s.boxes.Min(b=>b.y)>s.boxes.Max(b=>b.x)-s.boxes.Min(b=>b.x),undo=undo!=null};
    }
    internal bool Apply(string id,Func<Scene> read,Func<bool> active){
        var parts=id.Split(new[]{'.'},3);
        if(parts.Length!=3||parts[0]!="pp"||parts[1]!=token||last==null)return false;
        try{
            Scene s=read();if(!Same(s,last)||!active())return false;
            string command=parts[2],op=command.Split('.')[0];
            Scene next=command=="restore"?undo:Plan(s,command);
            if(next==null||next.identity!=s.identity||!active())return false;
            if(Same(s,next))return true;
            s.write(next);
            Scene observed=read();
            if(!Same(observed,next)){undo=null;last=null;return false;}
            if(command=="restore")undo=null;
            else if(op!=prior||DateTime.UtcNow>priorTime.AddMilliseconds(900)||undo==null)undo=s.Copy();
            last=observed.Copy();prior=op;priorTime=DateTime.UtcNow;
            return true;
        }catch{undo=null;last=null;return false;}
    }
}
static class OfficeSelection {
    // Invoked only by the laptop owner, never from a phone action.
    internal static void CreateSample(){
        dynamic app=Activator.CreateInstance(Type.GetTypeFromProgID("PowerPoint.Application",true));
        dynamic deck=app.Presentations.Add(-1);
        dynamic slide=deck.Slides.Add(1,12);
        dynamic title=slide.Shapes.AddTextbox(1,40,25,600,87);
        title.TextFrame.TextRange.Text="Highlight these words";
        title.TextFrame.TextRange.Font.Size=32f;
        dynamic first=slide.Shapes.AddShape(1,45,140,125,70);
        dynamic second=slide.Shapes.AddShape(1,208,190,125,70);
        dynamic third=slide.Shapes.AddShape(1,433,233,125,70);
        first.Fill.ForeColor.RGB=0xe75e41;second.Fill.ForeColor.RGB=0x769c0f;third.Fill.ForeColor.RGB=0x3a63f1;
        first.Select(-1);second.Select(0);third.Select(0);
    }
    delegate bool EnumProc(IntPtr w,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent,EnumProc cb,IntPtr data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w,StringBuilder name,int n);
    [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(IntPtr w,uint id,ref Guid riid,[MarshalAs(UnmanagedType.Interface)]out object obj);
    static object Window(IntPtr w){
        object window=null;
        EnumChildWindows(w,delegate(IntPtr pane,IntPtr data){
            var name=new StringBuilder(128);GetClassName(pane,name,128);
            if(name.ToString()=="paneClassDC"){
                var iid=new Guid("00020400-0000-0000-C000-000000000046");object result;
                if(AccessibleObjectFromWindow(pane,0xfffffff0,ref iid,out result)==0&&result!=null){
                    window=result;return false;
                }
            }
            return true;
        },IntPtr.Zero);
        if(window!=null)return window;
        dynamic app=Marshal.GetActiveObject("PowerPoint.Application");
        dynamic win=app.ActiveWindow;
        if((int)win.HWND!=unchecked((int)w.ToInt64()))return null;
        return win;
    }
    internal static Live.Scene Read(IntPtr w){
        try{
            dynamic win=Window(w);
            if(win==null)return null;
            dynamic selection=win.Selection;
            int kind=(int)selection.Type;
            if(kind!=2&&kind!=3)return null;
            dynamic slide=win.View.Slide;
            string prefix=w.ToString()+"|"+(int)slide.SlideID+"|";
            if(kind==3){
                dynamic r=selection.TextRange;
                int count=(int)r.Length;
                if(count<1)return null;
                dynamic font=r.Font;
                int shapeId;
                try{shapeId=(int)selection.ShapeRange.Item(1).Id;}
                catch{shapeId=(int)r.Parent.Parent.Id;}
                var text=new Live.Scene{identity=prefix+"t"+shapeId+"/"+(int)r.Start+"/"+count,
                  size=Math.Round((double)font.Size,1),bold=(int)font.Bold,italic=(int)font.Italic};
                if(text.size<=0||text.bold>0||text.bold< -1||text.italic>0||text.italic< -1)return null;
                text.write=d=>{
                    if(text.size!=d.size)font.Size=(float)d.size;
                    if(text.bold!=d.bold)font.Bold=d.bold;
                    if(text.italic!=d.italic)font.Italic=d.italic;
                };
                return text;
            }
            dynamic shapes=selection.ShapeRange;
            int n=(int)shapes.Count;
            if(n<2||n>24)return null;
            dynamic setup=win.Presentation.PageSetup;
            var scene=new Live.Scene{width=(double)setup.SlideWidth,height=(double)setup.SlideHeight,boxes=new Live.Box[n]};
            var refs=new Dictionary<int,object>();
            for(int i=0;i<n;i++){
                dynamic shape=shapes.Item(i+1);
                if(Math.Abs((double)shape.Rotation)>.01)return null;
                var b=new Live.Box{id=(int)shape.Id,x=(double)shape.Left,y=(double)shape.Top,w=(double)shape.Width,h=(double)shape.Height};
                if(b.w<=0||b.h<=0||b.x<0||b.y<0||b.x+b.w>scene.width+.05||b.y+b.h>scene.height+.05)return null;
                scene.boxes[i]=b;refs.Add(b.id,(object)shape);
            }
            scene.identity=prefix+"s"+String.Join(",",refs.Keys.OrderBy(x=>x));
            scene.write=d=>{
                foreach(var b in d.boxes){
                    dynamic shape=refs[b.id];
                    var before=scene.boxes.First(v=>v.id==b.id);
                    if(Math.Abs(b.x-before.x)>.01)shape.Left=(float)b.x;
                    if(Math.Abs(b.y-before.y)>.01)shape.Top=(float)b.y;
                }
            };
            return scene;
        }catch{return null;}
    }
}
