using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QingFrame {
// A Windows cursor is composed at the pointer position by the OS, independently of WM_PAINT.
internal sealed class CaptureCursor:IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct IconInfo {
        [MarshalAs(UnmanagedType.Bool)] public bool Icon;
        public uint XHot,YHot;
        public IntPtr Mask,Color;
    }
    [DllImport("user32.dll",SetLastError=true)] static extern bool GetIconInfo(IntPtr icon,out IconInfo info);
    [DllImport("user32.dll",SetLastError=true)] static extern IntPtr CreateIconIndirect(ref IconInfo info);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll")] static extern bool DestroyCursor(IntPtr cursor);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [StructLayout(LayoutKind.Sequential)]
    struct NativeBitmap {
        public int Type,Width,Height,WidthBytes;
        public ushort Planes,BitsPixel;
        public IntPtr Bits;
    }
    [DllImport("gdi32.dll",EntryPoint="GetObjectW")] static extern int GetObjectNative(IntPtr obj,int size,out NativeBitmap bitmap);
    [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr icon,int w,int h,uint step,IntPtr brush,uint flags);
    // WinForms Cursor.Size can return system cursor metrics rather than this custom bitmap.
    public static Size RasterSize(Cursor value){
        IconInfo info=new IconInfo();
        try{
            if(value==null||!GetIconInfo(value.Handle,out info))return Size.Empty;
            NativeBitmap bmp;
            bool mono=info.Color==IntPtr.Zero;
            if(GetObjectNative(mono?info.Mask:info.Color,Marshal.SizeOf(typeof(NativeBitmap)),out bmp)==0)return Size.Empty;
            return new Size(bmp.Width,mono?bmp.Height/2:bmp.Height);
        }finally{
            if(info.Mask!=IntPtr.Zero)DeleteObject(info.Mask);
            if(info.Color!=IntPtr.Zero)DeleteObject(info.Color);
        }
    }
    public static bool DrawPreview(Graphics g,Cursor value,Point location){
        var size=RasterSize(value);if(size.IsEmpty)return false;
        var hdc=g.GetHdc();
        try{return DrawIconEx(hdc,location.X,location.Y,value.Handle,size.Width,size.Height,0,IntPtr.Zero,3);}
        finally{g.ReleaseHdc(hdc);}
    }
    IntPtr handle;
    public Cursor Value{get;private set;}
    CaptureCursor(IntPtr h){handle=h;Value=new Cursor(h);}
    public static CaptureCursor TryCreate(){
        IntPtr icon=IntPtr.Zero,cursor=IntPtr.Zero;
        IconInfo info=new IconInfo();
        try{
            int center=CaptureAssist.CrossRadius+2,size=center*2+1;
            using(var bmp=new Bitmap(size,size,PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(bmp)){g.Clear(Color.Transparent);CaptureAssist.DrawCross(g,new Point(center,center),new Rectangle(0,0,size,size));}
                icon=bmp.GetHicon();
            }
            if(icon==IntPtr.Zero||!GetIconInfo(icon,out info))return null;
            info.Icon=false;info.XHot=(uint)(CaptureAssist.CrossRadius+2);info.YHot=info.XHot;
            cursor=CreateIconIndirect(ref info);
            if(cursor==IntPtr.Zero)return null;
            var result=new CaptureCursor(cursor);cursor=IntPtr.Zero;return result;
        }catch{return null;}
        finally{
            if(cursor!=IntPtr.Zero)DestroyCursor(cursor);
            if(info.Mask!=IntPtr.Zero)DeleteObject(info.Mask);
            if(info.Color!=IntPtr.Zero)DeleteObject(info.Color);
            if(icon!=IntPtr.Zero)DestroyIcon(icon);
        }
    }
    public void Dispose(){
        if(Value!=null){Value.Dispose();Value=null;}
        if(handle!=IntPtr.Zero){DestroyCursor(handle);handle=IntPtr.Zero;}
    }
}
}