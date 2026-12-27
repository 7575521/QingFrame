using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Linq;

namespace QingFrame {
internal static class EditorTest {
    static int passed;
    static void Check(bool condition,string label){
        Console.WriteLine((condition?"PASS ":"FAIL ")+label);
        if(!condition)throw new Exception(label);passed++;
    }
    static PointF[] P(float x,float y,float x2,float y2){return new[]{new PointF(x,y),new PointF(x2,y2)};}
    static void MarkTests(){
        using(var original=new Bitmap(160,100,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(original))g.Clear(Color.White);
            using(var doc=new ImageDocument(original)){
                doc.Add(new ImageMark(MarkTool.Pen,P(12,12,45,12),Color.Red,6,""));
                Check(doc.Image.GetPixel(25,12).G<30,"pen pixels");
                Check(original.GetPixel(25,12).G==255,"source immutable");
                doc.Add(new ImageMark(MarkTool.Line,P(12,28,45,28),Color.Blue,4,""));
                Check(doc.Image.GetPixel(25,28).B>240&&doc.Image.GetPixel(25,28).R<30,"line pixels");
                doc.Add(new ImageMark(MarkTool.Arrow,P(60,12,120,12),Color.Red,4,""));
                Check(doc.Image.GetPixel(108,12).G<45,"arrow pixels");
                doc.Add(new ImageMark(MarkTool.Box,P(12,42,45,75),Color.Green,4,""));
                Check(doc.Image.GetPixel(28,42).R<30,"rectangle pixels");
                doc.Add(new ImageMark(MarkTool.Ellipse,P(60,42,100,82),Color.Blue,4,""));
                Check(doc.Image.GetPixel(80,42).R<45,"ellipse pixels");
                doc.Add(new ImageMark(MarkTool.Text,P(105,58,105,58),Color.Black,4,"字A"));
                bool ink=false;for(int y=60;y<90;y++)for(int x=105;x<155;x++)if(doc.Image.GetPixel(x,y).R<200)ink=true;
                Check(ink,"text pixels");
                doc.Undo();Check(doc.CanRedo&&doc.Image.GetPixel(25,12).G<30,"undo retains past marks");
                doc.Redo();Check(!doc.CanRedo,"redo");
                doc.Add(new ImageCrop(new Rectangle(10,8,140,88)));
                Check(doc.Image.Size==new Size(140,88)&&doc.Image.GetPixel(15,4).G<30,"crop translates marks");
                doc.Undo();Check(doc.Image.Size==original.Size,"undo crop");
                doc.Redo();Check(doc.Image.Size==new Size(140,88),"redo crop");
                doc.Add(new ImageRotate(90));Check(doc.Image.Size==new Size(88,140),"rotate after crop");
                doc.Undo();doc.Add(new ImageRotate(-90));Check(!doc.CanRedo,"new edit discards redo");
                using(var stream=new MemoryStream()){
                    doc.Image.Save(stream,ImageFormat.Png);stream.Position=0;
                    using(var png=new Bitmap(stream))Check(png.Size==new Size(88,140),"PNG export dimension");
                }
            }
        }
    }
    static void GeometryTests(){
        using(var input=new Bitmap(40,20,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(input)){g.Clear(Color.Transparent);g.FillRectangle(Brushes.Red,0,0,10,10);g.FillRectangle(Brushes.Blue,10,5,25,10);}
            using(var doc=new ImageDocument(input)){
                doc.Add(new ImageRotate(90));
                Check(doc.Image.Size==new Size(20,40)&&doc.Image.GetPixel(14,5).R==255,"clockwise 90 exact");
                Check(doc.Image.GetPixel(1,39).A==0,"90 alpha preserved");
                doc.Undo();Check(doc.Image.Size==input.Size&&doc.Image.GetPixel(5,5).R==255,"undo exact source");
                doc.Add(new ImageRotate(-90));Check(doc.Image.GetPixel(5,34).R==255,"counterclockwise exact");
                doc.Undo();doc.Add(new ImageRotate(45));
                Check(doc.Image.Width==43&&doc.Image.Height==43,"free rotation expands bounds");
                Check(doc.Image.GetPixel(0,0).A==0&&doc.Image.GetPixel(42,42).A==0,"free rotation transparent corners");
                int visible=0;for(int x=0;x<43;x++)for(int y=0;y<43;y++)if(doc.Image.GetPixel(x,y).A>100)visible++;
                Check(visible>240,"rotated pixels visible");
                doc.Undo();doc.Add(new ImageCrop(new Rectangle(0,0,20,10)));
                Check(doc.Image.GetPixel(1,1).R==255&&doc.Image.GetPixel(19,0).A==0,"crop alpha preserved");
            }
        }
    }
    static void NewTests(){
        using(var image=new Bitmap(240,240,PixelFormat.Format32bppArgb))
        using(var doc=new ImageDocument(image)){
            for(int i=0;i<16;i++){
                double a=i*Math.PI/8;float ux=(float)Math.Cos(a),uy=(float)Math.Sin(a);
                var end=new PointF(120+90*ux,120+90*uy);
                doc.Add(new ImageMark(MarkTool.Arrow,new[]{new PointF(120,120),end},Color.Red,4,""));
                int x=(int)Math.Round(end.X-13*ux-4*uy),y=(int)Math.Round(end.Y-13*uy+4*ux);
                Check(doc.Image.GetPixel(x,y).A>80,"arrow head direction "+i);
            }
            doc.Undo();doc.Redo();
            using(var rendered=doc.RenderOutput())Check(rendered.Size==image.Size,"arrow checkpoint replay export");
        }
        var v=new EditViewport();v.Layout(new Size(1000,600),new Size(500,400));
        var anchor=new PointF(310,222);var before=v.ToImage(anchor,false);
        v.Zoom(anchor,120);var after=v.ToImage(anchor,false);
        Check(Math.Abs(before.X-after.X)<.01f&&Math.Abs(before.Y-after.Y)<.01f,"wheel zoom anchored");
        var pos=v.Bounds;v.Pan(22,-17);
        Check(Math.Abs(v.Bounds.X-pos.X-22)<.01f&&Math.Abs(v.Bounds.Y-pos.Y+17)<.01f,"pan preserves scale");
        v.Fit();Check(v.IsFit,"reset fit");
        using(var image=new Bitmap(240,180,PixelFormat.Format32bppArgb))
        using(var doc=new ImageDocument(image)){
            var t=new TextAnnotation{Text="Hello",Size=28,Center=new PointF(120,90),Color=Color.Red};
            doc.Add(new ImageTextChange(t));
            Check(doc.Texts.Count==1&&doc.Image.GetPixel(120,90).A==0,"editable text separate from raster");
            var edit=t.Copy();edit.Center=new PointF(100,80);edit.Size=44;edit.Angle=25;doc.Add(new ImageTextChange(edit));
            Check(doc.Texts[0].Id==t.Id&&doc.Texts[0].Size==44&&doc.Texts[0].Angle==25,"text move resize rotate");
            using(var rendered=doc.RenderOutput()){
                int ink=0;for(int y=0;y<180;y++)for(int x=0;x<240;x++)if(rendered.GetPixel(x,y).A>100)ink++;
                Check(ink>150,"text export contains ink");
            }
            doc.Add(new ImageCrop(new Rectangle(10,20,200,140)));
            Check(doc.Texts[0].Center==new PointF(90,60),"crop moves text coordinates");
            doc.Add(new ImageRotate(90));
            Check(doc.Texts[0].Angle==115&&Math.Abs(doc.Texts[0].Center.X-80)<.1f,"rotation transforms editable text");
            doc.Undo();Check(doc.Texts[0].Angle==25,"undo rotation restores text");
            doc.Undo();doc.Undo();Check(doc.Texts[0].Size==28,"undo text edit");
            doc.Redo();Check(doc.Texts[0].Size==44,"redo text edit");
        }
    }
    static void DetentTests(){
        var d=new AngleDetent();
        Check(d.Filter(390)==390,"detent free motion before capture");
        Check(d.Filter(415)==450,"detent snaps near 45");
        Check(d.Filter(509)==450,"detent holds beyond entry band");
        Check(d.Filter(526)==526,"detent releases beyond hold band");
        Check(d.Filter(490)==450,"detent can re-enter from right");
        Check(d.Filter(440,true)==440,"shift bypasses detent");
        Check(d.Filter(870)==900,"detent snaps 90");
        d.Reset();Check(d.Filter(-1315)==-1350,"detent snaps negative 135");
        d.Reset();Check(d.Filter(22)==0,"detent snaps zero");
        d.Reset();Check(d.Filter(-1790)==-1800,"detent snaps endpoint");
    }
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW")]
    static extern IntPtr SendSlider(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam);
    static void SliderMouse(DetentTrackBar slider,int msg,int x){
        int y=slider.Height/2;SendSlider(slider.Handle,msg,new IntPtr(msg==0x202?0:1),new IntPtr((y<<16)|(x&0xffff)));
    }
    static void Send(EditCanvas f,string action,int x,int y){
        typeof(EditCanvas).GetMethod("OnMouse"+action,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,new object[]{new MouseEventArgs(MouseButtons.Left,1,x,y,0)});
    }
    static void UiTests(){
        Program.Initialize();
        using(var image=new Bitmap(100,60,PixelFormat.Format32bppArgb))
        using(var doc=new ImageDocument(image))
        using(var canvas=new EditCanvas(doc){Size=new Size(500,400)}){
            canvas.Commit=doc.Add;var b=canvas.PictureBounds;
            int x=(int)b.X,y=(int)b.Y;
            Send(canvas,"Down",x+10,y+10);Send(canvas,"Move",x+50,y+10);Send(canvas,"Up",x+50,y+10);
            Check(doc.Image.GetPixel(30,10).A>0,"canvas pointer maps to image pixels");
            canvas.Tool=MarkTool.Crop;
            Send(canvas,"Down",x+80,y+45);Send(canvas,"Move",x+30,y+15);Send(canvas,"Up",x+30,y+15);
            Check(canvas.CropArea==new Rectangle(30,15,50,30),"reverse crop drag coordinates");
            canvas.ResetGesture();Check(canvas.CropArea.IsEmpty,"cancel crop");
        }
        using(var image=new Bitmap(1000,600,PixelFormat.Format32bppArgb))
        using(var doc=new ImageDocument(image))
        using(var canvas=new EditCanvas(doc){Size=new Size(500,400)}){
            var b=canvas.PictureBounds;var center=canvas.ToImage(Point.Round(new PointF(b.X+b.Width/2,b.Y+b.Height/2)));
            Check(Math.Abs(center.X-500)<2&&Math.Abs(center.Y-300)<2,"scaled preview coordinates");
        }
        var screen=new Rectangle(0,0,900,650);
        var region=new Rectangle(60,60,700,400);
        using(var image=new Bitmap(screen.Width,screen.Height,PixelFormat.Format32bppRgb))
        using(var select=new Selection(screen,image,new System.Collections.Generic.List<Rectangle>{region},true,Mode.Shot)){
            select.CreateControl();
            var methods=BindingFlags.Instance|BindingFlags.NonPublic;
            var down=typeof(Selection).GetMethod("OnMouseDown",methods);
            var up=typeof(Selection).GetMethod("OnMouseUp",methods);
            down.Invoke(select,new object[]{new MouseEventArgs(MouseButtons.Left,1,150,150,0)});
            up.Invoke(select,new object[]{new MouseEventArgs(MouseButtons.Left,1,150,150,0)});
            typeof(Selection).GetMethod("ProcessCmdKey",methods).Invoke(select,new object[]{new Message(),Keys.E});
            Check(select.Choice==Job.Edit&&select.Area==region,"selection E opens edit action");
        }
        using(var image=new Bitmap(800,360,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(image)){
                g.Clear(Color.White);g.FillRectangle(Brushes.LightSteelBlue,60,60,680,240);
                using(var font=new Font("Microsoft YaHei UI",30))g.DrawString("轻帧 · 图片编辑",font,Brushes.Navy,85,100);
            }
            using(var f=new ImageEditor(image,(owner,b,c,s)=>false)){
                f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-26000,-26000);
                f.Show();f.Update();Application.DoEvents();
                var panels=f.Controls.OfType<FlowLayoutPanel>().ToArray();
                Check(panels.Length==2&&panels.All(p=>p.Height>=36),"editor toolbars laid out");
                var canvas=f.Controls.OfType<EditCanvas>().Single();
                Check(canvas.Height>100&&canvas.Width>200,"editor canvas has usable space");
                foreach(var panel in panels)foreach(Control child in panel.Controls)
                    Check(child.Bounds.Right<=panel.ClientSize.Width&&child.Bounds.Bottom<=panel.ClientSize.Height,"visible control "+child.Text);
                using(var preview=new Bitmap(f.Width,f.Height,PixelFormat.Format32bppRgb)){
                    f.DrawToBitmap(preview,new Rectangle(Point.Empty,preview.Size));preview.Save("editor-preview.png",ImageFormat.Png);
                }
                panels.SelectMany(p=>p.Controls.OfType<Tile>()).First(b=>b.Text=="另存为").PerformClick();
                Check(!f.IsDisposed&&f.Visible,"cancel export preserves editor");
                f.ClientSize=new Size(744,520);f.PerformLayout();Application.DoEvents();
                Check(canvas.Height>100&&panels.All(p=>p.Controls.Cast<Control>().All(c=>c.Right<=p.ClientSize.Width&&c.Bottom<=p.ClientSize.Height)),"narrow toolbar wraps");
                                var document=(ImageDocument)typeof(ImageEditor).GetField("doc",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);
                var slider=panels.SelectMany(p=>p.Controls.OfType<TrackBar>()).Single();
                var magnetic=(DetentTrackBar)slider;
                var initialSize=document.Image.Size;
                SliderMouse(magnetic,0x201,magnetic.XAt(450));
                Check(magnetic.Value==450&&document.Image.Size==initialSize,"mouse clicks magnetic 45 preview");
                SliderMouse(magnetic,0x200,magnetic.XAt(500));
                Check(magnetic.Value==450,"mouse holds 45 detent");
                SliderMouse(magnetic,0x200,magnetic.XAt(560));
                Check(magnetic.Value>525,"mouse escapes detent");
                SliderMouse(magnetic,0x200,magnetic.XAt(450));
                Check(magnetic.Value==450,"mouse re-enters detent");
                SliderMouse(magnetic,0x202,magnetic.XAt(450));
                Check(document.Image.Size!=initialSize&&magnetic.Value==0,"mouse release commits 45");
                document.Undo();canvas.AfterDocumentChange(true);
                magnetic.Value=440;Check(magnetic.Value==440,"precise non-mouse value bypasses detent");
                magnetic.Value=0;
                var oldSize=document.Image.Size;slider.Value=250;
                Check(document.Image.Size==oldSize,"rotation slider preview is non-destructive");
                typeof(ImageEditor).GetMethod("CommitRotation",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(f,null);
                Check(document.Image.Size!=oldSize&&slider.Value==0,"rotation slider commits and resets");
                document.Undo();canvas.AfterDocumentChange(true);
                canvas.NewText();var center=canvas.SelectedText.Center;
                Check(center==new PointF(document.Image.Width/2f,document.Image.Height/2f),"text placeholder centered");
                var bounds=canvas.PictureBounds;var pt=Point.Round(new PointF(bounds.X+bounds.Width/2,bounds.Y+bounds.Height/2));
                Send(canvas,"Down",pt.X,pt.Y);
                var textbox=canvas.Controls.OfType<TextBox>().Single();textbox.Text="Text";
                canvas.FinishTextInput(true);
                Check(document.Texts.Count==1&&document.Texts[0].Text=="Text","canvas inline text input");
                document.Undo();canvas.AfterDocumentChange(false);
                canvas.ZoomAt(new Point(canvas.Width/2,canvas.Height/2),720);
                Check(!canvas.MiniMapBounds.IsEmpty,"minimap visible when zoomed");
                canvas.ShowMiniMap=false;
                Check(canvas.MiniMapBounds.IsEmpty,"minimap disabled");
                f.Close();
            }
        }
    }
    [STAThread] public static int Main(string[] args){
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        try{
            MarkTests();GeometryTests();NewTests();DetentTests();
            if(!args.Contains("--core-only"))UiTests();
            Console.WriteLine("PASS total "+passed);return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
}
