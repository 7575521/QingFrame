using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace QingFrame {
public sealed class Options {
    public string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"轻帧");
    public int[] KeysUsed=Defaults();
    public bool Snap=true,AutoSave=false,Pointer=true,EditorMiniMap=true;
    public bool CaptureCrosshair=false,CaptureMagnifier=false;
    public int Rate=15,Limit=1080;
    public string Language="";
    static int[] Defaults(){return new[]{(int)(Keys.Control|Keys.OemCloseBrackets),(int)(Keys.Control|Keys.OemOpenBrackets),(int)(Keys.Control|Keys.Alt|Keys.T)};}
    static string LegacyFile {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QingFrame","settings.xml");}}
    internal static string FileName {get{return Path.Combine(Path.GetDirectoryName(LegacyFile),"settings-v11.xml");}}
    internal static Options Load(){
        try{
            bool legacy=!File.Exists(FileName);
            using(var f=File.OpenRead(legacy?LegacyFile:FileName)){
                var o=(Options)new XmlSerializer(typeof(Options)).Deserialize(f);
                if(o.KeysUsed==null||o.KeysUsed.Length!=3||string.IsNullOrWhiteSpace(o.Folder))return new Options();
                var defaults=Defaults();
                int[] stock={(int)(Keys.Control|Keys.Alt|Keys.S),(int)(Keys.Control|Keys.Alt|Keys.R),(int)(Keys.Control|Keys.Alt|Keys.T)};
                var used=new System.Collections.Generic.HashSet<int>();
                for(int i=0;i<3;i++){
                    int k=Normalize(o.KeysUsed[i]);
                    if(legacy&&k==stock[i]&&!o.KeysUsed.Select(Normalize).Contains(defaults[i]))k=defaults[i];
                    if(!Valid(k)||Variants(k).Any(used.Contains)){
                        k=defaults[i];if(Variants(k).Any(used.Contains))k=Enumerable.Range(65,26).Select(v=>v|(int)(Keys.Control|Keys.Alt|Keys.Shift)).First(v=>!used.Contains(v)&&!o.KeysUsed.Select(Normalize).Contains(v));
                    }
                    o.KeysUsed[i]=k;foreach(int variant in Variants(k))used.Add(variant);
                }
                if(Array.IndexOf(new[]{10,15,20,25,30},o.Rate)<0)o.Rate=15;
                if(Array.IndexOf(new[]{720,1080,1440},o.Limit)<0)o.Limit=1080;
                return o;
            }
        }catch{return new Options();}
    }
    internal void Save(){
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));string tmp=FileName+".tmp";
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
    static readonly int[] Oem={186,187,188,189,190,191,192,219,220,221,222,226};
    static readonly string[] OemName={";","=",",","-",".","/","\x60","[","\\","]","'","\\ (OEM102)"};
    internal static int Normalize(int shortcut){
        int c=shortcut&0xffff,m=shortcut&0x70000;
        if(c>=96&&c<=105)c-=48;
        else if(c==110)c=190;else if(c==111)c=191;else if(c==109)c=189;
        else if(c==107){c=187;m|=(int)Keys.Shift;}
        else if(c==106){c=56;m|=(int)Keys.Shift;}
        return c|m;
    }
    internal static bool Valid(int shortcut){
        int k=Normalize(shortcut),c=k&0xffff;
        return (k&((int)Keys.Control|(int)Keys.Alt))!=0&&((c>=65&&c<=90)||(c>=48&&c<=57)||Array.IndexOf(Oem,c)>=0);
    }
    // Register both top-row and keypad alternatives when their visible symbol is the same.
    internal static int[] Variants(int shortcut){
        int k=Normalize(shortcut),c=k&0xffff,m=k&0x70000;
        if(c>=48&&c<=57){
            if(c==56&&(m&(int)Keys.Shift)!=0)return new[]{k,(m&~(int)Keys.Shift)|106};
            return new[]{k,m|(c+48)};
        }
        if(c==190)return new[]{k,m|110};if(c==191)return new[]{k,m|111};if(c==189)return new[]{k,m|109};
        if(c==187&&(m&(int)Keys.Shift)!=0)return new[]{k,(m&~(int)Keys.Shift)|107};
        return new[]{k};
    }
    internal static uint Modifiers(int key){
        return (uint)(0x4000|((key&(int)Keys.Alt)!=0?1:0)|((key&(int)Keys.Control)!=0?2:0)|((key&(int)Keys.Shift)!=0?4:0));
    }
    internal static string Display(int shortcut){
        int k=Normalize(shortcut),c=k&0xffff,i=Array.IndexOf(Oem,c);
        string name=i>=0?OemName[i]:c>=48&&c<=57?((char)c).ToString():((Keys)c).ToString();
        return ((k&(int)Keys.Control)!=0?"Ctrl + ":"")+((k&(int)Keys.Alt)!=0?"Alt + ":"")+((k&(int)Keys.Shift)!=0?"Shift + ":"")+name;
    }
}
internal enum Mode {Shot,Video,Text}
internal enum Job {Copy,Save,Read,Record,Full,Cancel,Edit}
}
