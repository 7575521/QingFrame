using System;
using System.Threading;
using Windows.Foundation;
using Windows.Storage;
using Windows.Media.Editing;
using Windows.Graphics.Imaging;

class Verify{
 static T Wait<T>(IAsyncOperation<T> op){
    for(int i=0;op.Status==AsyncStatus.Started && i<500;i++) Thread.Sleep(20);
    return op.GetResults();
 }
 static int Main(string[] args){
    try{
      var file=Wait(StorageFile.GetFileFromPathAsync(System.IO.Path.GetFullPath(args[0])));
      var clip=Wait(MediaClip.CreateFromFileAsync(file));
      var comp=new MediaComposition();comp.Clips.Add(clip);
      Console.WriteLine("Length={0}ms",comp.Duration.TotalMilliseconds);
      using(var stream=Wait(comp.GetThumbnailAsync(TimeSpan.FromMilliseconds(200),320,180,VideoFramePrecision.NearestFrame))){
          var decoder=Wait(BitmapDecoder.CreateAsync(stream));
          var pixels=Wait(decoder.GetPixelDataAsync(BitmapPixelFormat.Rgba8,BitmapAlphaMode.Ignore,new BitmapTransform(),ExifOrientationMode.IgnoreExifOrientation,ColorManagementMode.DoNotColorManage)).DetachPixelData();
          int a=(int)(decoder.PixelWidth*20+180)*4,b=(int)(decoder.PixelWidth*160+180)*4;
          Console.WriteLine("Top R={0} B={1}, Bottom R={2} B={3}",pixels[a],pixels[a+2],pixels[b],pixels[b+2]);
          if(pixels[a]<190 || pixels[b+2]<190)return 2;
      }
      return 0;
    }catch(Exception ex){Console.WriteLine(ex);return 1;}
 }
}
