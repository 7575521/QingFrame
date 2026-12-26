using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Windows.Storage.Streams;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Globalization;

namespace QingFrame {
internal static class Reader {
    public static string[] Languages() {
        return OcrEngine.AvailableRecognizerLanguages.Select(l=>l.LanguageTag).ToArray();
    }
    public static async Task<string> Read(Bitmap bitmap, string language) {
        var tags = Languages();
        if(tags.Length == 0) throw new InvalidOperationException("系统没有可用的文字识别语言。请在 Windows 语言设置中安装文字识别组件。");
        var tag = tags.FirstOrDefault(t=>t==language) ?? tags.FirstOrDefault(t=>t.StartsWith("zh")) ?? tags[0];
        var engine = OcrEngine.TryCreateFromLanguage(new Language(tag));
        if(engine==null) throw new InvalidOperationException("无法启动本地文字识别，请检查 Windows 语言组件。");
        double scale=Math.Min((double)OcrEngine.MaxImageDimension/Math.Max(bitmap.Width,bitmap.Height), bitmap.Width<720 || bitmap.Height<165 ? 2.0 : (bitmap.Width<1550 && bitmap.Height<960 ? 1.25 : 1.0));
        int w=Math.Max(48,(int)(bitmap.Width*scale)),h=Math.Max(48,(int)(bitmap.Height*scale));
        byte[] pixels=new byte[w*h*4];
        using(var src=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(src)){
                g.Clear(Color.White);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(bitmap,new Rectangle(0,0,(int)(bitmap.Width*scale),(int)(bitmap.Height*scale)),0,0,bitmap.Width,bitmap.Height,GraphicsUnit.Pixel);
            }
            var data=src.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try { Marshal.Copy(data.Scan0,pixels,0,pixels.Length); } finally {src.UnlockBits(data);}
        }
        IBuffer buffer;
        using(var dataWriter=new DataWriter()){dataWriter.WriteBytes(pixels);buffer=dataWriter.DetachBuffer();}
        using(var soft=SoftwareBitmap.CreateCopyFromBuffer(buffer,BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore)){
            var op=engine.RecognizeAsync(soft);
            while(op.Status==Windows.Foundation.AsyncStatus.Started) await Task.Delay(15).ConfigureAwait(false);
            var result=op.GetResults();
            StringBuilder output=new StringBuilder();
            foreach(var line in result.Lines){
                string s=line.Text;
                if(tag.StartsWith("zh")) s=System.Text.RegularExpressions.Regex.Replace(s,@"(?<=[\u3400-\u9fff]) +(?=[\u3400-\u9fff，。！？：、])","");
                if(output.Length>0) output.AppendLine();
                output.Append(s);
            }
            return output.ToString().Trim();
        }
    }
}
}
