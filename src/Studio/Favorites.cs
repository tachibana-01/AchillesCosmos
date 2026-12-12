using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace AchillesCosmos;

// Favorites are portable files. Only a top-level file inside the corresponding
// folder can move, and neither direction replaces an existing package.
internal static class Favorites
{
    const string SavedStamp="yyyyMMddHHmmss";
    const string RemovedStamp="yyyyMMddHHmmssfff";
    internal static string Archive(string library)=>Path.Combine(library,"Removed");
    internal static bool InFolder(string? file,string folder)=>file!=null &&
        string.Equals(Path.GetDirectoryName(file),folder,StringComparison.OrdinalIgnoreCase) &&
        Path.GetExtension(file).Equals(".cosmos",StringComparison.OrdinalIgnoreCase);

    static string StripStamp(string name,string format,out DateTime stamp)
    {
        stamp=default;
        int n=format.Length;
        return name.Length>n+1 && name[n]=='_' && DateTime.TryParseExact(name[..n],format,
            CultureInfo.InvariantCulture,DateTimeStyles.None,out stamp)?name[(n+1)..]:name;
    }

    internal static (string Name,string Date) Label(string path,bool removed)
    {
        string name=Path.GetFileNameWithoutExtension(path);
        DateTime time=default;
        if(removed)name=StripStamp(name,RemovedStamp,out time);
        name=StripStamp(name,SavedStamp,out var saved);
        // Use the original save time in both lists so that namesakes remain
        // distinguishable even when moved a second apart.
        if(saved!=default)time=saved;
        return (name,time==default?"":time.ToString("MM-dd  HH:mm:ss",CultureInfo.InvariantCulture));
    }

    static string Available(string folder,string name)
    {
        string path=Path.Combine(folder,name);
        for(int n=2;File.Exists(path) || Directory.Exists(path);n++)
            path=Path.Combine(folder,$"{Path.GetFileNameWithoutExtension(name)} ({n}).cosmos");
        return path;
    }

    internal static string Move(string library,string source,bool restore)
    {
        string archive=Archive(library);
        if(!InFolder(source,restore?archive:library))
            throw new IOException("只能移动皮肤库中的收藏。");
        Directory.CreateDirectory(archive);
        if((File.GetAttributes(archive)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("最近移出目录指向其他位置，请检查收藏目录。");
        string name=Path.GetFileName(source);
        name=restore?StripStamp(name,RemovedStamp,out _):
            DateTime.Now.ToString(RemovedStamp,CultureInfo.InvariantCulture)+"_"+name;
        string destination=Available(restore?library:archive,name);
        File.Move(source,destination);
        return destination;
    }

    // Serialize once with the regular exporter. Only hash files of the same size,
    // and only on save. No decoding, indexing or background scan of user images.
    internal static (string Path,bool Added) Save(string library,string name,Skin item,string? preferred)
    {
        Directory.CreateDirectory(library);
        string staged=Path.Combine(library,$".{Guid.NewGuid():N}.pending");
        SkinStore.Write(staged,item);
        try
        {
            var info=new FileInfo(staged);
            long size=info.Length;
            byte[]? hash=null;
            foreach(var file in info.Directory!.EnumerateFiles("*.cosmos")
                .OrderByDescending(f=>string.Equals(f.FullName,preferred,StringComparison.OrdinalIgnoreCase)))
            {
                if(file.Length!=size)continue;
                if(hash==null)
                {
                    using var stream=info.OpenRead();
                    hash=SHA256.HashData(stream);
                }
                try
                {
                    using var stored=file.OpenRead();
                    if(hash.AsSpan().SequenceEqual(SHA256.HashData(stored)))return (file.FullName,false);
                }
                catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
                {
                    // An unavailable older package need not prevent saving a new design.
                }
            }
            string stamp=DateTime.Now.ToString(SavedStamp,CultureInfo.InvariantCulture);
            string destination=Available(library,$"{stamp}_{name}.cosmos");
            File.Move(staged,destination);
            return (destination,true);
        }
        finally
        {
            if(File.Exists(staged))File.Delete(staged);
        }
    }
}
