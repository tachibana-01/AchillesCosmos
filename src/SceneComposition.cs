using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AchillesCosmos;

internal sealed partial class Artwork
{
    private DrawingGroup? poster;
    private Rect posterBounds;

    // Use non-destructive viewboxes. A different list length changes the field
    // of view without stretching faces or the architecture on either side.
    private ImageBrush ScenicCrop(BitmapSource image,Rect box,double horizon) =>
        ScenicCrop(image,box,horizon,s.SceneFocus??(HasMontage && s.Pattern=="Promenade"?.425:.5),s.SceneZoom);

    private static ImageBrush ScenicCrop(BitmapSource image,Rect box,double horizon,double focus,double zoom)
    {
        double fit=(double)image.PixelWidth/image.PixelHeight*box.Height/box.Width;
        double height=Math.Min(1,fit)/zoom,width=Math.Min(1,1/fit)/zoom;
        double top=Math.Clamp(horizon-height*.5,0,1-height);
        double left=Math.Clamp(focus-width*.5,0,1-width);
        return new ImageBrush(image){Stretch=Stretch.Fill,Viewbox=new Rect(left,top,width,height)};
    }

    public DrawingGroup Poster(Rect box)
    {
        if(poster==null || box!=posterBounds)
        {
            posterBounds=box;
            poster=new DrawingGroup();
            using(var dc=poster.Open())
            {
                if(box.Width>0 && box.Height>0 && HasScene)
                {
                    if(HasMontage) PaintMontage(dc,box,true);
                    else if(s.RibbonBackground.Length==0)
                        dc.DrawRectangle(ScenicCrop(wallpaper!,box,s.SceneHorizon!.Value),null,box);
                    else if(SkinStore.Decode(s.Background) is BitmapSource backdrop)
                        // An unjoined ribbon has an independent desktop backdrop.
                        dc.DrawRectangle(ScenicCrop(backdrop,box,s.MainHorizon??.5,s.MainFocus??.5,s.MainZoom),null,box);
                }
            }
            poster.Freeze();
        }
        return poster;
    }

    internal double SeamPosition(bool full) => s.SceneSplit??(s.Pattern=="Promenade" ? (full?.45:.57) : .5);

    // Preserve the old aspect-sensitive slant until the user sets an angle.
    // A signed angle is measured from vertical, with the top leaning right at +45°.
    internal (Point Top, Point Bottom) Seam(Rect b,bool full)
    {
        double middle=b.X+b.Width*SeamPosition(full);
        double rise=s.SceneAngle is double angle ? b.Height*.5*Math.Tan(angle*Math.PI/180)
            : Math.Min(b.Width*.12,b.Height*(full?.18:.46));
        return (new Point(middle+rise,b.Top),new Point(middle-rise,b.Bottom));
    }

    private Geometry? rightStrip;
    private void PaintMontage(DrawingContext dc,Rect b,bool full)
    {
        var (a,z)=Seam(b,full);
        double min=Math.Min(a.X,z.X),max=Math.Max(a.X,z.X);
        var left=new Rect(b.TopLeft,new Point(Math.Min(max,b.Right),b.Bottom));
        var right=new Rect(new Point(Math.Max(min,b.Left),b.Top),b.BottomRight);
        // At steep angles a seam end may extend past the box. Extend only the
        // clipping polygons so neither photo stretches or folds back on itself.
        double x0=Math.Min(b.Left,min),x1=Math.Max(b.Right,max);
        var rhs=Polygon(a,new Point(x1,b.Top),new Point(x1,b.Bottom),z);
        if(!full) rightStrip=rhs;
        dc.PushClip(new RectangleGeometry(b));
        dc.PushClip(rhs);
        dc.DrawRectangle(ScenicCrop(mainScene!,right,s.MainHorizon??s.SceneHorizon!.Value,s.MainFocus??.5,s.MainZoom),null,right);
        dc.Pop();
        dc.PushClip(Polygon(new Point(x0,b.Top),a,z,new Point(x0,b.Bottom)));
        dc.DrawRectangle(ScenicCrop(wallpaper!,left,s.SceneHorizon!.Value),null,left);
        dc.Pop();
        // Cover the join between the two clipped images with a double rule.
        double edge=full?2:1;
        dc.DrawLine(new Pen(Pearl,edge*2.3),a,z);
        dc.DrawLine(new Pen(accent,edge),a,z);
        var shift=new Vector(edge*3,0);
        dc.DrawLine(new Pen(Pearl,edge*.75),a+shift,z+shift);
        dc.Pop();
    }
}
