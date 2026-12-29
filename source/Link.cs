using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;
using System.Reflection;

sealed class Link : IDisposable {
    internal static string Secret(){
        byte[] b=new byte[24];
        using(var rng=RandomNumberGenerator.Create())rng.GetBytes(b);
        return Convert.ToBase64String(b).Replace('/','_').Replace('+','-');
    }
    static byte[] Page(){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("pad.html"))
        using(var m=new MemoryStream()){stream.CopyTo(m);return m.ToArray();}
    }
    static readonly byte[] html=Page();
    internal readonly string Address;
    internal string Url {get{lock(this)return "http://"+Address+"/#"+invite;}}
    readonly TcpListener listener;
    readonly IPAddress local,mask;
    string invite=Secret(),session="",peer="",match="";
    DateTime expires=DateTime.UtcNow.AddMinutes(3),last;
    bool approved,stopped;
    TcpClient controller;
    int sockets=0;
    internal int Reached;
    internal string Status {get{lock(this){
        if(stopped)return "Stopped";
        if(!approved)return session==""?"Ready":"Confirm";
        return controller!=null?"Connected":"Reconnecting";
    }}}
    internal string Match { get{lock(this)return match;}}
    internal string Peer { get{lock(this)return peer;}}
    internal int Remaining {get{lock(this)return Math.Max(0,(int)Math.Ceiling((expires-DateTime.UtcNow).TotalSeconds));}}
    internal Link(IPAddress ip,IPAddress mask,int port){
        this.local=ip;this.mask=mask;
        listener=new TcpListener(ip,port);listener.ExclusiveAddressUse=true;listener.Start(8);
        Address=listener.LocalEndpoint.ToString();
        new Thread(Accept){IsBackground=true}.Start();
    }
    internal void Approve(string code){lock(this){
        if(!stopped && session!="" && code==match && !approved && controller!=null && expires>DateTime.UtcNow){approved=true;last=DateTime.UtcNow;}
    }}
    internal void Reset(){lock(this){
        if(controller!=null)controller.Close();
        controller=null;invite=Secret();session="";peer="";match="";approved=false;
        expires=DateTime.UtcNow.AddMinutes(3); Reached=0;
    }}
    internal void Tick(){lock(this){
        if(!approved&&DateTime.UtcNow>=expires || approved&&controller==null&&DateTime.UtcNow>last.AddMinutes(2))Reset();
    }}
    public void Dispose(){lock(this){stopped=true;listener.Stop();Reset();}}
    void Accept(){
        try{
            for(;;){
                var c=listener.AcceptTcpClient();
                if(Interlocked.Increment(ref sockets)>12){Interlocked.Decrement(ref sockets);c.Close();continue;}
                ThreadPool.QueueUserWorkItem(_=>{try{using(c)Serve(c);}catch(Exception){}finally{
                    lock(this){if(controller==c){controller=null;last=DateTime.UtcNow;if(!approved)Reset();}}
                    Interlocked.Decrement(ref sockets);
                }});
            }
        }catch(SocketException){}catch(ObjectDisposedException){}
    }
    static void Write(Stream s,string msg){var b=Encoding.ASCII.GetBytes(msg);s.Write(b,0,b.Length);}
    internal static bool SameNet(IPAddress ip, IPAddress local,IPAddress mask){
        var a=ip.GetAddressBytes();var b=local.GetAddressBytes();var m=mask.GetAddressBytes();
        if(a.Length!=4||b.Length!=4||m.Length!=4)return false;
        for(int i=0;i<4;i++)if((a[i]&m[i])!=(b[i]&m[i]))return false;
        return true;
    }
    void Serve(TcpClient c){
        var remote=((IPEndPoint)c.Client.RemoteEndPoint).Address;
        if(!SameNet(remote,local,mask))return;
        c.NoDelay=true;c.ReceiveTimeout=6000;c.SendTimeout=3000;
        var s=c.GetStream(); var buf=new byte[8192];int n=0;
        while(n<buf.Length){
            int b=s.ReadByte();if(b<0)return;buf[n++]=(byte)b;
            if(n>=4&&buf[n-4]==13&&buf[n-3]==10&&buf[n-2]==13&&buf[n-1]==10)break;
        }
        if(n==buf.Length)return;
        string[] lines=Encoding.ASCII.GetString(buf,0,n).Split(new[]{"\r\n"},StringSplitOptions.RemoveEmptyEntries);
        var h=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        for(int i=1;i<lines.Length;i++){int k=lines[i].IndexOf(':');if(k>0)h[lines[i].Substring(0,k)]=lines[i].Substring(k+1).Trim();}
        if(h["Host"]!=Address)return;
        if(lines[0]=="GET / HTTP/1.1"){
            Interlocked.Increment(ref Reached);
            Write(s,"HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nX-Frame-Options: DENY\r\nReferrer-Policy: no-referrer\r\nContent-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; connect-src ws://"+Address+"; img-src data:; frame-ancestors 'none'; base-uri 'none'\r\nConnection: close\r\nContent-Length: "+html.Length+"\r\n\r\n");
            s.Write(html,0,html.Length);return;
        }
        if(lines[0]!="GET /pad HTTP/1.1"||h["Origin"]!="http://"+Address||!h["Upgrade"].Equals("websocket",StringComparison.OrdinalIgnoreCase)||h["Sec-WebSocket-Version"]!="13")return;
        string key=h["Sec-WebSocket-Key"];if(Convert.FromBase64String(key).Length!=16)return;
        using(var sha=SHA1.Create()){
            string accept=Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key+"258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
            Write(s,"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: "+accept+"\r\n\r\n");
        }
        var json=new JavaScriptSerializer(){MaxJsonLength=16000,RecursionLimit=5};
        var hello=Read(s);
        lock(this){
            Tick();
            if(stopped||controller!=null){Send(s,"{\"status\":\"denied\"}");return;}
            if(hello=="join:"+invite && session=="" && invite!=""){
                invite="";peer=remote.ToString();session=Secret();match=BitConverter.ToUInt32(Convert.FromBase64String(Secret().Replace('_','/').Replace('-','+')),0).ToString("D10").Substring(4);
                expires=DateTime.UtcNow.AddSeconds(60); controller=c;
                Send(s,json.Serialize(new{status="pending",code=match,host=Environment.MachineName}));
            }else if(hello=="resume:"+session && session!=""&&approved&&remote.ToString()==peer){
                controller=c;
            }else {Send(s,"{\"status\":\"denied\"}");return;}
        }
        bool welcome=false;int count=0;DateTime period=DateTime.UtcNow;
        while(true){
            string msg=Read(s);
            if(DateTime.UtcNow>period.AddSeconds(1)){period=DateTime.UtcNow;count=0;}
            if(++count>45)return;
            string reply=null;
            lock(this){
                if(stopped||controller!=c)return;
                if(!approved){if(expires<=DateTime.UtcNow)return;reply="{\"status\":\"pending\"}";}
                else if(!welcome){welcome=true;reply=json.Serialize(new{status="paired",token=session,host=Environment.MachineName});}
                else if(msg=="leave"){Reset();return;}
            }
            if(reply==null)lock(typeof(Desk)){
                lock(this){if(stopped||controller!=c||!approved)return;}
                if(msg=="state")reply=Desk.Snapshot(json);
                else if(msg.StartsWith("do:")){
                    string[] p=msg.Split(':');
                    if(p.Length!=3||p[2].Length>50)return;
                    reply=json.Serialize(new{status="result",ok=Desk.Execute(p[1],p[2]),id=p[2]});
                }else return;
            }
            Send(s,reply);
        }
    }
    // Only small, masked, complete client messages are accepted.
    static string Read(Stream s){
        while(true){
            int op=s.ReadByte(),size=s.ReadByte();
            if((op!=129&&op!=137)||size<128)throw new IOException();
            size&=127;
            if(size>125)throw new IOException();
            byte[] mask=new byte[4],payload=new byte[size];
            for(int i=0;i<4;i++)mask[i]=(byte)Byte(s);
            for(int i=0;i<size;i++)payload[i]=(byte)(Byte(s)^mask[i%4]);
            if(op==137){s.WriteByte(138);s.WriteByte((byte)size);s.Write(payload,0,size);continue;}
            return Encoding.ASCII.GetString(payload);
        }
    }
    static int Byte(Stream s){int n=s.ReadByte();if(n<0)throw new IOException();return n;}
    static void Send(Stream s,string message){
        var data=Encoding.UTF8.GetBytes(message);
        s.WriteByte(129);
        if(data.Length<126)s.WriteByte((byte)data.Length);
        else{s.WriteByte(126);s.WriteByte((byte)(data.Length>>8));s.WriteByte((byte)data.Length);}
        s.Write(data,0,data.Length);
    }
}

