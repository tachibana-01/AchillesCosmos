using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using AchillesCosmos.Runtime;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace AchillesCosmos;

public partial class MainWindow : Window
{
    readonly string library, currentPath, pausedPath;
    private readonly Companion companion=new();
    private readonly Inspector inspector;
    private readonly Forms.NotifyIcon tray=new();
    private readonly Forms.ToolStripMenuItem trayToggle=new();
    private readonly List<Skin> builtins;
    private readonly List<Skin> past=[],future=[];
    private readonly Dictionary<string,Skin> drafts=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,Skin> fileOriginals=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,string> imports=new(StringComparer.OrdinalIgnoreCase);
    private readonly Skin initial;
    private Skin active,selected,work;
    private int tab,scale=1;
    private string lastField="";
    private long lastEdit;
    private bool updating;
    private readonly DispatcherTimer notice=new(){Interval=TimeSpan.FromSeconds(6)};
    private string DefaultStatus=>tab switch {
        1=>"拖动角色调整位置，滚轮缩放。可把图片拖到右侧的主图或副图位置。",
        2=>"在主题场景中拖动图片取景，滚轮缩放。拼接时可左右拖动分界线。",
        3=>"点击画布中的候选词查看底栏效果。真实候选行的字体和颜色由 Windows 控制。",
        _=>"拖动角色调整位置，滚轮缩放。可点击示例候选词，或拖入图片和皮肤包。"};

    public MainWindow():this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AchillesCosmos")) { Closing+=ProtectEdits; }
    internal MainWindow(string home,List<Skin>? catalog=null,LoginStartup? startup=null)
    {
        loginStartup=startup??new LoginStartup(Environment.ProcessPath!);
        library=Path.Combine(home,"Skins");
        currentPath=Path.Combine(home,"current.cosmos");
        pausedPath=Path.Combine(home,"paused");
        InitializeComponent();
        Width=Math.Min(Width,SystemParameters.WorkArea.Width-30);
        Height=Math.Min(Height,SystemParameters.WorkArea.Height-30);
        builtins=catalog??Originals.Create();
        inspector=new Inspector(Controls,Change,Notify,Refresh);
        notice.Tick+=(_,_)=>{notice.Stop(); Status.Text=DefaultStatus;};
        removalTimer.Tick+=(_,_)=>DismissRemoval();
        Status.Text=DefaultStatus;
        active=builtins[0];
        bool available=true;
        if(File.Exists(currentPath))
        {
            try
            {
                active=SkinStore.Read(currentPath);
                active=builtins.Find(p=>p==active)??active;
            }
            catch(Exception e) {available=false; Notify("上次应用的皮肤无法加载。"+e.Message);}
        }
        selected=initial=active;
        work=selected with {};
        ConnectWorkspace();
        companion.FollowingChanged+=following=>{
            followingIme=following;
            UpdateFeedback();
        };
        companion.PaintFailed+=()=>{Sync();Notify("绘制失败，皮肤已暂停。微软拼音仍可正常使用。");};
        TraySetup();
        if(available && !File.Exists(pausedPath))companion.Set(active);
        Shelf.ScrollChanged+=(_,_)=>ShowThumbnails();
        Loaded+=(_,_)=>ShowThumbnails();
        UpdateCards();
        Refresh();
        Sync();
        StageLabels();
        Closed+=(_,_)=>{
            closing=true;
            notice.Stop();
            removalTimer.Stop();
            tray.Visible=false;
            tray.ContextMenuStrip?.Dispose();
            tray.Icon?.Dispose();
            tray.Dispose();
            companion.Dispose();
        };
    }

