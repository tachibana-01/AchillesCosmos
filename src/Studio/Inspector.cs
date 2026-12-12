using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace AchillesCosmos;

internal sealed class Inspector(StackPanel controls,Action<string,Action<Skin>> edit,Action<string> message,Action? refresh=null)
{
    private Skin skin=new();
    private int page,generation;
    private bool syncing;
    private readonly System.Collections.Generic.List<(DockPanel Row,Action<string> Place)> imageSlots=[];
    private Expander? primary,secondary;
    private StackPanel? section;
    private StackPanel Target=>section??controls;
    private static readonly Lazy<string[]> FontsList=new(()=>Fonts.SystemFontFamilies.Select(f=>f.Source)
        .Where(n=>n.IndexOfAny([':', '/', '\\', '#', '%', ',', '?', ';'])<0)
        .OrderBy(n=>n).ToArray());

    public void Show(int tab,Skin current)
    {
        generation++;
        imageSlots.Clear();
        page=tab;
        primary=secondary=null;
        skin=current;
        controls.Children.Clear();
        if(tab==0)
        {
            Title("渐变与高光");
            var row=new UniformGrid {Columns=3};
            controls.Children.Add(row);
            Swatch(row,"起色",skin.StartColor,(s,c)=>s.StartColor=c);
            Swatch(row,"终色",skin.EndColor,(s,c)=>s.EndColor=c);
            Swatch(row,"强调",skin.AccentColor,(s,c)=>s.AccentColor=c);
            var extract=Tool("从图片提取配色",()=>
            {
                var previous=skin;
                Batch("提取配色",Palette.FromImage);
                if(skin==previous)message("配色未改变，图片可能全透明或已使用提取色。");
            });
            extract.IsEnabled=skin.Decoration.Length+skin.Background.Length+skin.CompanionImage.Length>0;
            extract.ToolTip="依次尝试主角色、背景和第二角色，并调整文字颜色";
            Title("纹理与装饰");
            Segment([
                [("矩阵","Terminal"),("夜城","Neon"),("群星","Cosmos")],
                [("夜行","NightRail"),("林荫","Promenade")],
                [("雪峰","Peaks"),("花野","Meadow"),("星环","Nova")],
                [("银鳞","Scale"),("烫金","Folio"),("星轨","Prism")],
                [("星尘","Stars"),("水纹","Waves"),("网格","Grid"),("无","None")]
            ],skin.Pattern,(s,v)=>s.Pattern=v);
            Slide("纹理浓度",skin.Detail*100,0,100,(s,v)=>s.Detail=v/100,1,"%");
            Check("主题挂饰",skin.Ornament,(s,b)=>s.Ornament=b);
            Title("边框与底栏");
            Slide("圆角",skin.Radius,0,32,(s,v)=>s.Radius=v);
            Slide("边距",skin.Padding,1,16,(s,v)=>s.Padding=v);
            Slide("底栏高度",skin.Ribbon,0,60,(s,v)=>s.Ribbon=v);
            Slide("不透明度",skin.Opacity*100,15,100,(s,v)=>s.Opacity=v/100,1,"%");
            Slide("动效速度",skin.Speed,0,3,(s,v)=>s.Speed=v,.1,"×");
            Check("随选词移动的高亮线",skin.Marker,(s,b)=>s.Marker=b);
        }
        else if(tab==1)
        {
            primary=Character("角色装饰");
            ImageControls("装饰",skin.Decoration,(s,image)=>s.Decoration=image);
            Segment([[("靠左","Left"),("靠右","Right")]],skin.Side,(s,v)=>s.Side=v);
            Slide("大小",skin.ArtSize,0,180,(s,v)=>s.ArtSize=v);
            Slide("水平偏移",skin.ArtX,-200,200,(s,v)=>s.ArtX=v);
            Slide("垂直偏移",skin.ArtY,-100,100,(s,v)=>s.ArtY=v);
            Slide("旋转",skin.Rotation,-180,180,(s,v)=>s.Rotation=v,1,"°");
            Slide("主图透明度",skin.ArtOpacity*100,0,100,(s,v)=>s.ArtOpacity=v/100,1,"%").ToolTip="100% 完全显示，0% 隐藏";
            Check("水平翻转",skin.Flip,(s,b)=>s.Flip=b);
            secondary=Character("第二角色");
            ImageControls("第二角色",skin.CompanionImage,(s,image)=>s.CompanionImage=image);
            Slide("副图大小",skin.CompanionSize,0,180,(s,v)=>s.CompanionSize=v);
            Slide("副图水平偏移",skin.CompanionX,-200,200,(s,v)=>s.CompanionX=v);
            Slide("副图垂直偏移",skin.CompanionY,-100,100,(s,v)=>s.CompanionY=v);
            Slide("副图透明度",skin.CompanionOpacity*100,0,100,(s,v)=>s.CompanionOpacity=v/100,1,"%").ToolTip="100% 完全显示，0% 隐藏";
            Check("翻转副图",skin.CompanionFlip,(s,b)=>s.CompanionFlip=b);
            Check("倒置副图",skin.CompanionInverted,(s,b)=>s.CompanionInverted=b);
            Note("副图默认在主图对侧，空间不足时隐藏。");
            section=null;
            if(skin.Credit.Length>0) {Title("素材来源"); Note(skin.Credit);}
        }
        else if(tab==2)BackgroundControls();
        else
        {
            Title("选中词与题字");
            Check("在底栏显示当前选中词",skin.ShowWord,(s,b)=>s.ShowWord=b);
            Note("关闭后仅读取位置和选中状态。");
            var caption=new TextBox{MaxLength=40,Text=skin.Caption,ToolTip="自定义题字，留空隐藏",Margin=new Thickness(0,4,0,6)};
            caption.TextChanged+=(_,_)=>Change("题字",s=>s.Caption=caption.Text);
            controls.Children.Add(caption);
            Title("底栏字体");
            var font=new ComboBox{ItemsSource=FontsList.Value,SelectedItem=skin.FontFamily,Padding=new Thickness(8,6,8,6),
                MaxDropDownHeight=260,IsTextSearchEnabled=true,ToolTip="使用本机已安装的字体",Margin=new Thickness(0,0,0,7)};
            font.SelectionChanged+=(_,_)=>{if(font.SelectedItem is string name)Change("字体",s=>s.FontFamily=name);};
            controls.Children.Add(font);
            Slide("字号",skin.FontSize,10,30,(s,v)=>s.FontSize=v);
            Check("加粗",skin.Bold,(s,b)=>s.Bold=b);
            var colors=new UniformGrid{Columns=2,Margin=new Thickness(0,8,0,0)};
            var ratio=new Label{Padding=new Thickness(0),Margin=new Thickness(0,8,0,2)};
            AutomationProperties.SetName(ratio,"选中词对比度");
            void UpdateRatio()
            {
                double? value=Palette.Contrast(skin);
                ratio.Content=value.HasValue ? $"估算对比度   {value:0.0} ∶ 1"+(value<4.5 ? "   偏低" : "") : "背景透出，需在画布上确认";
                ratio.Foreground=value<4.5 ? new SolidColorBrush(Artwork.ColorOf("#A04B22")) : (Brush)controls.FindResource("Muted");
            }
            Swatch(colors,"文字",skin.TextColor,(s,c)=>s.TextColor=c,UpdateRatio);
            Swatch(colors,"强调",skin.AccentColor,(s,c)=>s.AccentColor=c);
            controls.Children.Add(colors);
            controls.Children.Add(ratio);
            UpdateRatio();
            Tool("优化文字颜色",()=>Batch("优化文字颜色",s=>s.TextColor=Palette.ReadableInk(s))).ToolTip="根据词牌和渐变底色选择深色或浅色文字";
            Note(Artwork.ShowsWord(skin with {ShowWord=true}) ? "仅调整底栏文字，原生候选行由 Windows 控制。" : "底栏高度不足，请在外观中调高底栏。");
        }
    }
    void Change(string field,Action<Skin> change)
    {
        if(!syncing)edit(field,s=>{change(s);skin=s;});
    }
    void Batch(string label,Action<Skin> change)
    {
        Change(label,change);
        if(refresh!=null)refresh();else Show(page,skin);
    }
    Button Tool(string text,Action action)
    {
        var button=new Button{Content=text,Style=(Style)controls.FindResource("Quiet"),Margin=new Thickness(0,6,0,4)};
        button.Click+=(_,_)=>action();
        Target.Children.Add(button);
        return button;
    }
    Expander Character(string title)
    {
        section=new StackPanel{Margin=new Thickness(0,8,0,0)};
        var group=new Expander{IsExpanded=true,Content=section,Margin=new Thickness(0,8,0,4),HorizontalContentAlignment=HorizontalAlignment.Stretch,
            Header=new TextBlock{Text=title,FontWeight=FontWeights.SemiBold,Margin=new Thickness(3,0,0,0)}};
        controls.Children.Add(group);
        return group;
    }
    public void RevealCharacter(bool secondary)
    {
        var group=secondary?this.secondary:primary;
        if(group==null)return;
        group.IsExpanded=true;
        controls.Dispatcher.InvokeAsync(()=>
        {
            if(!controls.Children.Contains(group))return;
            for(DependencyObject? p=controls;p!=null;p=VisualTreeHelper.GetParent(p))
                if(p is ScrollViewer viewer)
                {
                    viewer.ScrollToVerticalOffset(group.TranslatePoint(new Point(),controls).Y-6);
                    break;
                }
        },DispatcherPriority.Loaded);
    }
    void Title(string text) => Target.Children.Add(new TextBlock{Text=text,FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,11,0,9)});
    void Note(string text) => Target.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Style=(Style)controls.FindResource("Note"),LineHeight=19,Margin=new Thickness(0,6,0,9)});
    void Check(string label,bool check,Action<Skin,bool> change)
    {
        var box=new CheckBox{Content=label,IsChecked=check,Margin=new Thickness(0,8,0,5)};
        box.Click+=(_,_)=>Change(label,s=>change(s,box.IsChecked==true));
        Target.Children.Add(box);
    }
    Slider Slide(string label,double current,double min,double max,Action<Skin,double> change,
        double step=1,string unit="",Func<bool>? automatic=null)
    {
        var row=new DockPanel { Height=34 };
        var caption=new TextBlock{Text=label,Width=78,FontSize=12};
        var suffix=new TextBlock{Text=unit,Width=14,TextAlignment=TextAlignment.Right,FontSize=12,
            Foreground=(Brush)controls.FindResource("Muted")};
        DockPanel.SetDock(suffix,Dock.Right);
        row.Children.Add(suffix);
        var read=new TextBox{Width=46,Height=26,TextAlignment=TextAlignment.Center,Padding=new Thickness(1),
            FontSize=12,Margin=new Thickness(6,0,0,0),MaxLength=12,ToolTip=$"{min} – {max}{unit}　回车确认，Esc 还原"};
        InputMethod.SetIsInputMethodEnabled(read,false);
        AutomationProperties.SetName(read,label+"数值");
        DockPanel.SetDock(read,Dock.Right);
        row.Children.Add(read);
        row.Children.Add(caption);
        var slider=new Slider{Minimum=min,Maximum=max,TickFrequency=step,SmallChange=step,LargeChange=step*5,IsSnapToTickEnabled=true,Value=current,VerticalAlignment=VerticalAlignment.Center};
        AutomationProperties.SetName(slider,label);
        int owner=generation;
        string Display()=>automatic?.Invoke()==true?"自动":slider.Value.ToString("0.##",CultureInfo.InvariantCulture);
        void Save()=>Change(label,s=>change(s,Math.Round(slider.Value,2)));
        void Commit()
        {
            if(owner!=generation || !slider.IsEnabled || read.Text==Display())return;
            string number=read.Text.Trim().Replace(',','.');
            if(double.TryParse(number,NumberStyles.Float,CultureInfo.InvariantCulture,out var value) && double.IsFinite(value))
            {
                value=Math.Clamp(Math.Round(Math.Clamp(value,min,max)/step,MidpointRounding.AwayFromZero)*step,min,max);
                if(value==slider.Value && automatic?.Invoke()==true)Save();
                else slider.Value=value;
            }
            else message($"请输入 {min} 至 {max} 之间的数字。");
            read.Text=Display();
        }
        read.Text=Display();
        read.PreviewMouseLeftButtonDown+=(_,e)=>{if(!read.IsKeyboardFocused){read.Focus();e.Handled=true;}};
        read.GotKeyboardFocus+=(_,_)=>read.SelectAll();
        read.LostKeyboardFocus+=(_,_)=>Commit();
        read.PreviewKeyDown+=(_,e)=>
        {
            if(e.Key==Key.Enter)Commit();
            else if(e.Key==Key.Escape)read.Text=Display();
            else return;
            read.SelectAll();
            e.Handled=true;
        };
        slider.IsEnabledChanged+=(_,_)=>
        {
            read.IsEnabled=slider.IsEnabled;
            caption.Opacity=suffix.Opacity=read.Opacity=slider.IsEnabled ? 1 : .46;
        };
        slider.ValueChanged+=(_,_)=>
        {
            if(slider.IsEnabled)Save();
            read.Text=Display();
        };
        row.Children.Add(slider);
        Target.Children.Add(row);
        return slider;
    }
    void Segment((string Label,string Value)[][] rows,string current,Action<Skin,string> set)
    {
        var choices=new System.Collections.Generic.List<Button>();
        void Select(string v)
        {
            foreach(Button b in choices)
            {
                bool active=(string)b.Tag==v;
                b.Background=active?new SolidColorBrush(Artwork.ColorOf("#EDEEFF")):Brushes.White;
                b.Foreground=(Brush)controls.FindResource(active?"Blue":"Ink");
                b.BorderBrush=(Brush)controls.FindResource(active?"Blue":"Line");
            }
        }
        foreach(var options in rows)
        {
            var row=new UniformGrid{Columns=options.Length,Margin=new Thickness(-2,0,-2,6)};
            Target.Children.Add(row);
            foreach(var (label,value) in options)
            {
                var b=new Button{Content=label,Tag=value,Margin=new Thickness(2,0,2,0),Padding=new Thickness(2,6,2,6)};
                b.Click+=(_,_)=>{ Select(value); Change("位置或纹理",s=>set(s,value)); };
                row.Children.Add(b);
                choices.Add(b);
            }
        }
        Select(current);
    }
    void Swatch(Panel row,string label,string value,Action<Skin,string> set,Action? changed=null)
    {
        var column=new StackPanel{Margin=new Thickness(0,0,6,0)};
        var btn=new Button{Height=30,ToolTip=label+" · 选择颜色",Background=new SolidColorBrush(Artwork.ColorOf(value))};
        var hex=new TextBox{Text=value,MaxLength=7,Padding=new Thickness(1,3,1,3),FontFamily=new FontFamily("Consolas"),FontSize=12,
            BorderBrush=Brushes.Transparent,Background=Brushes.Transparent,HorizontalContentAlignment=HorizontalAlignment.Center};
        AutomationProperties.SetName(hex,label+"色值");
        InputMethod.SetIsInputMethodEnabled(hex,false);
        hex.TextChanged+=(_,_)=>{
            var text=hex.Text.Trim().ToUpperInvariant();
            if(text==value || text.Length!=7 || text[0]!='#' || text.Skip(1).Any(c=>!Uri.IsHexDigit(c)))return;
            value=text;
            btn.Background=new SolidColorBrush(Artwork.ColorOf(text));
            Change(label,s=>set(s,text));
            changed?.Invoke();
        };
        void FinishColor()
        {
            string digits=hex.Text.Trim().TrimStart('#');
            if(digits.Length is 3 or 6 && digits.All(Uri.IsHexDigit))
            {
                if(digits.Length==3)digits=string.Concat(digits.Select(c=>new string(c,2)));
                hex.Text="#"+digits.ToUpperInvariant();
            }
            else if(hex.Text!=value)message("请输入三位或六位十六进制色值，如 #8CF 或 #88CCFF。");
            hex.Text=value;
        }
        hex.ToolTip="输入 #RRGGBB、RRGGBB 或 RGB，回车确认";
        hex.LostKeyboardFocus+=(_,_)=>FinishColor();
        hex.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Enter){FinishColor();hex.SelectAll();e.Handled=true;}};
        btn.Click+=(_,_)=>
        {
            using var dialog=new Forms.ColorDialog{FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(value)};
            if(dialog.ShowDialog()==Forms.DialogResult.OK)hex.Text=$"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
        };
        column.Children.Add(btn);
        column.Children.Add(hex);
        row.Children.Add(column);
    }
    void BackgroundControls()
    {
        static void StopJoining(Skin s)
        {
            s.SplitScene=false;
            s.MainHorizon=null;
        }
        bool cut=Artwork.IsCut(skin.Pattern);
        bool walk=skin.Pattern=="Promenade";
        Action? updateImages=null;
        Title("背景图片");
        ImageControls("背景",skin.Background,(s,image)=>
        {
            if(cut && s.Background.Length==0 && image.Length>0)s.SceneHorizon??=.5;
            s.Background=image;
            if(image.Length==0){s.SceneHorizon=null;StopJoining(s);}
        },()=>updateImages?.Invoke());
        var opacity=Slide("图片浓度",skin.BackgroundOpacity*100,0,100,(s,v)=>s.BackgroundOpacity=v/100,1,"%");
        if(!cut)Note("在外观中选择矩阵、夜城、群星、夜行、林荫、雪峰、花野或星环，即可取景和拼接。");
        var scene=new CheckBox{Content="在底栏展示背景场景",Margin=new Thickness(0,8,0,5)};
        controls.Children.Add(scene);
        var height=Slide("取景高度",50,0,100,(s,v)=>s.SceneHorizon=v/100,1,"%");
        var focus=Slide("水平取景",50,0,100,(s,v)=>s.SceneFocus=v/100,.5,"%");
        var zoom=Slide("取景缩放",skin.SceneZoom,1,3,(s,v)=>s.SceneZoom=v,.01,"×");
        Title("底栏专用图（可选）");
        ImageControls("底栏专用图",skin.RibbonBackground,(s,image)=>
        {
            s.RibbonBackground=image;
            if(image.Length==0)StopJoining(s);
        },()=>updateImages?.Invoke());
        var split=new CheckBox{Content="与主背景拼接",Margin=new Thickness(0,8,0,5)};
        controls.Children.Add(split);
        var position=Slide("拼接位置",(skin.SceneSplit??(walk?.57:.5))*100,20,80,(s,v)=>s.SceneSplit=v/100,
            1,"%",()=>skin.SceneSplit==null && walk);
        var angle=Slide("拼接角度",skin.SceneAngle??43,-45,45,(s,v)=>s.SceneAngle=v,1,"°",()=>skin.SceneAngle==null);
        var main=Slide("主图取景高度",50,0,100,(s,v)=>s.MainHorizon=v/100,1,"%");
        var mainFocus=Slide("主图水平取景",(skin.MainFocus??.5)*100,0,100,(s,v)=>s.MainFocus=v/100,1,"%");
        var mainZoom=Slide("主图缩放",skin.MainZoom,1,3,(s,v)=>s.MainZoom=v,.01,"×");
        var reset=Tool("还原取景",()=>Batch("还原取景",s=>
        {
            s.SceneHorizon=.5;
            s.MainHorizon=s.SceneFocus=s.MainFocus=s.SceneSplit=s.SceneAngle=null;
            s.MainZoom=s.SceneZoom=1;
        }));
        reset.ToolTip="回到中央，恢复原倍率和自动拼接，保留两张图片";
        if(cut)Note("未添加专用图时，底栏使用主背景。拼接后可在画布上拖动分界线。");

        // Changing a linked control must not create extra edits or materialize
        // the automatic crop values in packages opened from older versions.
        void Sync()
        {
            syncing=true;
            try
            {
                bool hasMain=skin.Background.Length>0;
                bool active=cut && hasMain && skin.SceneHorizon.HasValue;
                bool pair=active && skin.RibbonBackground.Length>0;
                bool joined=pair && skin.SplitScene;
                opacity.IsEnabled=hasMain;
                scene.IsEnabled=cut && hasMain;
                scene.IsChecked=active;
                height.IsEnabled=focus.IsEnabled=zoom.IsEnabled=active;
                height.Value=active ? skin.SceneHorizon!.Value*100 : 50;
                focus.Value=(skin.SceneFocus??(joined && walk?.425:.5))*100;
                split.IsEnabled=pair;
                split.IsChecked=joined;
                position.IsEnabled=angle.IsEnabled=joined;
                // Without a join the poster shows the main image independently.
                main.IsEnabled=mainFocus.IsEnabled=mainZoom.IsEnabled=pair;
                main.Value=pair && skin.MainHorizon.HasValue ? skin.MainHorizon.Value*100 : joined ? height.Value : 50;
                reset.IsEnabled=active;
            }
            finally { syncing=false; }
        }
        updateImages=Sync;
        Sync();
        height.ValueChanged+=(_,_)=>{if(!syncing && skin.MainHorizon==null)Sync();};
        scene.Click+=(_,_)=>
        {
            Change("背景场景",s=>
            {
                s.SceneHorizon=scene.IsChecked==true ? .5 : null;
                if(!s.SceneHorizon.HasValue)StopJoining(s);
            });
            Sync();
        };
        split.Click+=(_,_)=>
        {
            Change("与主背景拼接",s=>
            {
                if(split.IsChecked==true)s.SplitScene=true;
                else StopJoining(s);
            });
            Sync();
        };
    }
    internal bool DropImage(DragEventArgs e,string path)
    {
        foreach(var (row,place) in imageSlots)
        {
            if(!row.IsVisible || !new Rect(row.RenderSize).Contains(e.GetPosition(row)))continue;
            place(SkinStore.LoadImage(path));
            return true;
        }
        return false;
    }
    void ImageControls(string layer,string current,Action<Skin,string> set,Action? imageChanged=null)
    {
        var row=new DockPanel {Margin=new Thickness(0,0,0,7)};
        var preview=new Border{Width=36,Height=36,Margin=new Thickness(0,0,7,0),Padding=new Thickness(2),
            Background=(Brush)controls.FindResource("Soft"),CornerRadius=new CornerRadius(6),ToolTip=layer};
        row.Children.Add(preview);
        var pick=new Button{Padding=new Thickness(5,5,5,5)};
        var remove=new Button{Content="移除",Margin=new Thickness(5,0,0,0),Padding=new Thickness(10,5,10,5)};
        void Refresh(string asset)
        {
            var source=Artwork.Thumbnail(SkinStore.Decode(asset));
            preview.Child=source==null ? new TextBlock{Text="+",FontSize=18,HorizontalAlignment=HorizontalAlignment.Center,
                Foreground=(Brush)controls.FindResource("Muted")} : new Image{Source=source,Stretch=Stretch.Uniform};
            remove.IsEnabled=asset.Length>0;
            pick.Content=remove.IsEnabled?"更换图片…":"添加 PNG / JPG…";
            pick.ToolTip=(remove.IsEnabled?"更换":"添加")+layer+(layer.EndsWith("图",StringComparison.Ordinal)?"":"图片");
            remove.ToolTip="移除"+layer;
        }
        Refresh(current);
        void Put(string asset)
        {
            Change(layer,s=>set(s,asset));
            Refresh(asset);
            imageChanged?.Invoke();
        }
        imageSlots.Add((row,Put));
        pick.Click+=(_,_)=>
        {
            var file=new OpenFileDialog{Filter="图片|*.png;*.jpg;*.jpeg"};
            if(file.ShowDialog(Window.GetWindow(controls))!=true)return;
            try {Put(SkinStore.LoadImage(file.FileName));}
            catch(Exception ex){message(ex.Message);}
        };
        remove.Click+=(_,_)=>Put("");
        DockPanel.SetDock(remove,Dock.Right);
        row.Children.Add(remove);
        row.Children.Add(pick);
        Target.Children.Add(row);
    }
}
