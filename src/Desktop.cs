using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Text;

namespace QingFrame {
internal static class Desktop {
    [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr wnd,int id,uint modifiers,uint code);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr wnd,int id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int RegisterWindowMessage(string message);
    [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr wnd,int id, IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr wnd);
    [DllImport("user32.dll")] internal static extern bool SetWindowDisplayAffinity(IntPtr wnd,int affinity);
    [DllImport("dwmapi.dll")] internal static extern int DwmFlush();
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr wnd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr wnd);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr wnd,out Rect r);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr wnd,StringBuilder name,int size);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr wnd,int which,out Rect r,int length);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] static extern int GetCloaked(IntPtr wnd,int which,out int value,int length);
    delegate bool WindowCallback(IntPtr wnd,IntPtr param);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowCallback cb,IntPtr param);
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int L,T,R,B; }
    [StructLayout(LayoutKind.Sequential)] struct CursorInfo {public int Size,Flags; public IntPtr Handle;public Point Position;}
    [StructLayout(LayoutKind.Sequential)] struct IconInfo {public int Icon,X,Y; public IntPtr Mask,Color;}
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr cursor,out IconInfo info);
    [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr icon,int w,int h,int step,IntPtr brush,int flags);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);
    [DllImport("user32.dll",SetLastError=true)] static extern IntPtr GetDC(IntPtr wnd);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr wnd, IntPtr dc);
    [DllImport("gdi32.dll",SetLastError=true)] static extern bool BitBlt(IntPtr dest,int x,int y,int w,int h,IntPtr source,int sx,int sy,int operation);

    public static List<Rectangle> Windows(Rectangle virtualScreen){
        var windows=new List<Rectangle>();
        EnumWindows(delegate(IntPtr hwnd,IntPtr unused){
            if(!IsWindowVisible(hwnd)||IsIconic(hwnd))return true;
            int hidden;
            if(GetCloaked(hwnd,14,out hidden,4)==0 && hidden!=0)return true;
            var sb=new StringBuilder(128);GetClassName(hwnd,sb,sb.Capacity);
            string cls=sb.ToString();
            if(cls=="WorkerW"||cls=="Progman"||cls=="Shell_TrayWnd"||cls=="Shell_SecondaryTrayWnd"||cls=="tooltips_class32"||cls=="SysShadow")return true;
            Rect r;
            if(DwmGetWindowAttribute(hwnd,9,out r,16)!=0 && !GetWindowRect(hwnd,out r))return true;
            var box=Rectangle.Intersect(virtualScreen,Rectangle.FromLTRB(r.L,r.T,r.R,r.B));
            if(box.Width>30 && box.Height>24){
                box.Offset(-virtualScreen.X,-virtualScreen.Y);
                windows.Add(box);
            }
            return true;
        },IntPtr.Zero);
        return windows;
    }
    public static void Frame(Bitmap frame,Rectangle region,bool cursor){
        Blit(frame,region,cursor,IntPtr.Zero);
    }
    static InvalidOperationException CaptureError(int code){
        if(code==5)return new InvalidOperationException("Windows 拒绝读取桌面（错误 5）。请确认桌面已解锁。若仍被拒绝，请联系管理员确认截屏权限。");
        return new InvalidOperationException("无法读取当前画面（Windows 错误 "+code+"）。请确认桌面已解锁，且显示器处于连接状态。");
    }
    internal static void Blit(Bitmap frame,Rectangle region,bool cursor,IntPtr sourceWindow){
        using(var g=Graphics.FromImage(frame)){
            IntPtr dest=g.GetHdc(),src=IntPtr.Zero;
            try{
                src=GetDC(sourceWindow);
                if(src==IntPtr.Zero)throw CaptureError(Marshal.GetLastWin32Error());
                if(!BitBlt(dest,0,0,region.Width,region.Height,src,region.X,region.Y,0x40CC0020))
                    throw CaptureError(Marshal.GetLastWin32Error());
                if(!cursor)return;
                var ci=new CursorInfo();ci.Size=Marshal.SizeOf(ci);
                if(!GetCursorInfo(ref ci)||ci.Flags!=1 || !region.Contains(ci.Position))return;
                IconInfo ii;
                if(!GetIconInfo(ci.Handle,out ii))return;
                try{DrawIconEx(dest,ci.Position.X-region.Left-ii.X,ci.Position.Y-region.Top-ii.Y,ci.Handle,0,0,0,IntPtr.Zero,3);}
                finally{ if(ii.Mask!=IntPtr.Zero)DeleteObject(ii.Mask);if(ii.Color!=IntPtr.Zero)DeleteObject(ii.Color); }
            }finally{g.ReleaseHdc(dest);if(src!=IntPtr.Zero)ReleaseDC(sourceWindow,src);}
        }
    }
    public static Bitmap Freeze(Rectangle area){
        Bitmap b=new Bitmap(area.Width,area.Height,PixelFormat.Format32bppRgb);
        try{Frame(b,area,false);return b;}catch{b.Dispose();throw;}
    }
    public static Rectangle LocalWork(Control view,Point location){
        var rect=Screen.FromPoint(view.PointToScreen(location)).WorkingArea;
        return Rectangle.Intersect(view.ClientRectangle,view.RectangleToClient(rect));
    }
    public static int Clamp(int value,int min,int max){return Math.Max(min,Math.Min(value,max));}
}
}