    void Sync()
    {
        bool enabled=companion.Enabled;
        LiveLabel.Text=enabled?"已启用  ·  "+active.Name:"已暂停";
        StateDot.Fill=new SolidColorBrush(Artwork.ColorOf(enabled?"#1C9A75":"#9298A8"));
        Pill.Background=enabled?(Brush)FindResource("Blue"):Brushes.LightSlateGray;
        Knob.HorizontalAlignment=enabled?HorizontalAlignment.Right:HorizontalAlignment.Left;
        trayToggle.Text=enabled?"暂停皮肤":"启用皮肤";
        System.Windows.Automation.AutomationProperties.SetName(Toggle,trayToggle.Text);
        tray.Text="AchillesCosmos · "+(enabled?"已启用":"已暂停");
        trial=false;
        UpdateTrial();
        Describe();
    }

    void TraySetup()
    {
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("打开皮肤工坊",null,(_,_)=>Restore());
        trayToggle.Click+=(_,_)=>Switch();
        menu.Items.Add(trayToggle);
        trayStartup.Click+=(_,_)=>SetStartup(!trayStartup.Checked);
        menu.Items.Add(trayStartup);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Opening+=(_,_)=>SyncStartup();
        Activated+=(_,_)=>SyncStartup();
        SyncStartup();
        menu.Items.Add("退出并恢复原状",null,(_,_)=>{
            if(prompting)return;
            if(!IsVisible && PendingEdits().Any())Restore();
            Close();
        });
        tray.ContextMenuStrip=menu;
        tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!)??System.Drawing.SystemIcons.Application;
        tray.DoubleClick+=(_,_)=>Restore();
        tray.Visible=true;
    }
    public void Restore()
    {
        if(prompting || closing)return;
        Show();
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        Activate();
        CanvasView.Run();
    }
    private void TrayClicked(object sender,RoutedEventArgs e) { TryBox.Clear(); Hide(); }
    private void ToggleClicked(object sender,RoutedEventArgs e)=>Switch();
    void Switch()
    {
        bool enable=!companion.Enabled;
        companion.Set(enable?active:null);
        Sync();
        UpdateCards();
        try
        {
            if(enable)File.Delete(pausedPath);
            else File.WriteAllText(pausedPath,"paused");
            Notify(enable?"已恢复已应用的皮肤。":"已停用，候选窗恢复系统外观。");
        }
        catch(Exception e) { Notify("无法保存开关状态。"+e.Message); }
    }
    private void Apply(object sender,RoutedEventArgs e)
    {
        try
        {
            SkinStore.Write(currentPath,work);
            File.Delete(pausedPath);
            active=work with {};
            companion.Set(active);
            Sync();
            UpdateCards();
            Notify("已应用「"+work.Name+"」。现在可以在下方或其他应用里输入拼音。");
            TryBox.Focus();
        }
        catch(Exception ex) { Notify(ex.Message); }
    }
    private void Notify(string text)
    {
        Status.Text=text;
        notice.Stop();notice.Start();
    }
    void Remember()
    {
        past.Add(work);
        if(past.Count>40)past.RemoveAt(0);
        future.Clear();
    }
    void Change(string field,Action<Skin> update)
    {
        if(updating)return;
        var next=work with {};
        update(next);
        if(next==work)return;
        if(lastField!=field || (!CanvasView.IsMouseCaptured && Environment.TickCount64-lastEdit>650))
            Remember();
        lastField=field;lastEdit=Environment.TickCount64;
        work=next;
        RenderDraft();
    }
    void RenderDraft()
    {
        Describe();
        CompareBtn.IsEnabled=work!=selected;
        ResetBtn.IsEnabled=work!=selected;
        CanvasView.EditingScene=tab==2;
        CanvasView.Update(work);
        UpdateTrial();
        UndoBtn.IsEnabled=past.Count>0;
        RedoBtn.IsEnabled=future.Count>0;
    }
    void Refresh()
    {
        updating=true;
        SkinName.Text=work.Name;
        for(int i=0;i<Tabs.Children.Count;i++)
        {
            var btn=(Button)Tabs.Children[i];
            btn.Background=i==tab?Brushes.White:Brushes.Transparent;
            btn.Foreground=(Brush)FindResource(i==tab?"Blue":"Muted");
            btn.FontWeight=i==tab?FontWeights.SemiBold:FontWeights.Normal;
        }
        inspector.Show(tab,work);
        RenderDraft();
        lastField="";
        updating=false;
    }
    void History(List<Skin> source,List<Skin> dest)
    {
        if(source.Count==0)return;
        dest.Add(work);work=source[^1];source.RemoveAt(source.Count-1);Refresh();
    }
    private void Undo(object sender,RoutedEventArgs e)=>History(past,future);
    private void Redo(object sender,RoutedEventArgs e)=>History(future,past);
    private void Reset(object sender,RoutedEventArgs e)
    {
        if(work==selected)return;
        Remember();work=selected with {};Refresh();
    }
    private void Tab(object sender,RoutedEventArgs e)
    {
        tab=Tabs.Children.IndexOf((Button)sender);
        Refresh();Options.ScrollToTop();
        notice.Stop();Status.Text=DefaultStatus;
    }
    private void NameChanged(object sender,TextChangedEventArgs e)=>Change("名称",s=>s.Name=SkinName.Text);
    string DraftKey=>selectedFile??DesignKey(selected);
    string DesignKey(Skin item)=>blanks.TryGetValue(item,out var key)?key:"preset:"+builtins.IndexOf(item);
    void SelectSkin(Skin skin,string? file=null,bool savedCopy=false)
    {
        if(!savedCopy && ReferenceEquals(selected,skin) && selectedFile==file)return;
        if(savedCopy)blanks.Remove(selected);
        // Only inactive cards have drafts. Saving transfers the edits to the new file.
        if(!savedCopy && work!=selected)
        {
            drafts[DraftKey]=work;
            if(selectedFile!=null)fileOriginals[selectedFile]=selected;
        }
        selectedFile=file;
        selected=file!=null && fileOriginals.Remove(file,out var original)?original:skin;
        work=!savedCopy && drafts.Remove(DraftKey,out var pending) ? pending : selected with {};
        past.Clear();future.Clear();Refresh();UpdateCards();
        if(!savedCopy)Notify("正在预览「"+work.Name+"」。可在试打框中体验，点击“应用皮肤”后全局生效。");
    }

    // Saved packages are opened on demand. A large local library must not decode
    // hundreds of images at startup or keep every full-resolution asset alive.
    private string? selectedFile;
    void AddCard(Skin skin,bool chosen,string? title=null)
    {
        var gradient=new LinearGradientBrush(Artwork.ColorOf(skin.StartColor),Artwork.ColorOf(skin.EndColor),15);
        var bg=new Border{Background=gradient,Height=70,CornerRadius=new CornerRadius(8),ClipToBounds=true};
        var box=new Grid();
        box.SizeChanged+=(_,_)=>box.Clip=new RectangleGeometry(new Rect(box.RenderSize),8,8);
        var ink=new SolidColorBrush(Artwork.ColorOf(skin.TextColor));
        var accent=new SolidColorBrush(Artwork.ColorOf(skin.AccentColor));
        if(SkinStore.Decode(skin.Background) is {} art)
        {
            box.Children.Add(new Border{ Background=new ImageBrush(Artwork.Thumbnail(art)){Stretch=Stretch.UniformToFill} });
            var cardColor=Artwork.ColorOf(skin.StartColor);
            var tint=new LinearGradientBrush(cardColor,Colors.Transparent,0);
            tint.GradientStops.Add(new GradientStop(cardColor,.30));
            if(skin.SceneHorizon.HasValue && skin.CompanionImage.Length>0 && skin.CompanionSize>0)
            {
                // Paired cards have the name in the center, between the two faces.
                tint=new LinearGradientBrush(Colors.Transparent,Colors.Transparent,0);
                tint.GradientStops.Add(new GradientStop(cardColor with {A=208},.36));
                tint.GradientStops.Add(new GradientStop(cardColor with {A=208},.64));
            }
            box.Children.Add(new Border{ Background=tint });
        }
        bool paired=skin.CompanionImage.Length>0 && skin.CompanionSize>0;
        if(paired)
        {
            var partner=new Image{Source=Artwork.Thumbnail(SkinStore.Decode(skin.CompanionImage)),Width=54,Height=70,
                RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(skin.CompanionInverted?180:0),
                HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top};
            RenderOptions.SetBitmapScalingMode(partner,BitmapScalingMode.HighQuality);
            box.Children.Add(partner);
        }
        if(!string.IsNullOrEmpty(skin.Decoration))
        {
            var portrait=new Image{Source=Artwork.Thumbnail(SkinStore.Decode(skin.Decoration)),Width=paired?55:73,Height=70,Margin=new Thickness(0,0,paired?0:3,0),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom};
            RenderOptions.SetBitmapScalingMode(portrait,BitmapScalingMode.HighQuality);
            box.Children.Add(portrait);
        }
        else
            box.Children.Add(new TextBlock{Text=skin.Pattern switch{"Grid"=>"▦","Waves"=>"❀",_=>"◒"},FontSize=34,Foreground=accent,Margin=new Thickness(0,0,15,0),HorizontalAlignment=HorizontalAlignment.Right});
        box.Children.Add(new TextBlock{Text=string.IsNullOrWhiteSpace(title)?skin.Name:title,Foreground=ink,TextWrapping=TextWrapping.Wrap,MaxHeight=46,
            FontSize=paired?13:skin.Pattern=="Promenade"?15:17,FontWeight=FontWeights.SemiBold,
            TextAlignment=paired?TextAlignment.Center:TextAlignment.Left,
            Margin=paired?new Thickness(51,0,51,0):new Thickness(10,0,75,0),
            VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis});
        bool pending=!chosen && drafts.ContainsKey(DesignKey(skin));
        if(pending)
        {
            box.Children.Add(new Border{Background=Brushes.PapayaWhip,CornerRadius=new CornerRadius(4),
                HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,
                Margin=new Thickness(3),Padding=new Thickness(4,1,4,1),
                Child=new TextBlock{Text="草稿",Foreground=Brushes.SaddleBrown,FontSize=11}});
        }
        if(skin==active && companion.Enabled)
        {
            box.Children.Add(new Border{
                Width=16,Height=16,CornerRadius=new CornerRadius(8),Background=new SolidColorBrush(Artwork.ColorOf("#117B63")),
                HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(3),
                Child=new TextBlock{Text="\uE73E",Foreground=Brushes.White,FontFamily=new FontFamily("Segoe Fluent Icons"),FontSize=10,HorizontalAlignment=HorizontalAlignment.Center}});
        }
        bg.Child=box;
        var button=new Button{Style=(Style)FindResource("Side"),Background=Brushes.Transparent,Padding=new Thickness(3),BorderThickness=new Thickness(2),BorderBrush=chosen?Brushes.LightSteelBlue:Brushes.Transparent,
            Margin=new Thickness(0,0,0,5),HorizontalContentAlignment=HorizontalAlignment.Stretch,Content=bg,ToolTip=skin.Name};
        System.Windows.Automation.AutomationProperties.SetName(button,skin.Name);
        button.Click+=(_,_)=>SelectSkin(skin);
        Cards.Children.Add(button);
    }
    void LoadFile(string file,bool local)
    {
        try
        {
            file=Path.GetFullPath(file);
            if(!local && (Favorites.InFolder(file,library) || Favorites.InFolder(file,Favorites.Archive(library))))
            {
                local=true;
                showingRemoved=Favorites.InFolder(file,Favorites.Archive(library));
                Search.Clear();
                UpdateCards();
                Shelf.ScrollToTop();
            }
            if(string.Equals(file,selectedFile,StringComparison.OrdinalIgnoreCase))return;
            var data=fileOriginals.TryGetValue(file,out var cached)?cached:SkinStore.Read(file);
            if(!local){showingRemoved=false;imports[file]=data.Name;Search.Clear();Shelf.ScrollToTop();}
            SelectSkin(data,file);
        }
        catch(Exception e){Notify(e.Message);}
    }
    private static string SafeName(string name)
    {
        var cleaned=new string(name.Where(c=>!Path.GetInvalidFileNameChars().Contains(c)).ToArray()).Trim().TrimEnd('.');
        return cleaned.Length>0 ? cleaned : "Cosmos";
    }
    private void Save(object sender,RoutedEventArgs e)
    {
        try
        {
            if(work==selected && IsRemoved(selectedFile))
            {
                MoveFavorite(selectedFile!,true);
                return;
            }
            var (file,added)=SaveToLibrary(work);
            showingRemoved=false;
            Search.Clear();
            bool otherDraft=drafts.ContainsKey(file);
            if(otherDraft || (string.Equals(file,selectedFile,StringComparison.OrdinalIgnoreCase) && work==selected))
                UpdateCards();
            else SelectSkin(work with {},file,savedCopy:true);
            RevealFavorite(file);
            Notify(added?"已保存到「我的收藏」。":otherDraft?"相同设计已收藏，原有草稿仍可继续编辑。":"相同设计已收藏，无需重复保存。");
        }
        catch(Exception ex){Notify(ex.Message);}
    }
    private void Export(object sender,RoutedEventArgs e)
    {
        var dialog=new SaveFileDialog{Title="导出独立皮肤包",Filter="AchillesCosmos 皮肤|*.cosmos",FileName=SafeName(work.Name)+".cosmos"};
        if(dialog.ShowDialog(this)!=true)return;
        try
        {
            SkinStore.Write(dialog.FileName,work);
            Notify("已导出皮肤包。包含原图和署名，分享前请核对授权及照片位置等元数据。");
        }
        catch(Exception ex){Notify(ex.Message);}
    }
    private void Import(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog{Title="导入皮肤",Filter="AchillesCosmos 皮肤|*.cosmos"};
        if(dialog.ShowDialog(this)==true)LoadFile(dialog.FileName,false);
    }
    private void Launch(string path)
    {
        try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
        catch(Exception e){Notify(e.Message);}
    }
    private void OpenLibrary(object sender,RoutedEventArgs e)
    {
        refreshOnReturn=true;
        Launch(showingRemoved?Favorites.Archive(library):library);
    }
    private void SystemTheme(object sender,RoutedEventArgs e)=>Launch("ms-settings:personalization-textinput");
    private void StageLabels()
    {
        BackBtn.Content=Backdrops[CanvasView.Backdrop]+"  ▾";
        ScaleBtn.Content=Scales[scale]+"  ▾";
        CanvasView.Magnify=new[]{.8,1,1.15}[scale];
        SampleBtn.Content=Samples[CanvasView.Sample]+"  ▾";
        ModeBtn.Content=CanvasView.Dark?"深色候选":"浅色候选";
        Selection.Text=$"{CanvasView.Index+1} / {Stage.Samples[CanvasView.Sample].Length}";
        Play.Content=CanvasView.Playing?"\uE769":"\uE768";
        Play.ToolTip=CanvasView.Playing?"暂停画布动效":"播放画布动效";
        CanvasView.Run();
    }
    private void Motion(object sender,RoutedEventArgs e){CanvasView.Playing=!CanvasView.Playing;StageLabels();}
    private void Mode(object sender,RoutedEventArgs e){CanvasView.Dark=!CanvasView.Dark;StageLabels();}
    private void Next(object sender,RoutedEventArgs e){CanvasView.Index=(CanvasView.Index+1)%Stage.Samples[CanvasView.Sample].Length;StageLabels();}
    private void Prev(object sender,RoutedEventArgs e){int n=Stage.Samples[CanvasView.Sample].Length; CanvasView.Index=(CanvasView.Index+n-1)%n;StageLabels();}
}
