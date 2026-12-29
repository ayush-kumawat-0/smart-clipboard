using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Security.Cryptography;

namespace SmartClipboard.Core
{
    // Only material the user explicitly saves goes here. No automatic on-disk history.
    internal static class Shelf
    {
        private const int Max = 32 * Clip.MB;
        private const int Header = 0x53430201;
        private static readonly UTF8Encoding Utf = new UTF8Encoding(false, true);
        private static readonly byte[] Entropy = Utf.GetBytes("SmartClipboard.Shelf/1");
        internal static string DirectoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ayush", "SmartClipboard");
        private static string FileName => Path.Combine(DirectoryPath, "saved.bin");

        private static void Bytes(BinaryWriter writer, byte[] bytes)
        {
            writer.Write(bytes?.Length ?? 0);
            if (bytes != null)
                writer.Write(bytes);
        }
        private static byte[] Bytes(BinaryReader reader, int limit = Max)
        {
            int n = reader.ReadInt32();
            if (n < 0 || n > limit || n > reader.BaseStream.Length - reader.BaseStream.Position)
                throw new InvalidDataException();
            return n == 0 ? null : reader.ReadBytes(n);
        }
        private static int Count(BinaryReader r, int limit)
        {
            int n = r.ReadInt32();
            if (n < 1 || n > limit)
                throw new InvalidDataException();
            return n;
        }
        internal static byte[] Pack(ICollection<SavedGroup> groups)
        {
            if (groups.Count > 40 || groups.Sum(g => g.Items.Sum(c => c.Bytes)) > Max)
                throw new InvalidDataException();
            using (var buffer = new MemoryStream())
            using (var w = new BinaryWriter(buffer, Utf))
            {
                w.Write(Header);
                w.Write(groups.Count);
                foreach (var group in groups)
                {
                    w.Write(group.Queue);
                    Bytes(w, Utf.GetBytes(group.Name));
                    w.Write(group.Items.Length);
                    foreach (var c in group.Items)
                    {
                        w.Write(c.Created.Ticks);
                        if (c.IsText)
                        { w.Write((byte)0); Bytes(w, Utf.GetBytes(c.Text)); Bytes(w, c.Html); Bytes(w, c.Rtf); }
                        else if (c.Kind == Kind.Image)
                        { w.Write((byte)1); Bytes(w, c.Png); Bytes(w, c.Dib); }
                        else
                        { w.Write((byte)2); w.Write(c.Paths.Length); foreach (var path in c.Paths) Bytes(w, Utf.GetBytes(path)); }
                        if (buffer.Length > Max)
                            throw new InvalidDataException();
                    }
                }
                return buffer.ToArray();
            }
        }

        internal static List<SavedGroup> Unpack(byte[] data)
        {
            var groups = new List<SavedGroup>();
            using (var r = new BinaryReader(new MemoryStream(data), Utf))
            {
                if (data.Length > Max || r.ReadInt32() != Header)
                    throw new InvalidDataException();
                int count = r.ReadInt32();
                if (count < 0 || count > 40)
                    throw new InvalidDataException();
                for (int n = 0; n < count; n++)
                {
                    bool queue = r.ReadBoolean();
                    string name = Utf.GetString(Bytes(r, 128) ?? throw new InvalidDataException());
                    var items = new Clip[Count(r, Board.Limit)];
                    for (int i = 0; i < items.Length; i++)
                    {
                        var created = new DateTime(r.ReadInt64(), DateTimeKind.Utc);
                        switch (r.ReadByte())
                        {
                            case 0:
                                items[i] = new Clip(Utf.GetString(Bytes(r, TextTools.MaxChars * 4) ?? throw new InvalidDataException()), Bytes(r, 4 * Clip.MB), Bytes(r, 4 * Clip.MB), created: created);
                                break;
                            case 1:
                                items[i] = new Clip(png: Bytes(r), dib: Bytes(r), created: created);
                                break;
                            case 2:
                                var paths = new string[Count(r, 128)];
                                for (int j = 0; j < paths.Length; j++)
                                    paths[j] = Utf.GetString(Bytes(r, 131072) ?? throw new InvalidDataException());
                                items[i] = new Clip(paths: paths, created: created);
                                break;
                            default:
                                throw new InvalidDataException();
                        }
                    }
                    groups.Add(new SavedGroup(queue, name, items));
                }
                if (r.BaseStream.Position != data.Length)
                    throw new InvalidDataException();
                return groups;
            }
        }
        internal static IEnumerable<SavedGroup> Load()
        {
            if (!File.Exists(FileName))
                return Array.Empty<SavedGroup>();
            if (new FileInfo(FileName).Length > Max + 65536)
                throw new InvalidDataException();
            var data = ProtectedData.Unprotect(File.ReadAllBytes(FileName), Entropy, DataProtectionScope.CurrentUser);
            try
            { return Unpack(data); }
            finally { Array.Clear(data, 0, data.Length); }
        }
        internal static void Store(ICollection<SavedGroup> groups)
        {
            if (groups.Count == 0)
            { if (File.Exists(FileName)) File.Delete(FileName); return; }
            var data = Pack(groups);
            byte[] encrypted;
            try
            { encrypted = ProtectedData.Protect(data, Entropy, DataProtectionScope.CurrentUser); }
            finally { Array.Clear(data, 0, data.Length); }
            Directory.CreateDirectory(DirectoryPath);
            var temp = Path.Combine(DirectoryPath, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllBytes(temp, encrypted);
                if (File.Exists(FileName))
                    File.Replace(temp, FileName, null);
                else
                    File.Move(temp, FileName);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
