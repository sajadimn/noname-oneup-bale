using System;
using System.IO;
using UnityEngine;

public class BaleSavePart
{
    public BaleSavePart(string name, Func<string> read, Action<string> write)
    {
        Name = name;
        Read = read;
        Write = write;
    }

    public string Name { get; }
    public Func<string> Read { get; }
    public Action<string> Write { get; }

    public static BaleSavePart File(string name, string path)
    {
        return new BaleSavePart(name, () => ReadFile(path), text => WriteFile(path, text));
    }

    public static BaleSavePart Pref(string name, string key)
    {
        return new BaleSavePart(name, () => PlayerPrefs.GetString(key, ""), text =>
        {
            PlayerPrefs.SetString(key, text);
            PlayerPrefs.Save();
        });
    }

    private static string ReadFile(string path)
    {
        return System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : "";
    }

    private static void WriteFile(string path, string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            System.IO.File.Delete(path);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temporary = path + ".tmp";
        System.IO.File.WriteAllText(temporary, text);
        if (System.IO.File.Exists(path))
            System.IO.File.Delete(path);
        System.IO.File.Move(temporary, path);
    }
}
