using System;
using System.IO;
using System.Text;

namespace Duskroll;

// Only these flags persist. Never deserialize engine objects or accept run state from disk.
public readonly record struct Preferences(bool Mage, bool Muted, bool NoMusic, bool SkipTutorial, bool ReducedMotion=false)
{
    const int Limit = 512;

    public static Preferences Read(string path)
    {
        if (!File.Exists(path)) return default;
        using var file = File.OpenRead(path);
        Span<byte> bytes = stackalloc byte[Limit+1];
        int size = file.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream:false);
        if (size > Limit) return default;
        var text = Encoding.ASCII.GetString(bytes[..size]).Replace("\r\n","\n");
        // v0.1 saved the two original flags using Godot's INI formatting.
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length is not (4 or 6 or 7) || lines[0]!="[player]" || lines[2]!="[audio]") return default;
        static bool Flag(string line, string name, out bool value)
        {
            value = line == name+"=true";
            return value || line == name+"=false";
        }
        bool music=false, skip=false, reduced=false;
        if (!Flag(lines[1],"mage",out bool mage) || !Flag(lines[3],"mute",out bool mute)) return default;
        if (lines.Length>=6 && (!Flag(lines[4],"music_off",out music) || !Flag(lines[5],"skip_tutorial",out skip)))
            return default;
        if(lines.Length==7 && !Flag(lines[6],"reduced_motion",out reduced)) return default;
        return new(mage,mute,music,skip,reduced);
    }

    public void Write(string path)
    {
        string contents = $"[player]\nmage={Mage}\n[audio]\nmute={Muted}\nmusic_off={NoMusic}\nskip_tutorial={SkipTutorial}\nreduced_motion={ReducedMotion}\n";
        string temp = path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using (var file = new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                file.Write(Encoding.ASCII.GetBytes(contents.ToLowerInvariant()));
                file.Flush(true);
            }
            File.Move(temp,path,overwrite:true);
        }
        finally { File.Delete(temp); }
    }
}
