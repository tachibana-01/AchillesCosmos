using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AchillesCosmos;

public partial class MainWindow
{
    // Local collections can be much larger than the viewport. Decode one visible
    // package at a time. Keep a detached copy of the small image, never the skin.
    private readonly List<(Border Slot,string Path)> photoSlots=[];
    private readonly Dictionary<string,(DateTime Stamp,BitmapSource? Photo)> photos=new(StringComparer.OrdinalIgnoreCase);
    private bool loadingPhotos;

    private static BitmapSource? SmallPhoto(string path)
    {
        var skin=SkinStore.Read(path);
        var source=SkinStore.Decode(skin.Decoration)??SkinStore.Decode(skin.Background)??SkinStore.Decode(skin.CompanionImage);
        if(source==null)return null;
        var scale=Math.Min(1,100d/Math.Max(source.PixelWidth,source.PixelHeight));
        var copy=new WriteableBitmap(scale<1?new TransformedBitmap(source,new ScaleTransform(scale,scale)):source);
        copy.Freeze();
        return copy;
    }

    private async void ShowThumbnails()
    {
        if(loadingPhotos || closing || !Shelf.IsVisible)return;
        loadingPhotos=true;
        try
        {
            while(!closing && Shelf.IsVisible)
            {
                var (slot,path)=photoSlots.Find(x=>{
                    if(x.Slot.Tag!=null || !x.Slot.IsVisible || !x.Slot.IsArrangeValid)return false;
                    double y=x.Slot.TranslatePoint(new Point(),Shelf).Y;
                    return y>=-55 && y<Shelf.ActualHeight+15;
                });
                if(slot==null)break;
                slot.Tag=path;
                try
                {
                    DateTime stamp=File.GetLastWriteTimeUtc(path);
                    if(!photos.TryGetValue(path,out var entry) || entry.Stamp!=stamp)
                    {
                        entry=(stamp,await Task.Run(()=>SmallPhoto(path)));
                        if(closing)return;
                        if(photos.Count>=48)photos.Clear();
                        photos[path]=entry;
                    }
                    // A cached image can arrive during layout, before Loaded fires.
                    // The slot is already marked processed, so do not drop that hit.
                    if(entry.Photo!=null)
                        slot.Child=new Image{Source=entry.Photo,Stretch=Stretch.Uniform};
                }
                catch(Exception ex) when(ex is not OutOfMemoryException)
                {
                    // A moved or invalid file is reported on open. Its draft can still be recovered.
                    slot.ToolTip="暂无预览";
                }
            }
        }
        finally { loadingPhotos=false; }
    }
}
