using System;
using System.Drawing;

namespace QingFrame {
internal sealed class EditViewport {
    Size image,view;
    float scale=1;
    PointF origin;
    bool fit=true;
    readonly int padding;
    public EditViewport(int padding=32){this.padding=padding;}
    public float Scale{get{return scale;}}
    public bool IsFit{get{return fit;}}
    public RectangleF Bounds{get{return new RectangleF(origin.X,origin.Y,image.Width*scale,image.Height*scale);}}
    public void Layout(Size image,Size view){
        if(this.image==image&&this.view==view)return;
        var center=ToImage(new PointF(this.view.Width/2f,this.view.Height/2f),false);
        bool changedImage=this.image!=image;
        this.image=image;this.view=view;
        if(fit||changedImage)Fit();else Center(center);
    }
    public static float FitScale(Size image,Size view,int padding=32){
        return Math.Min(1,Math.Min(Math.Max(1,view.Width-padding)/(float)Math.Max(1,image.Width),
            Math.Max(1,view.Height-padding)/(float)Math.Max(1,image.Height)));
    }
    public void Fit(){
        fit=true;scale=FitScale(image,view,padding);
        origin=new PointF((view.Width-image.Width*scale)/2f,(view.Height-image.Height*scale)/2f);
    }
    public PointF ToImage(PointF p,bool clamp){
        var q=new PointF((p.X-origin.X)/scale,(p.Y-origin.Y)/scale);
        return clamp?new PointF(Math.Max(0,Math.Min(image.Width,q.X)),Math.Max(0,Math.Min(image.Height,q.Y))):q;
    }
    public PointF ToView(PointF p){return new PointF(origin.X+p.X*scale,origin.Y+p.Y*scale);}
    public void Zoom(PointF cursor,int delta){
        if(delta==0)return;
        var q=ToImage(cursor,false);float next=(float)(scale*Math.Pow(1.2,delta/120.0));
        next=Math.Max(Math.Max(.01f,FitScale(image,view,padding)*.25f),Math.Min(8,next));
        if(Math.Abs(next-scale)<.000001f)return;
        fit=false;scale=next;origin=new PointF(cursor.X-q.X*scale,cursor.Y-q.Y*scale);Clamp();
    }
    public void Pan(float dx,float dy){fit=false;origin=new PointF(origin.X+dx,origin.Y+dy);Clamp();}
    public void Center(PointF p){fit=false;origin=new PointF(view.Width/2f-p.X*scale,view.Height/2f-p.Y*scale);Clamp();}
    void Clamp(){
        // Always keep some part of the image reachable; preserve the mouse anchor
        // unless the entire image would otherwise be pushed outside the canvas.
        float keepX=Math.Min(24,image.Width*scale/2f),keepY=Math.Min(24,image.Height*scale/2f);
        origin=new PointF(Math.Max(keepX-image.Width*scale,Math.Min(view.Width-keepX,origin.X)),
            Math.Max(keepY-image.Height*scale,Math.Min(view.Height-keepY,origin.Y)));
    }
}
}
