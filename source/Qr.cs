using System;
using System.Drawing;
using System.Collections.Generic;
using System.Text;

// QR Version 4, byte mode, level L, one RS block, mask 0. ASCII pairing URLs only.
static class Qr {
    static int Mul(int x,int y) {
        int v=0;
        while(y!=0){ if((y&1)!=0)v^=x; x<<=1; if(x>=256)x^=285; y>>=1; }
        return v;
    }
    static bool[,] Matrix(string url) {
        if(url.Length>78)throw new ArgumentException("Pairing URL too long");
        var data=new List<int>{64|(url.Length>>4)};
        int tail=url.Length&15;
        foreach(byte b in Encoding.ASCII.GetBytes(url)){data.Add(tail*16+(b>>4));tail=b&15;}
        data.Add(tail*16);
        for(int i=0;data.Count<80;i++)data.Add(i%2==0?236:17);
        int[] poly={1}; int root=1;
        for(int i=0;i<20;i++){
            var next=new int[poly.Length+1];
            for(int j=0;j<poly.Length;j++){next[j]^=poly[j];next[j+1]^=Mul(poly[j],root);}
            poly=next;root=Mul(root,2);
        }
        int[] ecc=new int[20];
        foreach(int b in data){
            int factor=ecc[0]^b;
            for(int i=0;i<20;i++)ecc[i]=(i<19?ecc[i+1]:0)^Mul(poly[i+1],factor);
        }
        data.AddRange(ecc);
        var m=new bool[33,33]; var used=new bool[33,33];
        Action<int,int,bool> put=(x,y,v)=>{if(x>=0&&y>=0&&x<33&&y<33){m[x,y]=v;used[x,y]=true;}};
        for(int i=0;i<33;i++){put(6,i,i%2==0);put(i,6,i%2==0);}
        for(int a=0;a<3;a++)for(int x=-4;x<=4;x++)for(int y=-4;y<=4;y++){
            int d=Math.Max(Math.Abs(x),Math.Abs(y));
            put((a==1?29:3)+x,(a==2?29:3)+y,d==3||d<=1);
        }
        for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)put(x+26,y+26,Math.Max(Math.Abs(x),Math.Abs(y))!=1);
        for(int i=0;i<15;i++){
            bool v=((0x77C4>>i)&1)!=0;
            put(8,i<6?i:i<8?i+1:18+i,v);
            put(i<8?32-i:i==8?7:14-i,8,v);
        }
        put(8,25,true);
        int k=0;bool up=true;
        for(int col=32;col>0;col-=2){
            if(col==6)col--;
            for(int n=0;n<33;n++)for(int j=0;j<2;j++){
                int x=col-j,y=up?32-n:n;
                if(used[x,y])continue;
                bool bit=k<800&&(data[k/8]&(128>>(k%8)))!=0;
                m[x,y]=bit^((x+y)%2==0);k++;
            }
            up=!up;
        }
        return m;
    }
    internal static string Bits(string url){
        var m=Matrix(url);var s=new StringBuilder();
        for(int y=0;y<33;y++)for(int x=0;x<33;x++)s.Append(m[x,y]?'1':'0');
        return s.ToString();
    }
    public static Bitmap Render(string url,int size) {
        var m=Matrix(url);int unit=size/41,offset=(size-33*unit)/2;
        var img=new Bitmap(size,size);
        using(var g=Graphics.FromImage(img)){
            g.Clear(Color.White);
            for(int x=0;x<33;x++)for(int y=0;y<33;y++)if(m[x,y])g.FillRectangle(Brushes.Black,offset+x*unit,offset+y*unit,unit,unit);
        }
        return img;
    }
}
