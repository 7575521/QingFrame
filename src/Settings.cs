using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Text;

namespace QingFrame {
internal sealed class Settings:Form {
    TextBox folder;
    HotField[] fields=new HotField[3];
    Switch snap,autoSave,cursor,miniMap,crosshair,magnifier;
    ComboBox rate,size,language;
    string[] tags=new string[0];
    Func<Options,string> commit;
    Label note;
    float zoom=1;
    public Settings(Options o,Func<Options,string> save,Action<Mode> begin,Action<bool> editing){
        commit=save;
        Text="轻帧 1.3.1  ·  设置";Icon=Ui.Logo;Font=Ui.Body;BackColor=Ui.Background;DoubleBuffered=true;
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(712,610);
        Ui.Label(this,"轻帧",78,17,132,32,Ui.Title,Ui.Ink);
        Ui.Label(this,"屏幕捕捉工具",79,47,158,24,Ui.Tiny,Ui.Sub);
        Ui.Button(this,"截图",341,25,100,40,()=>begin(Mode.Shot),1,"\uE722");
        Ui.Button(this,"录屏",450,25,98,40,()=>begin(Mode.Video),0,"\uE714");
        Ui.Button(this,"提取文字",557,25,131,40,()=>begin(Mode.Text),0,"\uE8D2");
        Ui.Label(this,"全局快捷键",42,106,150,26,Ui.Caption,Ui.Ink);
        Ui.Label(this,"支持字母、数字及标点组合键",437,106,242,26,Ui.Tiny,Ui.Sub);
        string[] titles={"区域截图","录屏 / 停止录屏","提取文字"};
        for(int i=0;i<3;i++){
            int x=44+i*214;
            Ui.Label(this,titles[i],x,143,193,22,Ui.Tiny,Ui.Sub);
            var f=new HotField{Bounds=new Rectangle(x,169,195,39),AccessibleName=titles[i]};
            fields[i]=f;Controls.Add(f);
            f.GotFocus+=delegate{editing(true);};f.LostFocus+=delegate{editing(false);};
        }
        Ui.Label(this,"保存与捕捉",42,257,150,28,Ui.Caption,Ui.Ink);
        Ui.Label(this,"PNG 图片   /   MP4 无声视频   /   TXT 文本",395,259,280,24,Ui.Tiny,Ui.Sub);
        folder=new TextBox{Bounds=new Rectangle(45,301,530,32),AutoSize=false,Font=Ui.Body,BorderStyle=BorderStyle.FixedSingle,AccessibleName="保存文件夹"};
        Controls.Add(folder);
        Ui.Button(this,"浏览…",585,298,83,38,Browse,0,"",Color.White);
        Ui.Label(this,"录制帧率",43,349,180,22,Ui.Tiny,Ui.Sub);
        Ui.Label(this,"录制分辨率上限",257,349,180,22,Ui.Tiny,Ui.Sub);
        Ui.Label(this,"本地识别语言",471,349,180,22,Ui.Tiny,Ui.Sub);
        rate=Box(44,"录制帧率",new[]{"10 fps","15 fps","20 fps","25 fps","30 fps"});
        size=Box(258,"录制分辨率上限",new[]{"720p","1080p","1440p"});
        try{tags=Reader.Languages();}catch{}
        language=Box(472,"识别语言",new[]{tags.Length==0?"缺少 OCR 语言包":"自动（中文优先）"}.Concat(tags).ToArray());
        language.Enabled=tags.Length!=0;
        snap=Toggle(44,"自动对齐窗口");autoSave=Toggle(258,"复制时也保存");cursor=Toggle(472,"录屏包含鼠标");
        miniMap=Toggle(44,"\u7f16\u8f91\u5668\u9e1f\u77b0\u56fe",480);
        crosshair=Toggle(258,"截图十字准星",480);magnifier=Toggle(472,"截图放大镜",480);
        note=Ui.Label(this,"关闭窗口后驻留托盘，双击图标打开设置。",24,552,335,37,Ui.Tiny,Ui.Sub);
        Ui.Button(this,"恢复默认",362,553,101,38,()=>SetValues(new Options()),0);
        var cancel=Ui.Button(this,"取消",470,553,83,38,Close,0);
        CancelButton=cancel;
        var ok=Ui.Button(this,"保存设置",562,553,126,38,Apply,1);
        AcceptButton=ok;ok.TabIndex=0;ActiveControl=ok;
        SetValues(o);
        using(var g=CreateGraphics()) zoom=Math.Min(g.DpiX/96f,Math.Min((Screen.FromControl(this).WorkingArea.Height-64)/610f,(Screen.FromControl(this).WorkingArea.Width-24)/712f));
        if(zoom>1.01f)Scale(new SizeF(zoom,zoom));else zoom=1;
    }
    ComboBox Box(int x,string desc,string[] items){
        var combo=new ComboBox(){Bounds=new Rectangle(x,378,194,30),DropDownStyle=ComboBoxStyle.DropDownList,Font=Ui.Body,AccessibleName=desc};
        combo.Items.AddRange(items);Controls.Add(combo);return combo;
    }
    Switch Toggle(int x,string title,int y=444){
        var sw=new Switch{Location=new Point(x+148,y),AccessibleName=title,Text=""};
        Controls.Add(sw);
        var label=Ui.Label(this,title,x,y-3,140,32,Ui.Body,Ui.Ink);
        label.Cursor=Cursors.Hand;label.Click+=delegate{sw.Checked=!sw.Checked;};return sw;
    }
    void SetValues(Options o){
        for(int i=0;i<3;i++){fields[i].Binding=o.KeysUsed[i];fields[i].Invalidate();}
        folder.Text=o.Folder;rate.SelectedItem=o.Rate+" fps";size.SelectedItem=o.Limit+"p";language.SelectedIndex=Array.IndexOf(tags,o.Language)+1;
        cursor.Checked=o.Pointer;autoSave.Checked=o.AutoSave;snap.Checked=o.Snap;miniMap.Checked=o.EditorMiniMap;crosshair.Checked=o.CaptureCrosshair;magnifier.Checked=o.CaptureMagnifier;
    }
    void Browse(){
        using(var dialog=new FolderBrowserDialog{SelectedPath=folder.Text,Description="选择截图、视频和文字的默认保存位置"}){
            if(dialog.ShowDialog(this)==DialogResult.OK)folder.Text=dialog.SelectedPath;
        }
    }
    void Apply(){
        try{
            string path=folder.Text.Trim();
            if(!Path.IsPathRooted(path) || path.Length<3)throw new Exception("请选择完整的保存目录。");
            var o=new Options{Folder=Path.GetFullPath(path),KeysUsed=fields.Select(f=>f.Binding).ToArray(),Snap=snap.Checked,
                AutoSave=autoSave.Checked,Pointer=cursor.Checked,EditorMiniMap=miniMap.Checked,CaptureCrosshair=crosshair.Checked,CaptureMagnifier=magnifier.Checked,Rate=new[]{10,15,20,25,30}[rate.SelectedIndex],
                Limit=new[]{720,1080,1440}[size.SelectedIndex],Language=language.SelectedIndex>0?tags[language.SelectedIndex-1]:""};
            if(o.KeysUsed.Any(k=>!Options.Valid(k)))throw new Exception("请使用 Ctrl 或 Alt 加字符键。");
            var variants=o.KeysUsed.SelectMany(Options.Variants).ToArray();
            if(variants.Distinct().Count()!=variants.Length)throw new Exception("三个快捷键不能相同。");
            string error=commit(o);if(!string.IsNullOrEmpty(error))throw new Exception(error);
            Close();
        }catch(Exception ex){Ui.Error(ex.Message);}
    }
    public void ShowWarning(string msg){note.Text=msg;note.ForeColor=Ui.Red;}
    protected override void OnPaintBackground(PaintEventArgs e){
        base.OnPaintBackground(e);
        var g=e.Graphics;var s=g.Save();g.ScaleTransform(zoom,zoom);
        Ui.Round(g,new Rectangle(24,90,663,139),13,Color.White,Ui.Border);
        Ui.Round(g,new Rectangle(24,243,663,286),13,Color.White,Ui.Border);
        using(var p=new Pen(Ui.Border))g.DrawLine(p,44,425,666,425);
        g.DrawIcon(Ui.Logo,new Rectangle(24,23,44,44));g.Restore(s);
    }
}
internal sealed class Readout:Form {
    TextBox output;
    Label info;
    Options options;
    Tile copy,save;
    public Readout(Options config){
        options=config;StartPosition=FormStartPosition.CenterScreen;Icon=Ui.Logo;Text="轻帧  ·  提取文字";
        Font=Ui.Body;BackColor=Ui.Background;ClientSize=new Size(630,438);MinimumSize=new Size(520,350);
        Ui.Label(this,"识别结果",20,13,140,38,Ui.Title,Ui.Ink);
        var hint=Ui.Label(this,"本地识别，可直接编辑校对",389,16,224,32,Ui.Tiny,Ui.Sub);hint.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        output=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,AcceptsReturn=true,Bounds=new Rectangle(22,63,586,300),Font=Ui.Font(12),BorderStyle=BorderStyle.FixedSingle,ReadOnly=true,Text="正在识别文字…",Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Right|AnchorStyles.Bottom};
        Controls.Add(output);
        output.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Control&&e.KeyCode==Keys.A){output.SelectAll();e.SuppressKeyPress=true;}};
        info=Ui.Label(this,"正在处理",20,378,310,39,Ui.Tiny,Ui.Sub);info.Anchor=AnchorStyles.Left|AnchorStyles.Bottom;
        save=Ui.Button(this,"另存为 TXT",356,378,120,39,SaveText);
        copy=Ui.Button(this,"复制全文",487,378,122,39,CopyText,1);
        save.Anchor=copy.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;copy.Enabled=save.Enabled=false;
        output.TextChanged+=delegate{copy.Enabled=save.Enabled=output.TextLength!=0;info.Text=output.TextLength+" 个字符";};
    }
    public void Complete(string value,string error){
        output.ReadOnly=false;output.Text=value;output.Select(0,0);
        if(value.Length==0){info.Text=error??"未识别到文字，请重新框选清晰的文字区域。";info.ForeColor=Ui.Red;}
        if(error!=null)Ui.Error(error);
    }
    void CopyText(){try{Clipboard.SetText(output.Text);info.Text="已复制到剪贴板";}catch(Exception ex){Ui.Error(ex.Message);}}
    void SaveText(){
        try{using(var d=new SaveFileDialog{Filter="文本文档 (*.txt)|*.txt",InitialDirectory=options.Folder,FileName=Path.GetFileName(options.NewPath(".txt"))}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            File.WriteAllText(d.FileName,output.Text,Encoding.UTF8);info.Text="已保存  "+Path.GetFileName(d.FileName);
        }}catch(Exception ex){Ui.Error(ex.Message);}
    }
}}
