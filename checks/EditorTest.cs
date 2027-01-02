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
                Check(panels.SelectMany(p=>p.Controls.OfType<Tile>()).All(b=>b.Text==""&&b.VectorIcon.HasValue&&b.AccessibleName.Length>0),"icon only accessible toolbar");
                var canvas=f.Controls.OfType<EditCanvas>().Single();
                Check(canvas.Height>100&&canvas.Width>200,"editor canvas has usable space");
                foreach(var panel in panels)foreach(Control child in panel.Controls)
                    Check(child.Bounds.Right<=panel.ClientSize.Width&&child.Bounds.Bottom<=panel.ClientSize.Height,"visible control "+child.Text);
                using(var preview=new Bitmap(f.Width,f.Height,PixelFormat.Format32bppRgb)){
                    f.DrawToBitmap(preview,new Rectangle(Point.Empty,preview.Size));preview.Save("editor-preview.png",ImageFormat.Png);
                }
                panels.SelectMany(p=>p.Controls.OfType<Tile>()).First(b=>b.VectorIcon==ToolIcon.SaveAs).PerformClick();
                Check(!f.IsDisposed&&f.Visible,"cancel export preserves editor");
                f.ClientSize=new Size(744,520);f.PerformLayout();Application.DoEvents();
                Check(canvas.Height>100&&panels.All(p=>p.Controls.Cast<Control>().All(c=>c.Right<=p.ClientSize.Width&&c.Bottom<=p.ClientSize.Height)),"narrow toolbar wraps");
                                var document=f.Session.Document;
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
                f.Session.FlushRotation();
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
    static void InlineGeometryTests(){
        var work=new Rectangle(-1000,0,1000,700);
        foreach(var p in new[]{new Point(-999,0),new Point(-1,699),new Point(-500,350)}){
            var lens=CaptureAssist.Lens(p,work);
            Check(work.Contains(lens)&&!lens.Contains(p),"magnifier inside monitor away from cursor");
            Check(CaptureAssist.Sample(p).Location==new Point(p.X-9,p.Y-9),"sample centered");
        }
        var origin=new Point(-500,350);
        var bounds=CaptureAssist.CrossBounds(origin,work);
        Check(bounds.Width==65&&bounds.Height==65&&bounds.Contains(origin),"crosshair has local 65px fallback repaint bounds");
        var edge=new Point(work.Left,work.Top);
        var edgeBounds=CaptureAssist.CrossBounds(edge,work);
        Check(work.Contains(edgeBounds)&&edgeBounds.Contains(edge)&&edgeBounds.Width==33&&edgeBounds.Height==33,
            "crosshair edge repaint is clipped to monitor");
        Check(CaptureAssist.CrossBounds(new Point(work.Right,work.Top),work).IsEmpty,"crosshair outside monitor is empty");
        using(var bitmap=new Bitmap(160,120,PixelFormat.Format32bppArgb)){
            var cursor=new Point(80,60);var monitor=new Rectangle(Point.Empty,bitmap.Size);
            using(var g=Graphics.FromImage(bitmap)){g.Clear(Color.White);CaptureAssist.DrawCross(g,cursor,monitor);}
            int mint=Ui.Mint.ToArgb(),white=Color.White.ToArgb();
            Check(bitmap.GetPixel(80,60).ToArgb()==mint&&bitmap.GetPixel(50,60).ToArgb()==mint&&bitmap.GetPixel(110,60).ToArgb()==mint
                &&bitmap.GetPixel(80,30).ToArgb()==mint&&bitmap.GetPixel(80,90).ToArgb()==mint,"crosshair is centered with four equal 30px arms");
            Check(bitmap.GetPixel(0,60).ToArgb()==white&&bitmap.GetPixel(159,60).ToArgb()==white&&bitmap.GetPixel(80,0).ToArgb()==white
                &&bitmap.GetPixel(80,119).ToArgb()==white&&bitmap.GetPixel(114,60).ToArgb()==white&&bitmap.GetPixel(80,94).ToArgb()==white,
                "crosshair does not extend beyond local neighborhood");
            using(var g=Graphics.FromImage(bitmap)){g.Clear(Color.White);CaptureAssist.DrawCross(g,new Point(31,26),new Rectangle(30,25,100,70));}
            Check(bitmap.GetPixel(31,26).ToArgb()==mint&&bitmap.GetPixel(29,26).ToArgb()==white&&bitmap.GetPixel(31,24).ToArgb()==white,
                "crosshair strokes clip at monitor boundary");
        }
        var nearTop=new Rectangle(-880,55,500,300);
        var hint=new Rectangle(-772,20,544,42);
        var lensNear=new Rectangle(-760,70,147,171);
        var tag=InlineLayout.SizeTag(nearTop,work,hint,lensNear);
        Check(work.Contains(tag)&&!tag.IntersectsWith(hint)&&!tag.IntersectsWith(lensNear),"size label avoids hint and lens near top edge");
        var r=new Rectangle(-900,80,470,210);
        var bar=InlineLayout.Toolbar(r,work,new Size(800,184));
        Check(work.Contains(bar)&&!bar.IntersectsWith(r),"inline toolbar outside region");
        bar=InlineLayout.Toolbar(work,work,new Size(800,184));
        var canvas=InlineLayout.Canvas(work,bar,work);
        Check(!canvas.IntersectsWith(bar)&&canvas.Height>0,"fullscreen editor does not cover canvas");
        using(var raw=new Bitmap(40,40,PixelFormat.Format32bppArgb)){
            raw.SetPixel(0,0,Color.FromArgb(80,255,0,0));raw.SetPixel(20,20,Color.FromArgb(140,0,255,0));
            Screenshot.ApplyCorners(raw,12);
            Check(raw.GetPixel(0,0).A==0&&raw.GetPixel(20,20).A==140,"rounding preserves existing alpha");
        }
        var opts=new Options{CaptureCrosshair=true,CaptureMagnifier=false};
        var serializer=new System.Xml.Serialization.XmlSerializer(typeof(Options));
        using(var stream=new MemoryStream()){
            serializer.Serialize(stream,opts);stream.Position=0;var loaded=(Options)serializer.Deserialize(stream);
            Check(loaded.CaptureCrosshair&&!loaded.CaptureMagnifier,"independent persisted assist switches");
        }
    }
    static void InlineUiTests(){
        var screen=new Rectangle(0,0,900,650);var region=new Rectangle(60,60,500,300);
        using(var image=new Bitmap(screen.Width,screen.Height,PixelFormat.Format32bppRgb)){
            using(var g=Graphics.FromImage(image))g.Clear(Color.White);
            bool exported=false;Size size=Size.Empty;bool mark=false;
            using(var form=new Selection(screen,image,new System.Collections.Generic.List<Rectangle>{region},true,Mode.Shot,new Options(),
                (owner,b,copy,save)=>{exported=copy;size=b.Size;mark=b.GetPixel(50,20).G<100;return false;})){
                form.CreateControl();var binding=BindingFlags.Instance|BindingFlags.NonPublic;
                foreach(var eventName in new[]{"OnMouseDown","OnMouseUp"})
                    typeof(Selection).GetMethod(eventName,binding).Invoke(form,new object[]{new MouseEventArgs(MouseButtons.Left,1,120,100,0)});
                var session=form.InlineEditor;
                Check(session!=null&&session.Canvas.Parent==form,"selection immediately embeds editing canvas");
                Check(form.Controls.OfType<FlowLayoutPanel>().Count()==3,"three inline toolbar rows");
                Check(form.Controls.OfType<FlowLayoutPanel>().SelectMany(p=>p.Controls.OfType<Tile>()).All(b=>b.Text==""&&b.VectorIcon.HasValue),"inline icon-only buttons");
                Check(session.Canvas.PictureBounds.Width==region.Width&&session.Canvas.PictureBounds.Height==region.Height,"inline editor starts at native pixels");
                session.Document.Add(new ImageMark(MarkTool.Line,P(20,20,80,20),Color.Red,4,""));
                session.HandleKey(Keys.Control|Keys.C);
                Check(exported&&size==region.Size&&mark&&image.GetPixel(110,80).G==255,"edited export preserves output size and frozen source");
                Check(!form.EditorExported&&form.InlineEditor!=null,"cancelled export preserves selection/editor");
            }
        }
    }
    static void NativeCursorTests(){
        using(var cursor=CaptureCursor.TryCreate()){
            Check(cursor!=null,"native cursor creation");
            Check(cursor.Value.HotSpot==new Point(32,32),"native cursor exact center hotspot");
            var actual=CaptureCursor.RasterSize(cursor.Value);Console.WriteLine("Native raster "+actual+", WinForms system metric "+cursor.Value.Size);Check(actual.Width==65&&actual.Height==65,"native cursor supports 65px raster");using(var p=new Bitmap(90,90,PixelFormat.Format32bppRgb)){using(var g=Graphics.FromImage(p)){g.Clear(Color.White);Check(CaptureCursor.DrawPreview(g,cursor.Value,new Point(5,5)),"native cursor raster drawn");}Check(p.GetPixel(5,5).ToArgb()==Color.White.ToArgb()&&p.GetPixel(37,37).ToArgb()!=Color.White.ToArgb()&&p.GetPixel(8,37).ToArgb()!=Color.White.ToArgb(),"native cursor transparency and long horizontal arm");}
        }
        var screen=new Rectangle(0,0,900,650);
        var region=new Rectangle(60,60,650,480);
        using(var image=new Bitmap(screen.Width,screen.Height,PixelFormat.Format32bppRgb))
        using(var form=new Selection(screen,image,new System.Collections.Generic.List<Rectangle>{region},true,Mode.Shot,new Options{CaptureCrosshair=true,CaptureMagnifier=false})){
            form.TopMost=false;form.Opacity=0;form.Show();Application.DoEvents();
            var method=typeof(Selection).GetMethod("OnMouseMove",BindingFlags.Instance|BindingFlags.NonPublic);
            Action<int,int> move=(x,y)=>method.Invoke(form,new object[]{new MouseEventArgs(MouseButtons.None,0,x,y,0)});
            move(150,150);Application.DoEvents();
            Check(form.UsesNativeReticle&&form.Cursor.Handle!=Cursors.Cross.Handle,"selection uses native cursor instead of painted cross");
            int invalidations=0;form.Invalidated+=(sender,e)=>invalidations++;
            var elapsed=System.Diagnostics.Stopwatch.StartNew();
            for(int i=0;i<300;i++)move(150+i%300,150+i%120);
            elapsed.Stop();Console.WriteLine("NATIVE 300 synthetic mouse moves: "+elapsed.Elapsed.TotalMilliseconds.ToString("F2")+" ms, repaint requests="+invalidations);
            Check(invalidations==0,"stable cross-only mouse sweep requests no screenshot repaint");
        }
    }
    static void InlinePreviews(){
        var screen=new Rectangle(0,0,900,650);
        var region=new Rectangle(120,55,500,300);
        using(var image=new Bitmap(screen.Width,screen.Height,PixelFormat.Format32bppRgb)){
            using(var g=Graphics.FromImage(image)){
                g.Clear(Color.FromArgb(212,223,237));
                g.FillRectangle(Brushes.White,region);
                g.FillRectangle(Brushes.MidnightBlue,145,80,450,50);
                using(var font=new Font("Segoe UI",16))g.DrawString("QingFrame 1.3.2 - synthetic preview",font,Brushes.White,155,91);
                for(int i=0;i<9;i++)g.DrawLine(Pens.SteelBlue,155,150+i*18,580,150+i*18);
                g.DrawRectangle(Pens.Navy,180,174,109,65);
            }
            using(var form=new Selection(screen,image,new System.Collections.Generic.List<Rectangle>{region},true,Mode.Shot,
                new Options{CaptureCrosshair=true,CaptureMagnifier=true},(owner,b,copy,save)=>false)){
                form.TopMost=false;form.Opacity=0;form.Show();Application.DoEvents();var binding=BindingFlags.Instance|BindingFlags.NonPublic;
                Action<string,MouseButtons> send=(name,button)=>typeof(Selection).GetMethod(name,binding).Invoke(form,new object[]{new MouseEventArgs(button,1,290,238,0)});
                Action<string> render=name=>{
                    using(var preview=new Bitmap(form.Width,form.Height,PixelFormat.Format32bppRgb)){
                        form.DrawToBitmap(preview,new Rectangle(Point.Empty,preview.Size));if(name=="capture-assist-preview.png"&&form.UsesNativeReticle){using(var g=Graphics.FromImage(preview))CaptureCursor.DrawPreview(g,form.Cursor,new Point(290-form.Cursor.HotSpot.X,238-form.Cursor.HotSpot.Y));}preview.Save(name,ImageFormat.Png);
                    }
                };
                send("OnMouseMove",MouseButtons.None);render("capture-assist-preview.png");
                send("OnMouseDown",MouseButtons.Left);send("OnMouseUp",MouseButtons.Left);
                form.PerformLayout();Application.DoEvents();render("inline-editor-preview.png");
                Check(form.InlineEditor!=null,"inline synthetic previews rendered");
            }
        }
    }
    [STAThread] public static int Main(string[] args){
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        try{
            MarkTests();GeometryTests();NewTests();DetentTests();InlineGeometryTests();
            if(!args.Contains("--core-only")){UiTests();InlineUiTests();NativeCursorTests();InlinePreviews();}
            Console.WriteLine("PASS total "+passed);return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
}
