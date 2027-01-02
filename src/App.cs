using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Reflection;

[assembly: AssemblyTitle("轻帧")]
[assembly: AssemblyProduct("轻帧 · 屏幕捕捉工具")]
[assembly: AssemblyVersion("1.3.2.0")]
[assembly: AssemblyFileVersion("1.3.2.0")]
namespace QingFrame {
internal static class Program {
    internal static readonly int Wake=Desktop.RegisterWindowMessage("QingFrame.OpenSettings.4BFE8636.1");
    internal static void Initialize(){
        try{if(!Desktop.SetProcessDpiAwarenessContext(new IntPtr(-4)))Desktop.SetProcessDPIAware();}catch{Desktop.SetProcessDPIAware();}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException+=delegate(object sender,ThreadExceptionEventArgs e){Ui.Error(e.Exception.Message);};
    }
    [STAThread] static void Main(){
        bool first;
        using(var single=new Mutex(true,@"Local\QingFrame.4BFE8636.1",out first)){
            if(!first){Desktop.PostMessage(new IntPtr(0xffff),Wake,IntPtr.Zero,IntPtr.Zero);return;}
            Initialize();
            using(var host=new Host()){host.Start();Application.Run();}
            GC.KeepAlive(single);
        }
    }
}
internal sealed class Host:Form {
    Options options=Options.Load();
    NotifyIcon tray;
    ContextMenuStrip menu;
    Settings settings;
    Recording recording;
    ToolStripMenuItem[] items=new ToolStripMenuItem[3];
    ToolStripMenuItem editFileItem;
    bool picking,closing,editing,quitAfterRecording;
    string warning;
    const int First=3210;
    public void Start(){
        FormBorderStyle=FormBorderStyle.FixedToolWindow;ShowInTaskbar=false;
        var hidden=Handle;
        menu=new ContextMenuStrip{Font=Ui.Body,ShowImageMargin=false};
        menu.Items.Add("轻帧   /   设置",null,(s,e)=>OpenSettings());
        menu.Items.Add(new ToolStripSeparator());
        for(int i=0;i<3;i++){
            var kind=(Mode)i;items[i]=new ToolStripMenuItem();
            items[i].Click+=(s,e)=>Schedule(kind);menu.Items.Add(items[i]);
        }
        menu.Items.Add(new ToolStripSeparator());
        editFileItem=new ToolStripMenuItem("编辑本地图片…");editFileItem.Click+=delegate{OpenImage();};menu.Items.Add(editFileItem);
        menu.Items.Add("打开保存目录",null,(s,e)=>OpenFolder());
        menu.Items.Add("退出轻帧",null,(s,e)=>Quit());
        tray=new NotifyIcon{Icon=Ui.Logo,ContextMenuStrip=menu,Text="轻帧  ·  双击打开设置",Visible=true};
        tray.DoubleClick+=delegate{OpenSettings();};
        warning=Bind(options);
        RefreshMenu();
        if(!File.Exists(Options.FileName)||warning!=null)BeginInvoke(new Action(OpenSettings));
    }
    void OpenFolder(){
        try{Directory.CreateDirectory(options.Folder);Process.Start(new ProcessStartInfo("explorer.exe","\""+options.Folder+"\""){UseShellExecute=true});}
        catch(Exception ex){Ui.Error(ex.Message);}
    }
    void RefreshMenu(){
        for(int i=0;i<3;i++){
            items[i].Text=i==0?"区域截图":i==1?(recording==null?"区域录屏":"停止并保存"):"提取文字";
            items[i].ShortcutKeyDisplayString=Options.Display(options.KeysUsed[i]);
            items[i].Enabled=recording==null||i==1;
        }
        editFileItem.Enabled=recording==null&&!picking;
        tray.Text=recording!=null?"轻帧  ·  正在录屏，右键可停止":"轻帧  ·  双击打开设置";
    }
    void Unbind(){for(int i=0;i<6;i++)Desktop.UnregisterHotKey(Handle,First+i);}
    string Bind(Options config){
        Unbind();string error=null;
        for(int i=0;i<3;i++){
            var variants=Options.Variants(config.KeysUsed[i]);
            for(int j=0;j<variants.Length;j++){
                int k=variants[j];
                if(!Desktop.RegisterHotKey(Handle,First+i*2+j,Options.Modifiers(k),(uint)(k&0xffff))&&error==null)
                    error=Options.Display(config.KeysUsed[i])+" 已被占用，请换一组快捷键。";
            }
        }
        return error;
    }
    void Editing(bool active){
        if(closing ||active==editing || recording!=null)return;
        editing=active;if(active)Unbind();else warning=Bind(options);
    }
    string Commit(Options o){
        if(recording!=null)return "录制中，请先停止录制再更改设置。";
        editing=false;string err=Bind(o);
        if(err!=null){warning=Bind(options);return err;}
        try{Directory.CreateDirectory(o.Folder);o.Save();}
        catch{warning=Bind(options);throw;}
        options=o;warning=null;RefreshMenu();Tell("设置已保存，轻帧正在托盘运行");return null;
    }
    void OpenSettings(){
        if(closing||picking)return;
        if(recording!=null){recording.Activate();Tell("正在录屏，请先停止录制");return;}
        if(settings==null||settings.IsDisposed){
            settings=new Settings(options,Commit,Schedule,Editing);
            settings.FormClosed+=delegate{Editing(false);settings=null;};
        }
        if(warning!=null)settings.ShowWarning(warning);
        settings.Show();settings.WindowState=FormWindowState.Normal;settings.Activate();Desktop.SetForegroundWindow(settings.Handle);
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==Program.Wake && Program.Wake>0){if(tray!=null)BeginInvoke(new Action(OpenSettings));return;}
        if(m.Msg==0x312){
            int i=m.WParam.ToInt32()-First;
            if(i>=0&&i<6)Schedule((Mode)(i/2));return;
        }
        base.WndProc(ref m);
    }
    void Schedule(Mode mode){
        if(closing||picking)return;
        if(recording!=null){if(mode==Mode.Video)recording.Stop();else Tell("录屏中，停止后可截图");return;}
        picking=true;
        bool restore=settings!=null&&settings.Visible;
        if(restore){settings.Hide();Editing(false);}
        menu.Close();
        Toast.Dismiss();
        BeginInvoke(new Action(delegate{
            try{Desktop.DwmFlush();Pick(mode,restore);}
            catch(Exception ex){Ui.Error("捕捉失败\r\n"+ex.Message);}
            finally{picking=false;}
        }));
    }
    void Pick(Mode mode,bool restore){
        var virtualScreen=SystemInformation.VirtualScreen;
        Job action;Rectangle area;Bitmap selection=null;bool saveAs=false,editorExported=false;int radius=0;
        using(var frozen=Desktop.Freeze(virtualScreen))
        using(var overlay=new Selection(virtualScreen,frozen,Desktop.Windows(virtualScreen),options.Snap,mode,options,(owner,b,copy,save)=>Export(owner,b,true,copy,save))){
            overlay.ShowDialog();
            action=overlay.Choice;area=overlay.Area;saveAs=overlay.SaveAs;editorExported=overlay.EditorExported;
            selection=overlay.TakeReadImage();
            if(!editorExported&&selection==null&&action!=Job.Cancel&&action!=Job.Record){
                var local=area;local.Offset(-virtualScreen.X,-virtualScreen.Y);
                radius=action==Job.Read?0:overlay.Radius;
                selection=Screenshot.Crop(frozen,local,radius);
            }
        }
        if(editorExported)return;
        if(action==Job.Cancel){if(restore){picking=false;OpenSettings();}return;}
        if(action==Job.Record){StartVideo(area);return;}
        if(action==Job.Read){Recognize(selection);return;}
        using(selection){
            if(action==Job.Edit)return; // Inline editing is handled by the selection form.
            Export(null,selection,radius>0,action==Job.Copy,saveAs);
        }
    }
    bool Export(IWin32Window owner,Bitmap image,bool pngClipboard,bool copy,bool saveAs){
        if(copy){if(pngClipboard)Screenshot.CopyPng(image);else Screenshot.Copy(image,0);}
        if(!copy||options.AutoSave){
            string path=options.NewPath(".png");
            if(saveAs){
                using(var d=new SaveFileDialog{Filter="PNG 图片 (*.png)|*.png",InitialDirectory=options.Folder,FileName=Path.GetFileName(path)}){
                    if(d.ShowDialog(owner)!=DialogResult.OK)return false;
                    path=d.FileName;
                }
            }
            image.Save(path,ImageFormat.Png);
            Tell(copy?"已复制并保存图片":"图片已保存");
        }else Tell("图片已复制到剪贴板");
        return true;
    }
    void OpenImage(){
        if(closing||picking||recording!=null)return;
        picking=true;menu.Close();Toast.Dismiss();
        BeginInvoke(new Action(delegate{
            try{
                using(var d=new OpenFileDialog{Filter="图片 (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",Multiselect=false,CheckFileExists=true}){
                    if(d.ShowDialog()!=DialogResult.OK)return;
                    ImageEditor editor;
                    // Release the original file before the editor opens (including Save As to its path).
                    using(var loaded=new Bitmap(d.FileName))editor=new ImageEditor(loaded,(owner,b,copy,save)=>Export(owner,b,true,copy,save),options.EditorMiniMap);
                    using(editor)editor.ShowDialog();
                }
            }catch(Exception ex){Ui.Error("打开图片失败\r\n"+ex.Message);}
            finally{picking=false;RefreshMenu();}
        }));
    }
    async void Recognize(Bitmap selection){
        var text=new Readout(options);
        text.Show();text.Activate();string result="",error=null;string tag=options.Language;
        try{using(selection)result=await Task.Run(()=>Reader.Read(selection,tag));}
        catch(Exception ex){error=ex.Message;}
        if(!text.IsDisposed)text.Complete(result,error);
    }
    void StartVideo(Rectangle area){
        Desktop.DwmFlush();
        recording=new Recording(area,options);RefreshMenu();
        recording.Done=delegate(string path,string error){
            recording=null;RefreshMenu();
            if(error!=null)Ui.Error(error);else Tell("录屏已保存为 MP4");
            if(quitAfterRecording)Quit();
        };
        recording.Show();
    }
    static void Tell(string what){Toast.ShowMessage(what);}
    void Quit(){
        if(recording!=null){quitAfterRecording=true;recording.Stop();return;}
        if(closing)return;closing=true;Unbind();tray.Visible=false;Application.ExitThread();
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            closing=true;
            if(IsHandleCreated)Unbind();
            if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}
            if(menu!=null)menu.Dispose();
            if(settings!=null)settings.Dispose();
        }
        base.Dispose(disposing);
    }
}
internal sealed class Toast:Form {
    static Toast current;
    System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=1600};
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
    public static void Dismiss(){if(current!=null&&!current.IsDisposed)current.Close();current=null;}
    public static void ShowMessage(string text){
        Dismiss();current=new Toast();
        var f=current;
        f.FormBorderStyle=FormBorderStyle.None;f.ShowInTaskbar=false;f.TopMost=true;f.StartPosition=FormStartPosition.Manual;
        f.ClientSize=new Size(288,48);f.BackColor=Ui.Night;Ui.SetRound(f,11);
        var work=Screen.FromPoint(Cursor.Position).WorkingArea;f.Location=new Point(work.Right-308,work.Bottom-69);
        var lbl=Ui.Label(f,text,10,2,268,44,Ui.Bold,Ui.Mint);lbl.TextAlign=ContentAlignment.MiddleCenter;
        lbl.Click+=delegate{f.Close();};
        f.timer.Tick+=delegate{f.Close();};
        f.FormClosed+=delegate{f.timer.Dispose();};
        f.Show();f.timer.Start();
    }
}
}
