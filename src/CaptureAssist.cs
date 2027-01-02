using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace QingFrame {
// All coordinates below are physical screenshot pixels, relative to the frozen desktop.
internal static class CaptureAssist {
    internal const int SampleSide=19, Zoom=7, Pad=7, CaptionHeight=24, CrossRadius=30;
    internal const int LensWidth=SampleSide*Zoom+Pad*2, LensHeight=LensWidth+CaptionHeight;
    public static Rectangle Sample(Point cursor){return new Rectangle(cursor.X-SampleSide/2,cursor.Y-SampleSide/2,SampleSide,SampleSide);}
    public static Rectangle Lens(Point cursor,Rectangle work){
        if(work.Width<LensWidth||work.Height<LensHeight)return Rectangle.Empty;
        int gap=CrossRadius+6;int x=cursor.X+gap,y=cursor.Y+gap;
        if(x+LensWidth>work.Right)x=cursor.X-LensWidth-gap;
        if(y+LensHeight>work.Bottom)y=cursor.Y-LensHeight-gap;
        return new Rectangle(Desktop.Clamp(x,work.Left,work.Right-LensWidth),Desktop.Clamp(y,work.Top,work.Bottom-LensHeight),LensWidth,LensHeight);
    }
    // Invalidate only the old/new local reticle, including the contrast outline.
    public static Rectangle CrossBounds(Point cursor,Rectangle monitor){
        if(!monitor.Contains(cursor))return Rectangle.Empty;
        int pad=CrossRadius+2;
        return Rectangle.Intersect(monitor,new Rectangle(cursor.X-pad,cursor.Y-pad,pad*2+1,pad*2+1));
    }
    public static void DrawCross(Graphics g,Point cursor,Rectangle monitor){
        if(!monitor.Contains(cursor))return;
        var state=g.Save();g.SetClip(monitor,CombineMode.Intersect);
        // Dark outline + bright one-pixel core remain visible on both light and dark UI.
        using(var outer=new Pen(Color.FromArgb(210,12,22,35),3))using(var inner=new Pen(Ui.Mint,1)){
            foreach(var p in new[]{outer,inner}){
                g.DrawLine(p,cursor.X-CrossRadius,cursor.Y,cursor.X+CrossRadius,cursor.Y);
                g.DrawLine(p,cursor.X,cursor.Y-CrossRadius,cursor.X,cursor.Y+CrossRadius);
            }
        }g.Restore(state);
    }
    public static void DrawLens(Graphics g,Bitmap frozen,Point cursor,Rectangle monitor,Rectangle lens,Point desktopOrigin){
        if(lens.IsEmpty)return;
        var sample=Sample(cursor);
        var src=Rectangle.Intersect(sample,Rectangle.Intersect(monitor,new Rectangle(Point.Empty,frozen.Size)));
        Ui.Round(g,lens,9,Ui.Night,Ui.Mint);
        var grid=new Rectangle(lens.X+Pad,lens.Y+Pad,SampleSide*Zoom,SampleSide*Zoom);
        var state=g.Save();
        try{
            g.SetClip(grid,CombineMode.Intersect);g.FillRectangle(Brushes.Black,grid);
            if(!src.IsEmpty){
                var dst=new Rectangle(grid.X+(src.X-sample.X)*Zoom,grid.Y+(src.Y-sample.Y)*Zoom,src.Width*Zoom,src.Height*Zoom);
                g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(frozen,dst,src,GraphicsUnit.Pixel);
            }
            // Mark the exact center pixel without obscuring its interior.
            int cx=grid.X+(SampleSide/2)*Zoom,cy=grid.Y+(SampleSide/2)*Zoom;
            using(var p=new Pen(Color.Black,3))g.DrawRectangle(p,cx,cy,Zoom,Zoom);
            using(var p=new Pen(Ui.Mint,1))g.DrawRectangle(p,cx,cy,Zoom,Zoom);
        }finally{g.Restore(state);}
        Ui.Text(g,(cursor.X+desktopOrigin.X)+", "+(cursor.Y+desktopOrigin.Y)+"  ·  "+Zoom+"×",Ui.Tiny,Color.White,
            new Rectangle(lens.X+4,grid.Bottom+2,lens.Width-8,CaptionHeight-2),true);
    }
}
internal static class InlineLayout {
    static int Overlap(Rectangle first,Rectangle second){var r=Rectangle.Intersect(first,second);return r.Width*r.Height;}
    // Keep the physical-pixel dimension badge clear of both the mode hint and magnifier.
    public static Rectangle SizeTag(Rectangle selected,Rectangle work,Rectangle obstacle,Rectangle lens){
        int w=Math.Min(132,Math.Max(1,work.Width)),h=Math.Min(27,Math.Max(1,work.Height));
        int[] xs={selected.Left+4,selected.Right-w-4,work.Left+4,work.Right-w-4};
        int[] ys={selected.Top-35,selected.Top+8,selected.Bottom+8,selected.Bottom-h-8,work.Bottom-h-4,work.Top+4};
        Rectangle best=Rectangle.Empty;int score=int.MaxValue;
        foreach(int y in ys)foreach(int x in xs){
            var tag=new Rectangle(Desktop.Clamp(x,work.Left,work.Right-w),Desktop.Clamp(y,work.Top,work.Bottom-h),w,h);
            int penalty=Overlap(tag,obstacle)+Overlap(tag,lens);
            if(penalty==0)return tag;
            if(penalty<score){score=penalty;best=tag;}
        }
        return best;
    }
    // Anchor to the selection and keep the bar within its active monitor, even at negative desktop coordinates.
    public static Rectangle Toolbar(Rectangle selected,Rectangle work,Size size){
        const int gap=10;
        int w=Math.Min(size.Width,work.Width),h=Math.Min(size.Height,work.Height);
        int x=Desktop.Clamp(selected.Right-w,work.Left,work.Right-w);
        int y=Desktop.Clamp(selected.Top,work.Top,work.Bottom-h);
        if(selected.Bottom+gap+h<=work.Bottom)return new Rectangle(x,Math.Max(work.Top,selected.Bottom+gap),w,h);
        if(selected.Top-gap-h>=work.Top)return new Rectangle(x,Math.Min(work.Bottom-h,selected.Top-gap-h),w,h);
        if(selected.Right+gap+w<=work.Right)return new Rectangle(Math.Max(work.Left,selected.Right+gap),y,w,h);
        if(selected.Left-gap-w>=work.Left)return new Rectangle(Math.Min(work.Right-w,selected.Left-gap-w),y,w,h);
        var top=new Rectangle(x,work.Top,w,h);var bottom=new Rectangle(x,work.Bottom-h,w,h);
        return Overlap(top,selected)<Overlap(bottom,selected)?top:bottom;
    }
    public static Rectangle Canvas(Rectangle selected,Rectangle toolbar,Rectangle work){
        if(!selected.IntersectsWith(toolbar)||!work.Contains(selected))return selected;
        // Fullscreen selections have no exterior space. Fit the same image into the larger unobstructed part.
        var top=Rectangle.FromLTRB(selected.Left,selected.Top,selected.Right,Math.Max(selected.Top,toolbar.Top-4));
        var bottom=Rectangle.FromLTRB(selected.Left,Math.Min(selected.Bottom,toolbar.Bottom+4),selected.Right,selected.Bottom);
        var best=top.Height>=bottom.Height?top:bottom;
        return best.Height>=Math.Min(80,selected.Height)?best:selected;
    }
}
}
