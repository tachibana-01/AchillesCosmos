using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AchillesCosmos;

// Saved skins carry both embedded illustrations and procedurally rendered art.
internal static partial class Originals
{
    private static readonly Lazy<Skin[]> Gallery=new(Build);

    public static List<Skin> Create()
    {
        var result=new List<Skin>();
        foreach(var item in Gallery.Value)result.Add(item with {});
        return result;
    }

    private static Skin[] Build()
    {
        var basis=new Skin
        {
            Credit="AchillesCosmos · 原创插画与程序纹理", BackgroundOpacity=1, Detail=.82,
            ArtSize=162, FontSize=16, Padding=5, Ribbon=40, Radius=13, Speed=.6, Bold=true
        };
        return
        [
            basis with
            {
                Name="矩阵雨幕", Pattern="Terminal", StartColor="#010705", EndColor="#083622",
                AccentColor="#50FF8A", TextColor="#DBFFE7", SceneHorizon=.45,
                ArtSize=164, Speed=.90, Padding=4, Ribbon=38, Radius=2,
                Credit="AchillesCosmos · 程序字符雨与 AI 辅助墨镜插画",
                Background=Draw(1200,720,MatrixScreen), Decoration=Asset("Shades.png")
            },
            basis with
            {
                Name="夜城脉冲", Pattern="Neon", StartColor="#0A1015", EndColor="#FCEE0A",
                AccentColor="#FCEE0A", TextColor="#FFF336", SceneHorizon=.32,
                Side="Left", ArtSize=180, Speed=.76, Radius=3, Ribbon=39, Detail=.97,
                Credit="AchillesCosmos · AI 辅助城市与跑车插画，程序纹理",
                Background=Asset("Metropolis.png"), Decoration=Asset("Vehicle.png")
            },
            basis with
            {
                Name="群星彼岸", Pattern="Cosmos", StartColor="#080E29", EndColor="#442E70",
                AccentColor="#FFC87E", TextColor="#FFF4D7", SceneHorizon=.41, ArtSize=174,
                Speed=.49, Padding=4, Ribbon=41, Radius=16,
                Background=Draw(1200,720,DeepField), Decoration=Draw(512,480,Orrery)
            }
        ];
    }

    private static string Asset(string name)
    {
        using var stream=typeof(Originals).Assembly.GetManifestResourceStream("AchillesCosmos.Gallery."+name)
            ?? throw new InvalidDataException($"Missing built-in artwork: {name}");
        var bytes=new byte[checked((int)stream.Length)];
        stream.ReadExactly(bytes);
        return Convert.ToBase64String(bytes);
    }

    private static string Draw(int width,int height,Action<Canvas> paint)
    {
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen())paint(new Canvas(dc));
        var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var buffer=new MemoryStream();
        encoder.Save(buffer);
        return Convert.ToBase64String(buffer.GetBuffer(),0,(int)buffer.Length);
    }

    private sealed class Canvas(DrawingContext dc)
    {
        public DrawingContext Context => dc;
    }
}
