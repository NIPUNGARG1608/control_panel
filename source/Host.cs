using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

sealed class Host : Form {
    class Adapter{
        public IPAddress address,mask;public string name;public int priority;
        public override string ToString(){return name+"   ·   "+address;}
    }
    readonly Color ink=Color.FromArgb(20,25,34),gray=Color.FromArgb(98,109,123),mint=Color.FromArgb(168,245,205);
    Label status,title,note,device,number,foot,networkLabel;
    Button primary,secondary,refresh;
    ComboBox networks;PictureBox qr;CheckBox discover;
    Link link;string lastState="",lastUrl="",code="";Adapter current;
    Timer timer;
    static Font Face(int s,bool bold){return new Font("Segoe UI",s,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
    Label TextAt(string t,int x,int y,int w,int h,int size,bool bold=false){
        var l=new Label{Text=t,Location=new Point(x,y),Size=new Size(w,h),Font=Face(size,bold),ForeColor=ink,TextAlign=ContentAlignment.MiddleLeft};Controls.Add(l);return l;
    }
    Button Btn(string t,int x,int y,int w,int h,bool dark,Action act){
        var b=new Button{Text=t,Location=new Point(x,y),Size=new Size(w,h),Font=Face(14,true),BackColor=dark?ink:Color.FromArgb(229,234,239),ForeColor=dark?mint:ink,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;b.Click+=(o,e)=>act();Controls.Add(b);return b;
    }
    static List<Adapter> Find(){
        var list=new List<Adapter>();
        foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
            if(nic.OperationalStatus!=OperationalStatus.Up||nic.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
            foreach(var u in nic.GetIPProperties().UnicastAddresses){
                if(u.Address.AddressFamily!=AddressFamily.InterNetwork||u.IPv4Mask==null)continue;
                var a=u.Address.GetAddressBytes();
                if(!(a[0]==10||a[0]==172&&a[1]>=16&&a[1]<=31||a[0]==192&&a[1]==168))continue;
                bool hot=nic.Description.Contains("Wi-Fi Direct")||u.Address.ToString()=="192.168.137.1";
                list.Add(new Adapter{address=u.Address,mask=u.IPv4Mask,name=hot?"Windows hotspot  ·  "+nic.Name:nic.Name,priority=nic.NetworkInterfaceType==NetworkInterfaceType.Wireless80211?0:hot?1:nic.Name.StartsWith("vEthernet")?3:2});
            }
        }
        return list.OrderBy(x=>x.priority).ToList();
    }
    void RefreshList(){
        string before=networks.SelectedItem==null?"":networks.SelectedItem.ToString();
        networks.Items.Clear();
        foreach(var item in Find())networks.Items.Add(item);
        if(networks.Items.Count>0)networks.SelectedIndex=Math.Max(0,networks.FindStringExact(before));
        networkLabel.Text=networks.Items.Count==0?"No private IPv4 network found. Join Wi-Fi or a hotspot, then refresh.":"CHOOSE A PRIVATE WI-FI OR HOTSPOT";
        primary.Enabled=networks.Items.Count>0;
    }
    void End(){
        if(link!=null)link.Dispose();link=null;current=null;lastState="";RefreshList();UpdateView();
    }
    void StartOrApprove(){
        if(link==null){
            current=networks.SelectedItem as Adapter;if(current==null)return;
            try{link=new Link(current.address,current.mask,41862);}
            catch(SocketException){try{link=new Link(current.address,current.mask,0);}catch(Exception ex){MessageBox.Show(ex.Message);return;}}
        } else if(link.Status=="Confirm")link.Approve(code);
        else if(link.Status=="Ready")link.Reset();else {End();return;}
        UpdateView();
    }
    void UpdateView(){
        if(link!=null)link.Tick();
        string state=link==null?"Idle":link.Status;
        if(state=="Ready"&&lastUrl!=link.Url)lastState="";
        if(state!=lastState){
            bool idle=state=="Idle",ready=state=="Ready",check=state=="Confirm";
            networks.Enabled=refresh.Enabled=idle;
            discover.Enabled=idle||ready;
            qr.Visible=ready;number.Visible=!ready;
            status.Text=state=="Idle"?"OFFLINE":state.ToUpperInvariant();
            status.BackColor=idle?Color.FromArgb(227,232,240):mint;
            code=link==null?"":link.Match;
            title.Text=idle?"Connect your phone":ready?"Scan with your camera":check?"Do the numbers match?":state=="Connected"?"Your phone is connected":"Waiting for your phone";
            number.Text=check&&code.Length==6?code.Substring(0,3)+" "+code.Substring(3):"";number.Invalidate();
            note.Text=idle?"Choose a trusted network above. Start pairing, then scan the QR code from your phone.":ready?"Open the link on your phone. Check the number on both screens before allowing access.":check?"Approve only if this number appears on your phone. Reject any unexpected request.":"Switch to a supported app on this computer. Controls follow the active window. Close ControlPad to stop sharing.";
            device.Text=idle?"No phone app required":ready?Environment.MachineName+"   ·   "+link.Address:"Phone   ·   "+link.Peer;
            primary.Text=idle?"Start pairing":ready?"New QR code":check?"Allow this phone":"Disconnect";
            secondary.Visible=!idle;secondary.Text=check?"Reject":"Stop";
            if(ready){lastUrl=link.Url;var old=qr.Image;qr.Image=Qr.Render(lastUrl,Math.Min(qr.Width,qr.Height));if(old!=null)old.Dispose();}
            lastState=state;
        }
        if(state=="Idle")foot.Text="Use your own Wi-Fi or personal hotspot. The local connection uses HTTP.";
        else if(state=="Ready")foot.Text=(link.Reached==0?"Waiting for phone":"Phone reached the laptop")+"    ·    QR refresh in "+link.Remaining+"s";
        else if(state=="Confirm")foot.Text="Request expires in "+link.Remaining+"s";
        else foot.Text=state=="Connected"?"Active   ·   "+Desk.Current+"          Last input   ·   "+Desk.LastAction:"Reopen the same tab within two minutes, or disconnect and pair again.";
    }
    public Host(){
        Text="ControlPad 0.2  /  Web apps";AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(714,583);StartPosition=FormStartPosition.CenterScreen;MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedSingle;
        BackColor=Color.FromArgb(246,248,251);Font=Face(14,false);
        var mark=TextAt("C",26,20,40,40,28,true);mark.BackColor=ink;mark.ForeColor=mint;mark.TextAlign=ContentAlignment.MiddleCenter;
        TextAt("ControlPad",76,18,320,44,25,true);
        status=TextAt("",518,24,166,32,12,true);status.TextAlign=ContentAlignment.MiddleCenter;
        networkLabel=TextAt("",26,71,670,24,12,true);networkLabel.ForeColor=gray;
        networks=new ComboBox{Location=new Point(30,101),Width=550,DropDownStyle=ComboBoxStyle.DropDownList,Font=Face(16,false)};
        Controls.Add(networks);refresh=Btn("Refresh",590,99,94,32,false,RefreshList);
        qr=new PictureBox{Location=new Point(30,156),Size=new Size(248,248),BackColor=Color.White,SizeMode=PictureBoxSizeMode.CenterImage};Controls.Add(qr);
        number=TextAt("",30,156,248,248,38,true);number.BackColor=ink;number.ForeColor=mint;number.TextAlign=ContentAlignment.MiddleCenter;
        number.Paint+=(o,e)=>{
            if(number.Text!="")return;
            var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.ScaleTransform(number.Width/248f,number.Height/248f);
            using(var pen=new Pen(mint,4)){
               pen.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
               g.DrawRectangle(pen,37,85,128,83);g.DrawLine(pen,27,178,169,178);
               g.DrawArc(pen,73,104,56,52,225,90);g.DrawArc(pen,84,115,34,31,225,90);
               g.DrawEllipse(pen,99,127,4,4);
               using(var dark=new SolidBrush(ink))g.FillRectangle(dark,142,96,78,100);
               g.DrawRectangle(pen,153,107,54,88);g.DrawLine(pen,174,185,186,185);
               using(var br=new SolidBrush(mint))for(int i=0;i<4;i++)g.FillEllipse(br,165+18*(i%2),126+18*(i/2),12,12);
               if(lastState=="Connected"){g.DrawLines(pen,new[]{new Point(91,56),new Point(101,66),new Point(119,45)});}
            }
        };
        title=TextAt("",300,153,394,46,24,true);note=TextAt("",302,203,370,80,16);note.ForeColor=gray;
        device=TextAt("",302,286,382,42,14,true);
        primary=Btn("",306,342,219,50,true,StartOrApprove);
        secondary=Btn("Stop",537,342,142,50,false,()=>{if(link!=null&&link.Status=="Confirm"){link.Reset();UpdateView();}else End();});
        discover=new CheckBox{Text="Discover desktop buttons",Location=new Point(30,416),AutoSize=true,Checked=true,Font=Face(14,false)};Controls.Add(discover);discover.CheckedChanged+=(o,e)=>Desk.Discovery=discover.Checked;
        var web=new CheckBox{Text="Detect web apps from address bar",Location=new Point(245,416),AutoSize=true,Checked=true,Font=Face(14,false)};
        Controls.Add(web);web.CheckedChanged+=(o,e)=>WebApps.Enabled=web.Checked;
        var help=Btn("Connection help",525,412,159,32,false,()=>MessageBox.Show(this,
            "Shared Wi-Fi  ·  Join the same trusted network. Choose Wi-Fi on this laptop.\n\nPhone hotspot  ·  Switch on the phone hotspot and join it from Windows. Choose Wi-Fi and scan the QR using that same phone.\n\nWindows hotspot  ·  Turn on Mobile hotspot in Windows Settings. Join it from your phone. Refresh and choose the hotspot adapter.\n\nIf the phone cannot reach the laptop, check Windows Firewall access for this app on private networks. Avoid guest Wi-Fi and isolated hotspots. Try the other hotspot direction.\n\nWeb apps  -  Open a Canva design in Chrome, then click the canvas. Supported editors and YouTube videos get their own controls. The active address stays on this PC. Turn detection off to use the standard browser controls.\n\nOnly use a network you trust. HTTP and WebSocket traffic is unencrypted. Stop ends the session. Switching networks requires a new pairing.","Connection help"));
        foot=TextAt("",26,456,663,50,14);foot.ForeColor=gray;
        Practice sandbox=null;
        Btn("Practice controls",30,508,190,46,true,()=>{
            if(sandbox==null||sandbox.IsDisposed){sandbox=new Practice();sandbox.Show(this);}
            else {sandbox.WindowState=FormWindowState.Normal;sandbox.Activate();}
        });
        Btn("New PowerPoint sample",234,508,225,46,false,()=>{
            try{OfficeSelection.CreateSample();}
            catch(Exception ex){MessageBox.Show(this,"PowerPoint could not create the sample. Try Practice controls or open a blank local presentation manually.\n\n"+ex.Message,"PowerPoint");}
        });
        TextAt("Opens a new, unsaved slide.",470,507,220,46,14).ForeColor=gray;
        RefreshList();UpdateView();
        int ticks=0;
        timer=new Timer{Interval=300};timer.Tick+=(o,e)=>{
            if(++ticks%10==0&&link!=null&&!Find().Any(a=>a.address.Equals(current.address)&&a.name==current.name)){End();foot.Text="Network changed. Select the new network to pair again.";return;}
            UpdateView();
        };timer.Start();
        FormClosed+=(o,e)=>{timer.Stop();if(link!=null)link.Dispose();};
    }
    [STAThread] static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Host());}
}


