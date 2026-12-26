using System;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace QingFrame {
public sealed class Options {
    public string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"轻帧");
    public int[] KeysUsed=new int[]{(int)(Keys.Control|Keys.Alt|Keys.S),(int)(Keys.Control|Keys.Alt|Keys.R),(int)(Keys.Control|Keys.Alt|Keys.T)};
    public bool Snap=true,AutoSave=false,Pointer=true;
    public int Rate=15,Limit=1080;
    public string Language="";
    internal static string FileName {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QingFrame","settings.xml");}}
    internal static Options Load(){
        try{using(var f=File.OpenRead(FileName)){
            var o=(Options)new XmlSerializer(typeof(Options)).Deserialize(f);
            if(o.KeysUsed==null||o.KeysUsed.Length!=3||string.IsNullOrWhiteSpace(o.Folder))return new Options();
            if(Array.IndexOf(new[]{10,15,20,25,30},o.Rate)<0)o.Rate=15;
            if(Array.IndexOf(new[]{720,1080,1440},o.Limit)<0)o.Limit=1080;
            return o;
        }}catch{return new Options();}
    }
    internal void Save(){
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        string tmp=FileName+".tmp";
        using(var f=File.Create(tmp))new XmlSerializer(typeof(Options)).Serialize(f,this);
        if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);
    }
    internal string NewPath(string extension){
        Directory.CreateDirectory(Folder);
        string stem=Path.Combine(Folder,"轻帧_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
        string path=stem+extension;
        for(int i=2;File.Exists(path);i++)path=stem+"_"+i+extension;
        return path;
    }
    internal static string Display(int shortcut){
        var k=(Keys)shortcut;
        var code=k&Keys.KeyCode;
        return ((k&Keys.Control)!=0?"Ctrl + ":"")+((k&Keys.Alt)!=0?"Alt + ":"")+((k&Keys.Shift)!=0?"Shift + ":"")+
          (code>=Keys.D0&&code<=Keys.D9?((char)code).ToString():code.ToString());
    }
}
internal enum Mode {Shot,Video,Text}
internal enum Job {Copy,Save,Read,Record,Full,Cancel}
}
