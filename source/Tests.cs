using System;
using System.Windows.Forms;
using System.Net;
using System.Drawing;
using System.Collections.Generic;
class Tests {
    internal static volatile string App="Excel";
    internal static volatile string Exe="sample",Address="",Focus="page";
    static List<string> history=new List<string>();
    internal static void Record(string id){lock(history)history.Add(id);}
    [STAThread] static void Main(){
        Desk.Discovery=false;Practice.Reset();
        Application.EnableVisualStyles();
        using(var host=new Host())using(var bitmap=new Bitmap(host.Width,host.Height)){
            host.DrawToBitmap(bitmap,new Rectangle(0,0,host.Width,host.Height));
            if(Environment.GetEnvironmentVariable("CP_TEST_HOST")!=null)bitmap.Save(Environment.GetEnvironmentVariable("CP_TEST_HOST"));
        }
        var ip=IPAddress.Parse("192.168.137.1");var mask=IPAddress.Parse("255.255.255.0");
        if(!Link.SameNet(IPAddress.Parse("192.168.137.66"),ip,mask)||Link.SameNet(IPAddress.Parse("192.168.136.2"),ip,mask))throw new Exception("Subnet rule failed");
        if(Desk.Profile("POWERPNT")!="PowerPoint"||Desk.Profile("cmd")!="Desktop")throw new Exception("Mapping failed");
        using(var link=new Link(IPAddress.Loopback,IPAddress.Parse("255.0.0.0"),0)){
            Console.WriteLine(link.Url);
            Console.WriteLine(Qr.Bits(link.Url));
            for(;;){
                var line=Console.ReadLine();if(line==null||line=="quit")return;
                link.Tick();
                if(line.StartsWith("approve:"))link.Approve(line.Substring(8));
                if(line.StartsWith("app:"))App=line.Substring(4);
                if(line.StartsWith("exe:"))Exe=line.Substring(4);
                if(line.StartsWith("address:"))Address=line.Substring(8);
                if(line.StartsWith("focus:"))Focus=line.Substring(6);
                if(line.StartsWith("web:"))WebApps.Enabled=line=="web:on";
                if(line=="text")Practice.Switch(true);if(line=="shapes")Practice.Switch(false);if(line=="reset")link.Reset();
                if(line=="reached")Console.WriteLine(link.Reached);else if(line=="match")Console.WriteLine(link.Match);
                else if(line=="history"){lock(history)Console.WriteLine(String.Join(",",history));}
                else if(line=="url")Console.WriteLine(link.Url);
                else Console.WriteLine(link.Status);
            }
        }
    }
}



