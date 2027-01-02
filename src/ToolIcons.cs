using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QingFrame {
internal enum ToolIcon {
    Move, Pen, Line, Arrow, Box, Ellipse, Text, Crop, Color, Width, Font, Trash,
    Undo, Redo, RotateLeft, RotateRight, Rotate, Apply, Fit, Copy, Save, SaveAs,
    Cancel, Read, Record, Full, Reselect, Radius
}
// Small, resolution-independent line drawings. No icon font or external SVG library.
internal static class ToolIcons {
    public static ToolIcon ForTool(MarkTool t){
        switch(t){case MarkTool.Move:return ToolIcon.Move;case MarkTool.Pen:return ToolIcon.Pen;case MarkTool.Line:return ToolIcon.Line;
        case MarkTool.Arrow:return ToolIcon.Arrow;case MarkTool.Box:return ToolIcon.Box;case MarkTool.Ellipse:return ToolIcon.Ellipse;
        case MarkTool.Text:return ToolIcon.Text;default:return ToolIcon.Crop;}
    }
    public static ToolIcon ForJob(Job j){
        switch(j){case Job.Copy:return ToolIcon.Copy;case Job.Save:return ToolIcon.Save;case Job.Edit:return ToolIcon.Pen;
        case Job.Read:return ToolIcon.Read;case Job.Record:return ToolIcon.Record;case Job.Full:return ToolIcon.Full;default:return ToolIcon.Cancel;}
    }
    static void Lines(Graphics g,Pen p,params float[] xy){
        var points=new PointF[xy.Length/2];for(int i=0;i<points.Length;i++)points[i]=new PointF(xy[2*i],xy[2*i+1]);
        g.DrawLines(p,points);
    }
    public static void Draw(Graphics g,ToolIcon icon,Rectangle area,Color color){
        var state=g.Save();
        try{
            float size=Math.Max(1,Math.Min(area.Width,area.Height));g.TranslateTransform(area.X+(area.Width-size)/2f,area.Y+(area.Height-size)/2f);g.ScaleTransform(size/24,size/24);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            using(var p=new Pen(color,1.65f))using(var b=new SolidBrush(color)){
                p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                switch(icon){
                    case ToolIcon.Move:
                        Lines(g,p,12,3,12,21);Lines(g,p,3,12,21,12);
                        Lines(g,p,8,7,12,3,16,7);Lines(g,p,8,17,12,21,16,17);
                        Lines(g,p,7,8,3,12,7,16);Lines(g,p,17,8,21,12,17,16);break;
                    case ToolIcon.Pen:Lines(g,p,4,20,5,15,16,4,20,8,9,19,4,20);Lines(g,p,13,7,17,11);break;
                    case ToolIcon.Line:Lines(g,p,4,20,20,4);break;
                    case ToolIcon.Arrow:Lines(g,p,4,20,20,4,20,12);Lines(g,p,20,4,12,4);break;
                    case ToolIcon.Box:g.DrawRectangle(p,4,5,16,14);break;
                    case ToolIcon.Ellipse:g.DrawEllipse(p,4,5,16,14);break;
                    case ToolIcon.Text:Lines(g,p,4,7,4,4,20,4,20,7);Lines(g,p,12,4,12,20);Lines(g,p,8,20,16,20);break;
                    case ToolIcon.Crop:Lines(g,p,7,3,7,17,21,17);Lines(g,p,3,7,17,7,17,21);break;
                    case ToolIcon.Color:
                        g.DrawEllipse(p,3,3,18,18);g.FillEllipse(b,7,7,4,4);g.FillEllipse(b,13,6,3,3);g.FillEllipse(b,15,12,3,3);g.FillEllipse(b,8,14,4,4);break;
                    case ToolIcon.Width:Lines(g,p,4,6,20,6);using(var wide=new Pen(color,3)){wide.StartCap=wide.EndCap=LineCap.Round;g.DrawLine(wide,4,12,20,12);wide.Width=4.5f;g.DrawLine(wide,4,19,20,19);}break;
                    case ToolIcon.Font:Lines(g,p,3,20,10,4,17,20);Lines(g,p,6,14,14,14);Lines(g,p,17,10,21,10,21,20);break;
                    case ToolIcon.Trash:Lines(g,p,4,6,20,6);Lines(g,p,7,6,8,21,16,21,17,6);Lines(g,p,9,6,9,3,15,3,15,6);Lines(g,p,11,10,11,17);Lines(g,p,14,10,14,17);break;
                    case ToolIcon.Undo:case ToolIcon.Redo:
                        if(icon==ToolIcon.Redo){g.TranslateTransform(24,0);g.ScaleTransform(-1,1);}
                        Lines(g,p,9,5,3,11,9,17);g.DrawBezier(p,3,11,12,4,21,8,21,19);break;
                    case ToolIcon.RotateLeft:case ToolIcon.RotateRight:case ToolIcon.Rotate:
                        if(icon==ToolIcon.RotateLeft){g.TranslateTransform(24,0);g.ScaleTransform(-1,1);}
                        g.DrawArc(p,4,4,16,16,-138,292);Lines(g,p,19,3,19,9,13,9);
                        if(icon==ToolIcon.Rotate)g.DrawRectangle(p,9,9,6,6);break;
                    case ToolIcon.Apply:Lines(g,p,4,12,10,18,20,5);break;
                    case ToolIcon.Fit:case ToolIcon.Full:case ToolIcon.Reselect:
                        Lines(g,p,3,9,3,3,9,3);Lines(g,p,15,3,21,3,21,9);Lines(g,p,21,15,21,21,15,21);Lines(g,p,9,21,3,21,3,15);
                        if(icon==ToolIcon.Fit)g.DrawRectangle(p,7,7,10,10);
                        if(icon==ToolIcon.Reselect){Lines(g,p,8,12,16,12);Lines(g,p,12,8,12,16);}break;
                    case ToolIcon.Copy:g.DrawRectangle(p,8,8,12,13);Lines(g,p,5,16,4,16,4,3,16,3,16,5);break;
                    case ToolIcon.Save:case ToolIcon.SaveAs:
                        Lines(g,p,4,3,16,3,20,7,20,21,4,21,4,3);Lines(g,p,8,3,8,9,16,9,16,3);
                        Lines(g,p,7,21,7,14,17,14,17,21);
                        if(icon==ToolIcon.SaveAs){g.FillRectangle(b,15,16,7,6);using(var q=new Pen(Color.White,1.2f)){g.DrawLine(q,16,19,21,19);g.DrawLine(q,18.5f,16.5f,18.5f,21.5f);}}break;
                    case ToolIcon.Cancel:Lines(g,p,5,5,19,19);Lines(g,p,19,5,5,19);break;
                    case ToolIcon.Read:
                        Lines(g,p,3,8,3,3,8,3);Lines(g,p,16,3,21,3,21,8);Lines(g,p,3,16,3,21,8,21);Lines(g,p,16,21,21,21,21,16);
                        Lines(g,p,7,8,17,8);Lines(g,p,7,12,17,12);Lines(g,p,7,16,13,16);break;
                    case ToolIcon.Record:g.DrawEllipse(p,3,3,18,18);g.FillEllipse(b,8,8,8,8);break;
                    case ToolIcon.Radius:Lines(g,p,3,21,3,9);g.DrawArc(p,3,3,12,12,180,90);Lines(g,p,9,3,21,3);Lines(g,p,21,3,21,21,3,21);break;
                }
            }
        }finally{g.Restore(state);}
    }
}
internal sealed class IconLegend : Control {
    readonly ToolIcon icon;
    public IconLegend(ToolIcon icon){this.icon=icon;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);AccessibleRole=AccessibleRole.StaticText;}
    protected override void OnPaint(PaintEventArgs e){
        var d=Math.Min(20,Math.Max(1,Math.Min(Width,Height)-4));
        ToolIcons.Draw(e.Graphics,icon,new Rectangle((Width-d)/2,(Height-d)/2,d,d),Ui.Sub);
    }
}
}
