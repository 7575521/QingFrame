using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Linq;
using System.Xml.Serialization;

namespace QingFrame {
internal static class TestRun {
 static void Check(bool pass,string name){Console.WriteLine((pass?"PASS ":"FAIL ")+name);if(!pass)throw new Exception(name);}
 static void Draw(Form view,string name){
    if(view is Settings || view is Readout){
        view.ShowInTaskbar=false;view.StartPosition=FormStartPosition.Manual;view.Location=new Point(-26000,-26000);
        view.Show();view.Update();
    }
    foreach(Control child in view.Controls){var handle=child.Handle;}
    var size=view.Size;
    using(var b=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppRgb)){
        view.DrawToBitmap(b,new Rectangle(Point.Empty,size));
        b.Save(name+".png",ImageFormat.Png);
    }
 }
 static void Send(Selection f,string action,int x,int y){
    typeof(Selection).GetMethod("OnMouse"+action,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,new object[]{new MouseEventArgs(MouseButtons.Left,1,x,y,0)});
 }
 static void Drag(Selection f,int x,int y,int xx,int yy){Send(f,"Down",x,y);Send(f,"Move",xx,yy);Send(f,"Up",xx,yy);}
 static void TestKeys(Options o){
    using(var window=new Form()){
        for(int i=0;i<3;i++){
            var key=(Keys)o.KeysUsed[i];
            bool ok=Desktop.RegisterHotKey(window.Handle,100+i,Options.Modifiers((int)key),(uint)(key&Keys.KeyCode));
            Console.WriteLine("HOTKEY "+Options.Display((int)key)+" "+ok);
            if(ok)Desktop.UnregisterHotKey(window.Handle,100+i);Check(ok,"default shortcut");
        }
    }
 }
 [STAThread] public static int Main(string[] args){
    Console.OutputEncoding=System.Text.Encoding.UTF8;
    try {
        Program.Initialize();Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        var o=new Options{Folder=Path.GetFullPath("results")};
        if(!args.Contains("--skip-hotkeys"))TestKeys(o);
        else Console.WriteLine("SKIP native hotkey registration (already occupied)");
        int ctrl=(int)Keys.Control;
        foreach(int c in new[]{186,187,188,189,190,191,192,219,220,221,222})Check(Options.Valid(ctrl|c),"punctuation "+Options.Display(ctrl|c));
        foreach(int c in new[]{27,20,112,123,135})Check(!Options.Valid(ctrl|c),"reject noncharacter "+c);
        Check(Options.Normalize(ctrl|96)==(ctrl|48),"keypad normalization");
        Check(Options.Variants(ctrl|48).Contains(ctrl|96),"keypad alias");
        Check(Options.Variants(ctrl|191).Contains(ctrl|111),"keypad divide alias");
        Check(Options.Display(o.KeysUsed[0])=="Ctrl + ]" && Options.Display(o.KeysUsed[1])=="Ctrl + [","bracket defaults");
        using(var own=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,
             Bounds=new Rectangle(74,74,100,66),BackColor=Color.RoyalBlue,ShowInTaskbar=false,TopMost=true})
        using(var panel=new Bitmap(32,32,PixelFormat.Format32bppRgb)){
            own.Show();own.Refresh();Desktop.DwmFlush();
            try{Desktop.Blit(panel,new Rectangle(10,10,32,32),false,own.Handle);}finally{own.Close();}
            Check(panel.GetPixel(16,16).ToArgb()==Color.RoyalBlue.ToArgb(),"native BitBlt from synthetic window");
        }
        using(var stream=new MemoryStream()){
            var serializer=new XmlSerializer(typeof(Options));serializer.Serialize(stream,o);stream.Position=0;
            var cfg=(Options)serializer.Deserialize(stream);Check(cfg.Folder==o.Folder && cfg.KeysUsed.SequenceEqual(o.KeysUsed),"settings XML");
        }
        o.Folder=@"D:\轻帧";
        using(var f=new Settings(o,c=>null,m=>{},b=>{})){Draw(f,"settings");}
        using(var results=new Readout(o)){results.Complete("轻帧 屏幕捕捉工具\r\n本地文字识别 123",null);Draw(results,"text");}
        var screen=new Rectangle(0,0,1100,700);
        var window=new Rectangle(140,90,780,418);
        var list=new List<Rectangle>{window};
        using(var sample=new Bitmap(screen.Width,screen.Height,PixelFormat.Format32bppRgb)){
            using(var g=Graphics.FromImage(sample)){
                g.Clear(Color.LightSteelBlue);g.FillRectangle(Brushes.White,window);
                g.DrawString("屏幕截图 123",new Font("Microsoft YaHei UI",25),Brushes.Black,185,146);
                g.DrawString("轻帧  ·  本地文字识别",new Font("Microsoft YaHei UI",17),Brushes.Navy,185,218);
            }
            using(var f=new Selection(screen,sample,list,true,Mode.Shot)){
                f.CreateControl();Send(f,"Down",220,140);Send(f,"Up",220,140);
                Check(f.Area==window,"snap to hovered window");Draw(f,"selection");
                var slider=(Rectangle)typeof(Selection).GetMethod("Slider",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,null);
                Drag(f,slider.Left,slider.Y+12,slider.Right,slider.Y+12);
                Check(f.Radius==128 && f.Area==window,"slider maximum without changing area");Draw(f,"rounded");
                using(var crop=Screenshot.Crop(sample,window,f.Radius)){
                    Check(crop.GetPixel(0,0).A==0&&crop.GetPixel(crop.Width/2,crop.Height/2).A==255,"rounded alpha");
                    crop.Save("rounded-output.png",ImageFormat.Png);
                }
                using(var png=new Bitmap("rounded-output.png"))Check(png.GetPixel(0,0).A==0 && png.Size==window.Size,"PNG transparency and dimensions");
                Drag(f,slider.Right,slider.Y+12,slider.Left,slider.Y+12);
                Check(f.Radius==0,"slider square");
                using(var square=Screenshot.Crop(sample,window,0))Check(square.GetPixel(0,0).A==255,"square corner alpha");
                Drag(f,300,270,330,300);Check(f.Area==new Rectangle(170,120,780,418),"move");
                Drag(f,950,538,970,548);Check(f.Area==new Rectangle(170,120,800,428),"resize bottom right");
            }
            using(var f=new Selection(screen,sample,list,true,Mode.Video)){
                f.CreateControl();Drag(f,880,470,200,120);Check(f.Area==new Rectangle(200,120,680,350),"reverse drag");
                Draw(f,"record");
            }
            using(var f=new Selection(screen,sample,list,false,Mode.Shot)){
                f.CreateControl();Drag(f,141,92,917,506);Check(f.Area==new Rectangle(141,92,776,414),"disable snap");
            }
            using(var crop=sample.Clone(window,PixelFormat.Format32bppRgb)){
                crop.Save("cropped.png",ImageFormat.Png);
                using(var opened=new Bitmap("cropped.png"))Check(opened.Size==window.Size&&opened.GetPixel(30,30).R>245,"save PNG");
                string read=System.Threading.Tasks.Task.Run(()=>Reader.Read(crop,"")).GetAwaiter().GetResult();
                Console.WriteLine("OCR "+read);
                Check(read.Contains("123"),"local OCR");
            }
        }
        Check(Recording.Fit(new Size(1920,1080),720)==new Size(1280,720),"720p cap");
        Check(Recording.Fit(new Size(759,653),1080)==new Size(758,652),"even dimensions");

        using(var movie=new Movie(Path.GetFullPath("test.mp4"),new Size(1280,720),15))
        using(var b=new Bitmap(1280,720,PixelFormat.Format32bppRgb)){
            var watch=Stopwatch.StartNew();
            for(int i=0;i<30;i++){
                using(var g=Graphics.FromImage(b)){g.Clear(Color.Blue);g.FillRectangle(Brushes.Red,0,0,1280,360);g.FillEllipse(Brushes.Green,10+i*5,10,70,70);}
                movie.Frame(b,(long)i*10000000/15,10000000/15);
            }
            Console.WriteLine("MS for 30 frames "+watch.ElapsedMilliseconds);
        }
        Check(new FileInfo("test.mp4").Length>1024,"MP4 finalized");

        // Exercise the actual recorder with a deterministic, in-memory test pattern only.
        var config=new Options{Folder=Path.GetFullPath("simulation"),Rate=15,Limit=720};
        int count=0;string saved=null, err=null;bool finished=false;
        using(var session=new Recording(new Rectangle(0,0,640,360),config,delegate(Bitmap b,Rectangle r,bool pointer){
            using(var g=Graphics.FromImage(b)){
                g.Clear(Color.Blue);g.FillRectangle(Brushes.Red,0,0,640,180);g.FillEllipse(Brushes.Green,count*2,0,52,52);
            }
            Interlocked.Increment(ref count);
        })){
            session.Location=new Point(-26000,-26000);
            session.Done=delegate(string path,string error){saved=path;err=error;finished=true;};
            session.Show();
            var timer=Stopwatch.StartNew();
            var pause=session.Controls.OfType<Tile>().First(b=>b.Text=="暂停");
            int pauseAt=-1;bool resumed=false;
            while(!finished && timer.ElapsedMilliseconds<15000){
                Application.DoEvents();
                if(finished)break;
                if(!resumed && count>=6 && pause.Enabled){
                    if(pauseAt<0){pause.PerformClick();pauseAt=(int)timer.ElapsedMilliseconds;Draw(session,"control");}
                    else if(timer.ElapsedMilliseconds>pauseAt+450){Check(count<=7,"pause");pause.PerformClick();resumed=true;}
                }
                if(resumed && count>=18)session.Stop();
                Thread.Sleep(10);
            }
        }
        if(err!=null)throw new Exception(err);
        Check(finished&&saved!=null&&File.Exists(saved)&&count>=18,"resume and stop video");
        File.Copy(saved,"test.mp4",true);
        File.Delete(saved);

        return 0;
    }catch(Exception ex){Console.WriteLine(ex);return 1;}
 }
}}
