using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace QingFrame {
// Editable annotations are a separate top layer until PNG/clipboard export.
internal sealed class TextAnnotation {
    public Guid Id=Guid.NewGuid();
    public string Text="",Family="Microsoft YaHei UI";
    public FontStyle Style=FontStyle.Regular;
    public PointF Center;
    public float Size=28,Angle;
    public Color Color=Color.Red;
    PointF[][] clips=new PointF[0][];
    public void ClipTo(Rectangle area){
        var points=new[]{new PointF(area.Left,area.Top),new PointF(area.Right,area.Top),new PointF(area.Right,area.Bottom),new PointF(area.Left,area.Bottom)};
        for(int i=0;i<points.Length;i++){var p=Local(points[i]);points[i]=new PointF(p.X/Size,p.Y/Size);}
        var next=new PointF[clips.Length+1][];Array.Copy(clips,next,clips.Length);next[clips.Length]=points;clips=next;
    }
    public TextAnnotation Copy(){return (TextAnnotation)MemberwiseClone();}
    public Font MakeFont(float scale=1){
        try{return new Font(Family,Math.Max(1,Size*scale),Style,GraphicsUnit.Pixel);}
        catch{return new Font("Microsoft YaHei UI",Math.Max(1,Size*scale),FontStyle.Regular,GraphicsUnit.Pixel);}
    }
    public RectangleF Bounds(Graphics g,bool placeholder){
        using(var font=MakeFont())using(var fmt=new StringFormat(StringFormat.GenericTypographic)){
            string s=Text.Length==0&&placeholder?"点击输入文本":Text;
            var m=g.MeasureString(s.Length==0?" ":s,font,new SizeF(100000,100000),fmt);
            float w=Math.Max(Size*.8f,m.Width+Size*.45f),h=Math.Max(Size*1.35f,m.Height+Size*.28f);
            return new RectangleF(-w/2,-h/2,w,h);
        }
    }
    public PointF World(PointF p){
        double r=Angle*Math.PI/180,c=Math.Cos(r),s=Math.Sin(r);
        return new PointF(Center.X+(float)(p.X*c-p.Y*s),Center.Y+(float)(p.X*s+p.Y*c));
    }
    public PointF Local(PointF p){
        double r=-Angle*Math.PI/180,c=Math.Cos(r),s=Math.Sin(r),x=p.X-Center.X,y=p.Y-Center.Y;
        return new PointF((float)(x*c-y*s),(float)(x*s+y*c));
    }
    public void Draw(Graphics g,bool placeholder){
        if(Text.Length==0&&!placeholder)return;
        var state=g.Save();
        try{
            var b=Bounds(g,placeholder);
            g.TranslateTransform(Center.X,Center.Y);g.RotateTransform(Angle);
            foreach(var clip in clips){using(var path=new GraphicsPath()){var polygon=Array.ConvertAll(clip,p=>new PointF(p.X*Size,p.Y*Size));path.AddPolygon(polygon);g.SetClip(path,CombineMode.Intersect);}}
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var font=MakeFont())using(var brush=new SolidBrush(Text.Length==0?System.Drawing.Color.FromArgb(130,Color):Color))
            using(var fmt=new StringFormat(StringFormat.GenericTypographic)){
                fmt.Alignment=StringAlignment.Center;fmt.LineAlignment=StringAlignment.Center;
                g.DrawString(Text.Length==0?"点击输入文本":Text,font,brush,b,fmt);
            }
        }finally{g.Restore(state);}
    }
}
internal sealed class ImageTextChange : ImageEdit {
    readonly Guid id;
    readonly TextAnnotation value;
    public ImageTextChange(TextAnnotation value){this.value=value.Copy();id=value.Id;}
    public ImageTextChange(Guid id){this.id=id;}
    public override Bitmap Apply(Bitmap image){return image;}
    public override void ApplyText(List<TextAnnotation> text,Size before,Size after){
        int index=text.FindIndex(t=>t.Id==id);
        if(value==null){if(index>=0)text.RemoveAt(index);return;}
        if(index<0)text.Add(value.Copy());else text[index]=value.Copy();
    }
}
}
