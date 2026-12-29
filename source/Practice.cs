using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;

sealed class Practice : Form {
    static readonly object sync=new object();
    static Live.Scene shapes,text;
    static bool typography;static int version;
    static IntPtr active;
    readonly Timer timer=new Timer{Interval=65};
    internal static bool Matches(IntPtr h){lock(sync)return h!=IntPtr.Zero&&h==active;}
    internal static Live.Scene GetScene(){
        lock(sync){
            if(shapes==null)return null;
            var scene=(typography?text:shapes).Copy();
            scene.write=d=>{lock(sync){
                if(!Live.Same(scene,typography?text:shapes))throw new InvalidOperationException();
                if(typography)text=d.Copy();else shapes=d.Copy();
            }};
            return scene;
        }
    }
    internal static void Reset(){
        lock(sync){
            version++;typography=false;
            shapes=new Live.Scene{identity="practice-s"+version,width=720,height=400,boxes=new[]{
                new Live.Box{id=1,x=50,y=50,w=130,h=90},
                new Live.Box{id=2,x=206,y=150,w=130,h=90},
                new Live.Box{id=3,x=438,y=254,w=130,h=90}}};
            text=new Live.Scene{identity="practice-t"+version,size=48};
        }
    }
    internal static void Switch(bool t){lock(sync)typography=t;}
    public Practice(){
        Reset();Text="ControlPad  /  Practice";ClientSize=new Size(796,576);BackColor=Color.FromArgb(16,19,21);
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
        string[] labels={"Three shapes","Text","Reset"};
        for(int i=0;i<3;i++){
            int j=i;
            var b=new Button{Text=labels[i],Left=38+i*148,Top=24,Width=135,Height=42,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",10,FontStyle.Bold),BackColor=Color.FromArgb(168,245,205)};
            b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>{if(j==2)Reset();else Switch(j==1);Invalidate();};Controls.Add(b);
        }
        Shown+=(s,e)=>{lock(sync)active=Handle;timer.Start();};
        FormClosed+=(s,e)=>{lock(sync)active=IntPtr.Zero;timer.Dispose();};
        timer.Tick+=(s,e)=>Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);var g=e.Graphics;g.ScaleTransform(ClientSize.Width/796f,ClientSize.Height/576f);
        var scene=GetScene();
        using(var f=new Font("Segoe UI",11)){
            g.DrawString(scene.Text?"Slide to change the type size on your phone.":"Try Align top, then drag the spacing slider on your phone.",f,Brushes.White,36,80);
            g.DrawString("PRACTICE     /     Keep this window active. Changes stay here.",f,Brushes.Silver,36,534);
        }
        g.TranslateTransform(38,116);g.FillRectangle(Brushes.White,0,0,720,400);g.SetClip(new Rectangle(0,0,720,400));
        if(scene.Text){
            var style=(scene.bold==-1?FontStyle.Bold:FontStyle.Regular)|(scene.italic==-1?FontStyle.Italic:FontStyle.Regular);
            using(var f=new Font("Segoe UI",(float)scene.size,style,GraphicsUnit.Pixel))
            using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                g.DrawString("Create.",f,Brushes.Black,new RectangleF(0,0,720,400),fmt);
        }else{
            var colors=new[]{Color.FromArgb(65,94,231),Color.FromArgb(15,156,118),Color.FromArgb(241,99,58)};
            foreach(var b in scene.boxes)using(var br=new SolidBrush(colors[b.id-1]))
            using(var f=new Font("Segoe UI",22,FontStyle.Bold))
            {g.FillRectangle(br,(float)b.x,(float)b.y,(float)b.w,(float)b.h);g.DrawString("0"+b.id,f,Brushes.White,(float)b.x+14,(float)b.y+20);}
        }
    }
}
