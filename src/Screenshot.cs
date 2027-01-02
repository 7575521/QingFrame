using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace QingFrame {
internal static class Screenshot {
    public static int Limit(Rectangle rect,int requested){return Math.Max(0,Math.Min(requested,Math.Min(rect.Width,rect.Height)/2));}
    // Keep the original pixel dimensions. Render only the rounded corner squares at higher resolution, then calculate alpha from their coverage.
    public static Bitmap Crop(Bitmap source,Rectangle region,int radius){
        int r=Limit(region,radius);
        if(r==0)return source.Clone(region,PixelFormat.Format32bppRgb);
        Bitmap output=new Bitmap(region.Width,region.Height,PixelFormat.Format32bppArgb);
        try{
            using(var g=Graphics.FromImage(output)){g.CompositingMode=CompositingMode.SourceCopy;g.DrawImage(source,new Rectangle(0,0,output.Width,output.Height),region,GraphicsUnit.Pixel);}
            ApplyCorners(output,r);
            return output;
        }catch{output.Dispose();throw;}
    }
    // Also used after annotations/rotation. Multiply existing alpha, never make a transparent pixel opaque.
    public static void ApplyCorners(Bitmap output,int requested){
        int r=Limit(new Rectangle(Point.Empty,output.Size),requested);
        for(int y=0;y<r;y++)for(int x=0;x<r;x++){
            int covered=0;
            for(int sy=0;sy<4;sy++)for(int sx=0;sx<4;sx++){
                double dx=r-x-(sx+.5)/4,dy=r-y-(sy+.5)/4;
                if(dx*dx+dy*dy<=r*r)covered++;
            }
            if(covered==16)continue;
            int alpha=(covered*255+8)/16;
            Apply(output,x,y,alpha);Apply(output,output.Width-1-x,y,alpha);
            Apply(output,x,output.Height-1-y,alpha);Apply(output,output.Width-1-x,output.Height-1-y,alpha);
        }
    }
    static void Apply(Bitmap b,int x,int y,int alpha){var c=b.GetPixel(x,y);b.SetPixel(x,y,Color.FromArgb((alpha*c.A+127)/255,c));}
    public static void Copy(Bitmap b,int radius){
        if(radius==0){Clipboard.SetImage(b);return;}
        CopyPng(b);
    }
    public static void CopyPng(Bitmap b){
        using(var png=new MemoryStream()){
            b.Save(png,ImageFormat.Png);png.Position=0;
            var data=new DataObject();data.SetData("PNG",false,png);data.SetImage(b);
            Clipboard.SetDataObject(data,true,5,30);
        }
    }
}
}
