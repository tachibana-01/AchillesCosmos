using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace AchillesCosmos;

public partial class MainWindow
{
    private readonly Dictionary<Skin,string> blanks=new(ReferenceEqualityComparer.Instance);
    private int sequence;
    private bool trial,followingIme,closing,prompting;
    private Skin? trying;
    private static readonly string[] Backdrops=["主题场景","浅色背景","深色背景"];
    private static readonly string[] Scales=["80%","适应","115%"];
    private static readonly string[] Samples=["标准词组","短词","长句"];

    void ConnectWorkspace()
    {
        // IsPressed tracks pointer capture loss, Space, focus and button release.
        var pressed=DependencyPropertyDescriptor.FromProperty(ButtonBase.IsPressedProperty,typeof(Button));
        void Compare(object? sender,EventArgs e)
        {
            bool held=CompareBtn.IsPressed && work!=selected;
            CanvasView.EditingScene=!held && tab==2;
            CanvasView.Update(held?selected:work);
            Describe();
            if(held)DraftLabel.Text="原稿";
        }
        pressed.AddValueChanged(CompareBtn,Compare);
        Closed+=(_,_)=>pressed.RemoveValueChanged(CompareBtn,Compare);
        CanvasView.Edit+=(field,action)=>{
            Change(field,action);
            if(field.StartsWith("缩放",StringComparison.Ordinal) && tab is 1 or 2)
                inspector.Show(tab,work);
        };
        CanvasView.IndexChanged+=StageLabels;
        CanvasView.Released+=()=>{lastField="";inspector.Show(tab,work);};
        CanvasView.PickCharacter+=secondary=>{
            if(tab!=1){tab=1;Refresh();}
            Dispatcher.BeginInvoke(()=>{if(tab==1 && !closing)inspector.RevealCharacter(secondary);});
        };
        StateChanged+=(_,_)=>UpdateTrial();
        Activated+=(_,_)=>{
            if(refreshOnReturn){refreshOnReturn=false;UpdateCards();}
            UpdateTrial();
        };
        Deactivated+=(_,_)=>UpdateTrial();
        IsVisibleChanged+=(_,_)=>UpdateTrial();
        TryBox.IsKeyboardFocusWithinChanged+=(_,_)=>UpdateTrial();
        ((Grid)Content).SizeChanged+=(_,e)=>{
            bool small=e.NewSize.Width<1120;
            LiveLabel.MaxWidth=small?125:196;
            ShelfWidth.Width=new GridLength(small?214:236);
            PanelWidth.Width=new GridLength(small?292:326);
            PreviewName.MaxWidth=Math.Clamp(e.NewSize.Width-ShelfWidth.Width.Value-PanelWidth.Width.Value-333,60,285);
            PreviewName.FontSize=small?16:19;
        };
    }

