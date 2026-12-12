using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace AchillesCosmos;

public partial class MainWindow
{
    private void FilterChanged(object sender,TextChangedEventArgs e)
    {
        if(SearchHint==null || Cards==null || builtins==null)return;
        bool empty=Search.Text.Length==0;
        SearchHint.Visibility=empty?Visibility.Visible:Visibility.Collapsed;
        ClearFilter.Visibility=empty?Visibility.Collapsed:Visibility.Visible;
        UpdateCards(false);
        Shelf.ScrollToTop();
    }
    private void ClearSearch(object sender,RoutedEventArgs e){Search.Clear();Search.Focus();}
    private string[] savedPaths=[],examplePaths=[];
    void UpdateCards(bool refreshFiles=true)
    {
        if(refreshFiles)try
        {
            Directory.CreateDirectory(library);
            savedPaths=Directory.EnumerateFiles(library,"*.cosmos").OrderByDescending(File.GetLastWriteTimeUtc).ToArray();
            string removed=Favorites.Archive(library);
            removedPaths=Directory.Exists(removed) && (File.GetAttributes(removed)&FileAttributes.ReparsePoint)==0
                ? Directory.GetFiles(removed,"*.cosmos").OrderDescending(StringComparer.OrdinalIgnoreCase).ToArray():[];
            if(removedPaths.Length==0)showingRemoved=false;
            if(lastRemoved!=null && !IsRemoved(lastRemoved))DismissRemoval();
            string examples=Path.Combine(AppContext.BaseDirectory,"Examples");
            examplePaths=Directory.Exists(examples)?Directory.GetFiles(examples,"*.cosmos"):[];
            DescribeFavorite();
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){Notify("无法打开收藏目录。"+e.Message);}
        Cards.Children.Clear();
        photoSlots.Clear();
        string filter=Search.Text.Trim(),group="";
        bool Matches(string name)=>name.Contains(filter,StringComparison.OrdinalIgnoreCase);
        Brush dim=(Brush)FindResource("Dim");
        void Group(string title)
        {
            if(group==title)return;
            Cards.Children.Add(new TextBlock {Text=title,Margin=new Thickness(6,group.Length==0?2:10,0,7),
                Foreground=dim,FontSize=12,FontWeight=FontWeights.SemiBold});
            group=title;
        }
        void Design(string collection,Skin item)
        {
            bool chosen=selectedFile==null && ReferenceEquals(selected,item);
            string key=DesignKey(item);
            var draft=chosen?work:drafts.GetValueOrDefault(key);
            if(!Matches(collection) && !Matches(item.Name) && (draft==null || !Matches(draft.Name)))return;
            Group(collection);
            AddCard(item,chosen,blanks.ContainsKey(item)?draft?.Name:null);
        }
        void FileEntry(string collection,string path,string name,bool local,string? date=null)
        {
            bool chosen=path.Equals(selectedFile,StringComparison.OrdinalIgnoreCase);
            var draft=chosen?work:drafts.GetValueOrDefault(path);
            if(!Matches(name) && (draft==null || !Matches(draft.Name)))return;
            if(group!=collection && date!=null)
            {
                CollectionHeader(showingRemoved?removedPaths.Length:savedPaths.Length);
                group=collection;
            }
            else Group(collection);
            var layout=new DockPanel();
            var photo=new Border{Width=date==null?42:35,Height=40,CornerRadius=new CornerRadius(6),
                Background=new SolidColorBrush(Artwork.ColorOf("#393C63")),Margin=new Thickness(0,0,10,0),
                Child=new TextBlock{Text="\uE91B",FontFamily=new FontFamily("Segoe Fluent Icons"),Foreground=dim,
                    HorizontalAlignment=HorizontalAlignment.Center,FontSize=17}};
            layout.Children.Add(photo);
            photoSlots.Add((photo,path));
            var label=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            label.Children.Add(new TextBlock{Text=(!chosen && draft!=null?"●  ":"")+name,TextTrimming=TextTrimming.CharacterEllipsis});
            if(!string.IsNullOrEmpty(date))label.Children.Add(new TextBlock{Text=date,Foreground=dim,FontSize=10,
                Margin=new Thickness(0,3,0,0),TextTrimming=TextTrimming.CharacterEllipsis});
            layout.Children.Add(label);
            var button=new Button{Content=layout,
                Style=(Style)FindResource("Side"),Margin=new Thickness(3,0,3,6),
                HorizontalContentAlignment=HorizontalAlignment.Stretch,ToolTip=name};
            AutomationProperties.SetName(button,name);
            if(chosen)button.BorderBrush=Brushes.LightSteelBlue;
            button.Click+=(_,_)=>{if(!chosen)LoadFile(path,local);};
            if(date==null)Cards.Children.Add(button);
            else CollectionRow(button,path,name,showingRemoved);
        }
        if(showingRemoved)
        {
            CollectionHeader(removedPaths.Length);
            group="最近移出";
            foreach(string file in removedPaths)
            {
                var (name,date)=Favorites.Label(file,true);
                FileEntry(group,file,name,true,date);
            }
            if(Cards.Children.Count==1)
                Cards.Children.Add(new TextBlock{Text="未找到匹配的收藏",Foreground=dim,Margin=new Thickness(6)});
            Dispatcher.InvokeAsync(ShowThumbnails,System.Windows.Threading.DispatcherPriority.Loaded);
            return;
        }
        foreach(var blank in blanks.Keys.Reverse())Design("新建设计",blank);
        if(!builtins.Contains(initial))Design("上次应用",initial);
        var listed=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var (file,name) in imports)
        {
            FileEntry("本次导入",file,name,false);
            listed.Add(file);
        }
        if(removedPaths.Length>0)
        {
            CollectionHeader(savedPaths.Length);
            group="我的收藏";
            if(savedPaths.Length==0 && filter.Length==0)
                Cards.Children.Add(new TextBlock{Text="点击「最近移出」可恢复收藏",FontSize=11,
                Foreground=dim,Margin=new Thickness(6,2,0,6)});
        }
        foreach(var file in savedPaths)
        {
            var (name,date)=Favorites.Label(file,false);
            if(listed.Add(file))FileEntry("我的收藏",file,name,true,date);
        }
        foreach(var file in examplePaths)
            if(listed.Add(file))FileEntry("本地作品",file,Path.GetFileNameWithoutExtension(file),true);
        foreach(var (file,original) in fileOriginals)
            if(!listed.Contains(file))FileEntry("待保存草稿",file,original.Name,true);
        if(selectedFile!=null && !listed.Contains(selectedFile) && work!=selected)
            FileEntry("待保存草稿",selectedFile,selected.Name,true);
        foreach(var preset in builtins)Design("内置主题",preset);
        if(Cards.Children.Count==0 || (filter.Length>0 && Cards.Children.Count==1 && Cards.Children[0] is DockPanel))
            Cards.Children.Add(new TextBlock{Text="未找到匹配的皮肤",Foreground=dim,FontSize=12,Margin=new Thickness(6,0,0,6)});
        else if(savedPaths.Length==0 && removedPaths.Length==0 && filter.Length==0)
            Cards.Children.Add(new TextBlock{Text="点击「保存到库」收藏设计",Foreground=dim,FontSize=12,Margin=new Thickness(6,7,0,3)});
        if(photoSlots.Count>0)Dispatcher.InvokeAsync(ShowThumbnails,System.Windows.Threading.DispatcherPriority.Loaded);
    }
}
