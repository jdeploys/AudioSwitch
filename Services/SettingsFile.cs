using System.IO;

static class SettingsFile {
    public static void Write(string path, string[] lines) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        File.WriteAllLines(temp, lines);
        if (File.Exists(path)) File.Replace(temp, path, null);
        else File.Move(temp, path);
    }
}
