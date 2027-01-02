using System.IO.Compression;
using System.Security;
using System.Text;

namespace Atlas.Service;

/// <summary>A new, small Word document or text file. Nothing that is already there is replaced.</summary>
public static class NewFile
{
    public static string Desktop => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    /// <summary>A free path in the folder for that name.</summary>
    public static string Path_(string folder, string name, string ending)
    {
        var clean = string.Concat(name.Where(c => !char.IsControl(c) && !"\\/:*?\"<>|".Contains(c))).Trim().Trim('.').Trim();
        if (clean.EndsWith(ending, StringComparison.OrdinalIgnoreCase)) clean = clean[..^ending.Length].TrimEnd();
        if (clean.Length == 0) clean = "Yeni belge";
        if (clean.Length > 80) clean = clean[..80].TrimEnd();
        var path = Path.Combine(folder, clean + ending);
        for (var n = 2; File.Exists(path) || Directory.Exists(path); n++) path = Path.Combine(folder, $"{clean} ({n}){ending}");
        return path;
    }

    public static void Write(string path, string text)
    {
        using var file = new FileStream(path, FileMode.CreateNew);
        if (!path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)) { using var plain = new StreamWriter(file, new UTF8Encoding(true)); plain.Write(text.Replace("\r", "").Replace("\n", "\r\n")); return; }
        using var zip = new ZipArchive(file, ZipArchiveMode.Create);
        void Part(string name, string xml) { using var w = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false)); w.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + xml); }
        Part("[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/></Types>");
        Part("_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/></Relationships>");
        var body = string.Concat(text.Replace("\r", "").Split('\n').Select(line => $"<w:p><w:r><w:t xml:space=\"preserve\">{SecurityElement.Escape(string.Concat(line.Where(c => c == '\t' || c >= ' ' && c is not ('\uFFFE' or '\uFFFF'))))}</w:t></w:r></w:p>"));
        Part("word/document.xml", $"<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>{body}</w:body></w:document>");
    }
}