    void Describe()
    {
        DescribeFavorite();
        bool applied=work==active,dirty=work!=selected && !applied;
        PreviewName.Text=string.IsNullOrWhiteSpace(work.Name)?"未命名皮肤":work.Name;
        PreviewName.ToolTip=PreviewName.Text;
        DraftLabel.Text=applied?(companion.Enabled?"已应用":"已暂停"):dirty?"未保存":"预览中";
        Badge.Background=dirty?Brushes.PapayaWhip:(Brush)FindResource("Soft");
        DraftLabel.Foreground=dirty?Brushes.SaddleBrown:(Brush)FindResource("Blue");
    }
    void UpdateTrial()
    {
        if(closing)return;
        bool shouldTry=companion.Enabled && TryBox.IsKeyboardFocusWithin && IsActive && IsVisible &&
            WindowState!=WindowState.Minimized && work!=active;
        if(shouldTry!=trial || (shouldTry && trying!=work))
        {
            trial=shouldTry;
            trying=trial?work:null;
            if(trial)companion.Set(work,new WindowInteropHelper(this).Handle);
            else if(companion.Enabled)companion.Set(active);
        }
        else if(!trial)trying=null;
        UpdateFeedback();
    }
    void UpdateFeedback()
    {
        bool stop=!IsActive || !IsVisible || WindowState==WindowState.Minimized || followingIme;
        if(CanvasView.Suspended!=stop){CanvasView.Suspended=stop;CanvasView.Run();}
        TestStatus.Text=!companion.Enabled?"已暂停，启用后可试用":trial?
            (followingIme?"正在试用草稿  ·  仅此框":"仅在此框试用草稿"):
            followingIme?"正在跟随微软拼音":work!=active?"可试用当前设计  ·  仅此框":"输入内容不保存";
    }
    void ClearTrial(object sender,RoutedEventArgs e){TryBox.Clear();TryBox.Focus();}
    void NewSkin(object sender,RoutedEventArgs e)
    {
        showingRemoved=false;
        Search.Clear();
        var blank=blanks.Keys.FirstOrDefault(s=>!drafts.ContainsKey(DesignKey(s)) &&
            (!ReferenceEquals(s,selected)||work==selected));
        if(blank==null)
        {
            sequence++;
            blank=new Skin{Name=sequence==1?"未命名皮肤":"未命名皮肤 "+sequence,Pattern="Nova",ArtSize=110};
            blanks.Add(blank,"new:"+sequence);
        }
        SelectSkin(blank);
        Shelf.ScrollToTop();
        SkinName.Focus();SkinName.SelectAll();
        Notify("从空白皮肤开始。把角色图片拖到画布，或在场景面板添加背景。");
    }
    void Shortcut(object sender,KeyEventArgs e)
    {
        if(Keyboard.Modifiers!=ModifierKeys.Control || TryBox.IsKeyboardFocusWithin || e.IsRepeat)return;
        bool typing=Keyboard.FocusedElement is TextBoxBase;
        if(Controls.IsKeyboardFocusWithin && e.Key is Key.S or Key.E or Key.Enter or Key.N or Key.O)
            CanvasView.Focus(); // Commit the numeric editor before consuming its value.
        switch(e.Key)
        {
            case Key.N:NewSkin(this,e);break;
            case Key.S:Save(this,e);break;
            case Key.Enter:Apply(this,e);break;
            case Key.O:Import(this,e);break;
            case Key.E:Export(this,e);break;
            case Key.F:Search.Focus();Search.SelectAll();break;
            case Key.Z when !typing:Undo(this,e);break;
            case Key.Y when !typing:Redo(this,e);break;
            default:return;
        }
        e.Handled=true;
    }
    static void Choose(Button button,string[] choices,int current,Action<int> select)
    {
        var menu=new ContextMenu{PlacementTarget=button,Placement=PlacementMode.Bottom,MinWidth=128};
        for(int i=0;i<choices.Length;i++)
        {
            int index=i;
            var option=new MenuItem{Header=choices[i],IsChecked=index==current,Padding=new Thickness(6,5,12,5)};
            option.Click+=(_,_)=>select(index);
            menu.Items.Add(option);
        }
        menu.IsOpen=true;
    }
    void Backdrop(object sender,RoutedEventArgs e)=>Choose(BackBtn,Backdrops,CanvasView.Backdrop,i=>{CanvasView.Backdrop=i;StageLabels();});
    void Sample(object sender,RoutedEventArgs e)=>Choose(SampleBtn,Samples,CanvasView.Sample,i=>{CanvasView.Sample=i;CanvasView.Index=0;StageLabels();});
    void Scale(object sender,RoutedEventArgs e)=>Choose(ScaleBtn,Scales,scale,i=>{scale=i;StageLabels();});

    void ExportPreview(object sender,RoutedEventArgs e)
    {
        var dialog=new SaveFileDialog{Title="导出预览图",Filter="PNG 图片|*.png",FileName=SafeName(work.Name)+" - 预览.png"};
        if(dialog.ShowDialog(this)!=true)return;
        try
        {
            using var buffer=new MemoryStream();
            CanvasView.SavePreview(buffer);
            File.WriteAllBytes(dialog.FileName,buffer.ToArray());
            Notify("已导出预览图，使用画布示例词。分享前请确认素材授权。");
        }
        catch(Exception ex){Notify(ex.Message);}
    }
    (string Path,bool Added) SaveToLibrary(Skin item)=>
        Favorites.Save(library,SafeName(item.Name),item,selectedFile);
    internal System.Collections.Generic.IEnumerable<Skin> PendingEdits() =>
        drafts.Values.Concat(work==selected?[]:new[]{work}).Where(s=>s!=active).Distinct();

