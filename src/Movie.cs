using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace QingFrame {
// The reserved entries preserve the order of the Windows Media Foundation COM interfaces.
[ComImport,Guid("44AE0FA8-EA31-4109-8D2E-4CAE4997C555"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFMediaType {
    void A0();void A1();void A2();void A3();void A4();void A5();void A6();void A7();void A8();void A9();
    void A10();void A11();void A12();void A13();void A14();void A15();void A16();void A17();
    void SetU32(ref Guid key,int value);
    void SetU64(ref Guid key,long value);
    void A20();
    void SetGuid(ref Guid key,ref Guid value);
}
[ComImport,Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFSinkWriter {
    void AddStream(IMFMediaType type,out int index);
    void SetInputMediaType(int index,IMFMediaType type, IntPtr attributes);
    void BeginWriting();
    void WriteSample(int index, IMFSample sample);
    void Tick();void Marker();void EndSegment();void Flush();
    void Finish();
}
[ComImport,Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFSample {
    void A0();void A1();void A2();void A3();void A4();void A5();void A6();void A7();void A8();void A9();
    void A10();void A11();void A12();void A13();void A14();void A15();void A16();void A17();void A18();void A19();
    void A20();void A21();void A22();void A23();void A24();void A25();void A26();void A27();void A28();void A29();
    void GetFlags();void SetFlags();void GetTime();void SetSampleTime(long value);
    void GetDuration();void SetSampleDuration(long value);
    void GetBufferCount();void GetBuffer();void ConvertToContiguousBuffer();void AddBuffer(IMFMediaBuffer buffer);
}
[ComImport,Guid("045fa593-8799-42b8-bc8d-8968c6453507"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFMediaBuffer {
    void Lock(out IntPtr start, out int max, out int used);
    void Unlock();void GetCurrentLength();void SetCurrentLength(int used);
}
internal sealed class Movie : IDisposable {
    [DllImport("mfplat.dll")] static extern int MFStartup(int version,int flags);
    [DllImport("mfplat.dll")] static extern int MFShutdown();
    [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IMFMediaType type);
    [DllImport("mfplat.dll")] static extern int MFCreateSample(out IMFSample sample);
    [DllImport("mfplat.dll")] static extern int MFCreateMemoryBuffer(int size,out IMFMediaBuffer buffer);
    [DllImport("mfreadwrite.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int MFCreateSinkWriterFromURL(string path, IntPtr stream, IntPtr attributes, out IMFSinkWriter writer);
    [DllImport("kernel32.dll",EntryPoint="RtlMoveMemory")] static extern void Copy(IntPtr dest,IntPtr source,UIntPtr count);
    static void Check(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr);}
    static void G(IMFMediaType t,string key,string value){Guid k=new Guid(key),v=new Guid(value); t.SetGuid(ref k,ref v);}
    static void U(IMFMediaType t,string key,int v){Guid k=new Guid(key); t.SetU32(ref k,v);}
    static void Pair(IMFMediaType t,string key,int a,int b){Guid k=new Guid(key); t.SetU64(ref k,((long)a<<32)|(uint)b);}
    static void Release(object item){if(item!=null)Marshal.ReleaseComObject(item);}
    IMFSinkWriter writer;
    int track,w,h,fps;
    bool started,writing;
    void Configure(IMFMediaType t,bool video){
        G(t,"48eba18e-f8c9-4687-bf11-0a74c9f96a8f","73646976-0000-0010-8000-00AA00389B71");
        G(t,"f7e34c9a-42e8-4714-b74b-cb29d72c35e5",(video?"34363248":"00000016")+"-0000-0010-8000-00AA00389B71");
        U(t,"e2724bb8-e676-4806-b4b2-a8d6efb44ccd",2);
        Pair(t,"1652c33d-d6b2-4012-b834-72030849a37d",w,h);
        Pair(t,"c459a2e8-3d2c-4e44-b132-fee5156c7bb0",fps,1);
        Pair(t,"c6376a1e-8d0a-4027-be45-6d9a0ad39bb6",1,1);
        if(video) U(t,"20332624-fb0d-4d9e-bd0d-cbf6786c102e",Math.Min(12000000,Math.Max(900000,(int)(w*h*fps*0.19))));
        else U(t,"644b4e48-1e02-4516-b0eb-c01ca9d49ac6",w*4);
    }
    public Movie(string path,Size size,int frameRate){
        w=size.Width;h=size.Height;fps=frameRate;
        Check(MFStartup(0x20070,0));started=true;
        IMFMediaType src=null,dst=null;
        try{
            Check(MFCreateSinkWriterFromURL(path,IntPtr.Zero,IntPtr.Zero,out writer));
            Check(MFCreateMediaType(out dst));Configure(dst,true);
            writer.AddStream(dst,out track);
            Check(MFCreateMediaType(out src));Configure(src,false);
            writer.SetInputMediaType(track,src,IntPtr.Zero);
            writer.BeginWriting();writing=true;
        }catch{ Dispose();throw; }
        finally {Release(src);Release(dst);}
    }
    public void Frame(Bitmap frame,long timestamp,long duration){
        if(frame.Width!=w || frame.Height!=h)throw new ArgumentException("画面尺寸不一致");
        IMFMediaBuffer buf=null;
        IMFSample sample=null;
        try{
            int count=w*h*4;
            Check(MFCreateMemoryBuffer(count,out buf));
            IntPtr dest;int max,used;
            buf.Lock(out dest,out max,out used);
            try{
                var data=frame.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
                try{
                    if(data.Stride==w*4)Copy(dest,data.Scan0,(UIntPtr)count);
                    else for(int y=0;y<h;y++)Copy(dest+y*w*4,data.Scan0+y*data.Stride,(UIntPtr)(w*4));
                }finally{frame.UnlockBits(data);}
            }finally{buf.Unlock();}
            buf.SetCurrentLength(count);
            Check(MFCreateSample(out sample));
            sample.AddBuffer(buf);sample.SetSampleTime(timestamp);sample.SetSampleDuration(duration);
            writer.WriteSample(track,sample);
        }finally{Release(sample);Release(buf);}
    }
    public void Dispose(){
        try{ if(writing){writing=false;writer.Finish();} }
        finally{Release(writer);writer=null;if(started){MFShutdown();started=false;}}
    }
}
}
