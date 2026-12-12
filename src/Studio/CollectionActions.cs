using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace AchillesCosmos;

public partial class MainWindow
{
    private bool showingRemoved,refreshOnReturn;
    private string[] removedPaths=[];
    private string? lastRemoved;
    private readonly DispatcherTimer removalTimer=new(){Interval=TimeSpan.FromSeconds(10)};
    private bool IsRemoved(string? file)=>file!=null && removedPaths.Contains(file,StringComparer.OrdinalIgnoreCase);

    void DescribeFavorite()
    {
        bool stored=selectedFile!=null && savedPaths.Contains(selectedFile,StringComparer.OrdinalIgnoreCase);
        bool restore=work==selected && IsRemoved(selectedFile);
        bool saved=work==selected && stored;
        SaveButton.Content=restore?"恢复收藏":saved?"已收藏":"保存到库";
        SaveButton.ToolTip=restore?"将原文件放回我的收藏   Ctrl+S":
            saved?"已在我的收藏中。编辑后可保存新版本。":
            stored?"另存为新版本，原收藏保留   Ctrl+S":"将设计保存到我的收藏   Ctrl+S";
    }

    void DismissRemoval()
    {
        removalTimer.Stop();
        RemovalNotice.Visibility=Visibility.Collapsed;
        lastRemoved=null;
    }
    void UndoRemoval(object sender,RoutedEventArgs e)
    {
        if(lastRemoved is {} path)MoveFavorite(path,true);
    }
    void RevealFavorite(string file)
    {
        Dispatcher.InvokeAsync(()=>{
            if(closing)return;
            foreach(FrameworkElement row in Cards.Children)
                if(row.Tag is string path && string.Equals(file,path,StringComparison.OrdinalIgnoreCase))
                {
                    row.BringIntoView();
                    break;
                }
        },DispatcherPriority.Loaded);
    }

    void MoveFavorite(string file,bool restore)
    {
        if(!(restore?removedPaths:savedPaths).Contains(file,StringComparer.OrdinalIgnoreCase))return;
        string target;
        try { target=Favorites.Move(library,file,restore); }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException)
        {
            UpdateCards();
            Notify((restore?"无法恢复收藏。":"无法移出收藏。")+"请检查文件位置和访问权限。");
            return;
        }
        // Only the file's identity changes. Keep the editor, history and active IME
        // snapshot in place even if the moved card owns the current draft.
        if(string.Equals(selectedFile,file,StringComparison.OrdinalIgnoreCase))selectedFile=target;
        if(drafts.Remove(file,out var draft))drafts[target]=draft;
        if(fileOriginals.Remove(file,out var original))fileOriginals[target]=original;
        imports.Remove(file);
        photos.Remove(file);
        photos.Remove(target);
        string name=Favorites.Label(file,restore).Name;
        if(restore)
        {
            if(lastRemoved==file)DismissRemoval();
            if(removedPaths.Length==1 && showingRemoved)
            {
                showingRemoved=false;
                Search.Clear();
            }
        }
        else
        {
            lastRemoved=target;
            RemovedName.Text=name;
            RemovedName.ToolTip=name;
            RemovalNotice.Visibility=Visibility.Visible;
            removalTimer.Stop();
            removalTimer.Start();
        }
        UpdateCards();
        if(restore && !showingRemoved)RevealFavorite(target);
        Notify(restore?$"「{name}」已恢复到我的收藏。":$"「{name}」已移出，可从「最近移出」恢复。当前应用的皮肤保持不变。");
    }

    void CollectionHeader(int count)
    {
        var row=new DockPanel{Margin=new Thickness(6,Cards.Children.Count==0?0:5,3,5)};
        var title=new TextBlock{Text=(showingRemoved?"最近移出":"我的收藏")+"  "+count,
            Foreground=(Brush)FindResource("Dim"),FontWeight=FontWeights.SemiBold,FontSize=12,
            TextTrimming=TextTrimming.CharacterEllipsis};
        if(removedPaths.Length>0)
        {
            string label=showingRemoved?"返回皮肤库":"最近移出";
            var link=new Button{Content=label,Style=(Style)FindResource("Side"),
                Foreground=(Brush)FindResource("Dim"),FontSize=11,Padding=new Thickness(6,3,6,3),
                ToolTip=showingRemoved?"返回全部皮肤":"查看并恢复移出的收藏"};
            AutomationProperties.SetName(link,label);
            link.Click+=(_,_)=>{
                showingRemoved=!showingRemoved;
                Search.Clear();
                UpdateCards();
                Shelf.ScrollToTop();
            };
            DockPanel.SetDock(link,Dock.Right);
            row.Children.Add(link);
        }
        row.Children.Add(title);
        Cards.Children.Add(row);
    }

    // Two sibling controls keep the star separate from preview and keyboard focus.
    void CollectionRow(Button preview,string file,string name,bool removed)
    {
        var row=new Grid{Margin=preview.Margin,Tag=file};
        preview.Margin=new Thickness(0);
        preview.Padding=new Thickness(7,6,removed?48:34,6);
        preview.ToolTip=name+"\n"+Path.GetFileName(file);
        var action=new Button{
            Style=(Style)FindResource("Side"),Background=Brushes.Transparent,
            HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center,
            Margin=new Thickness(0,0,4,0),Padding=new Thickness(3,4,3,4),
            Height=32,Width=removed?40:29,Content=removed?"恢复":"★",
            FontSize=removed?12:17,
            Foreground=new SolidColorBrush(Artwork.ColorOf(removed?"#89E7CC":"#FFDA80")),
            ToolTip=removed?"恢复到我的收藏":"移出收藏，可从「最近移出」恢复"};
        AutomationProperties.SetName(action,(removed?"恢复收藏 ":"移出收藏 ")+name);
        action.PreviewMouseLeftButtonDown+=(_,e)=>{if(e.ClickCount>1)e.Handled=true;};
        action.Click+=(_,_)=>MoveFavorite(file,removed);
        row.Children.Add(preview);
        row.Children.Add(action);
        Cards.Children.Add(row);
    }
}