    void ProtectEdits(object? sender,CancelEventArgs e)
    {
        var pending=PendingEdits().ToList();
        if(pending.Count==0)return;
        MessageBoxResult choice;
        prompting=true;
        try
        {
            string names=string.Join("、",pending.Take(3).Select(s=>"「"+s.Name+"」"));
            if(pending.Count>3)names+=" 等 "+pending.Count+" 份设计";
            choice=MessageBox.Show(this,$"{names} 尚未保存到收藏。退出前要保存吗？\n\n选择“是”保留副本，选择“否”放弃这些修改，选择“取消”继续编辑。",
            "保存设计",MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.Cancel);
        }
        finally { prompting=false; }
        e.Cancel=choice==MessageBoxResult.Cancel;
        if(choice!=MessageBoxResult.Yes)return;
        try
        {
            foreach(var skin in pending)SkinStore.Validate(skin);
            foreach(var skin in pending)SaveToLibrary(skin);
        }
        catch(Exception ex){e.Cancel=true;UpdateCards();Notify("未能保存全部设计，已取消退出。"+ex.Message);}
    }
    static string? DroppedFile(DragEventArgs e)
    {
        if(!e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetData(DataFormats.FileDrop) is not string[] {Length:1} files)return null;
        return Path.GetExtension(files[0]).ToLowerInvariant() is ".cosmos" or ".png" or ".jpg" or ".jpeg" ? files[0]:null;
    }
    void DragPreview(object sender,DragEventArgs e)
    {
        if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
        e.Effects=DroppedFile(e) is not null?DragDropEffects.Copy:DragDropEffects.None;
        e.Handled=true;
    }
    void DropFile(object sender,DragEventArgs e)
    {
        if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
        e.Handled=true;
        var file=DroppedFile(e);
        if(file==null){Notify("请一次拖入一个 PNG、JPEG 或 .cosmos 文件。");return;}
        if(file.EndsWith(".cosmos",StringComparison.OrdinalIgnoreCase)){LoadFile(file,false);return;}
        try
        {
            if(Options.IsMouseOver || new Rect(Options.RenderSize).Contains(e.GetPosition(Options)))
            {
                if(inspector.DropImage(e,file)){Notify("已替换图片，可撤销。");return;}
            }
            var point=e.GetPosition(CanvasView);
            if(!new Rect(CanvasView.RenderSize).Contains(point)){Notify("将图片拖到画布，或放到图层及场景面板的图片槽中。");return;}
            var encoded=SkinStore.LoadImage(file);
            var part=CanvasView.PartAt(point);
            bool scene=tab==2 && part is not (Stage.Part.Primary or Stage.Part.Secondary);
            bool secondary=part==Stage.Part.Secondary;
            bool strip=scene && part==Stage.Part.Left && work.SplitScene && work.RibbonBackground.Length>0;
            string label=scene?(strip?"底栏图":"背景图"):secondary?"第二角色":"主角色";
            Change("放入"+label,s=>{
                if(strip)s.RibbonBackground=encoded;
                else if(scene)
                {
                    s.Background=encoded;
                    if(Artwork.IsCut(s.Pattern))s.SceneHorizon??=.5;
                    CanvasView.Backdrop=0;
                }
                else if(secondary)s.CompanionImage=encoded;
                else s.Decoration=encoded;
            });
            tab=scene?2:1;Refresh();StageLabels();
            if(!scene)inspector.RevealCharacter(secondary);
            Notify("已更换"+label+"，可撤销。");
        }
        catch(Exception ex){Notify(ex.Message);}
    }
}
