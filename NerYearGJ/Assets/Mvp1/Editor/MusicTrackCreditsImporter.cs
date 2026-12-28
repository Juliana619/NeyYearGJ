using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class MusicTrackCreditsImporter : AssetPostprocessor
    {
        private const string ResourcesFolder = "Assets/Mvp1/Resources/";
        private const string MusicFolder = ResourcesFolder + MusicTrackCredits.ResourceFolder;
        private const string CatalogPath = ResourcesFolder + MusicTrackCredits.ResourcePath + ".asset";

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved,
            string[] movedFrom, bool didDomainReload)
        {
            if (didDomainReload || imported.Any(InMusicFolder) || deleted.Any(InMusicFolder)
                || moved.Any(InMusicFolder) || movedFrom.Any(InMusicFolder))
                UpdateCatalog();
        }

        private static bool InMusicFolder(string path) =>
            path.Equals(MusicFolder, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(MusicFolder + "/", StringComparison.OrdinalIgnoreCase);

        private static void UpdateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MusicTrackCredits>(CatalogPath);
            var entries = new List<MusicTrackCredits.Entry>();
            if (AssetDatabase.IsValidFolder(MusicFolder))
            {
                var files = AssetDatabase.FindAssets("t:AudioClip", new[] { MusicFolder })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(path => path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(path => path, StringComparer.Ordinal);
                foreach (string path in files)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip == null)
                        continue;

                    var entry = ReadEntry(path, clip, catalog);
                    if (!string.IsNullOrEmpty(entry.Title) || !string.IsNullOrEmpty(entry.Artist))
                        entries.Add(entry);
                }
            }

            if (catalog == null)
            {
                if (entries.Count == 0)
                    return;

                catalog = ScriptableObject.CreateInstance<MusicTrackCredits>();
                catalog.SetEntries(entries.ToArray());
                AssetDatabase.CreateAsset(catalog, CatalogPath);
                return;
            }

            if (catalog.Entries.SequenceEqual(entries))
                return;

            catalog.SetEntries(entries.ToArray());
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        private static MusicTrackCredits.Entry ReadEntry(string path, AudioClip clip, MusicTrackCredits catalog)
        {
            try
            {
                var (title, artist) = Id3TrackCredits.Read(path);
                return new MusicTrackCredits.Entry { Clip = clip, Title = title ?? "", Artist = artist ?? "" };
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not read the music credits for {path}. {exception.Message}");
                return catalog == null ? default : catalog.Entries.FirstOrDefault(entry => entry.Clip == clip);
            }
        }
    }

    internal static class Id3TrackCredits
    {
        private static readonly Encoding Latin1 = Encoding.GetEncoding(28591);

        internal static (string Title, string Artist) Read(string path)
        {
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);
            var (title, artist) = ReadVersion2(reader);
            if (!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(artist))
                return (title, artist);

            var (oldTitle, oldArtist) = ReadVersion1(reader);
            return (string.IsNullOrEmpty(title) ? oldTitle : title, string.IsNullOrEmpty(artist) ? oldArtist : artist);
        }

        private static (string Title, string Artist) ReadVersion2(BinaryReader reader)
        {
            byte[] header = reader.ReadBytes(10);
            if (header.Length != 10 || header[0] != 'I' || header[1] != 'D' || header[2] != '3')
                return default;

            int version = header[3];
            int flags = header[5];
            if (version < 2 || version > 4 || (version == 2 && (flags & 0x40) != 0))
                return default;

            var stream = reader.BaseStream;
            int size = ReadSize(header, 6, 4, syncSafe: true);
            if (size <= 0 || size > stream.Length - stream.Position)
                return default;

            // ID3v2.2 and v2.3 apply unsynchronisation to the entire tag. v2.4 applies it per frame.
            if (version < 4 && (flags & 0x80) != 0)
            {
                byte[] tag = reader.ReadBytes(size);
                using var decoded = new MemoryStream(tag, 0, RemoveUnsynchronisation(tag));
                using var decodedReader = new BinaryReader(decoded);
                return ReadFrames(decodedReader, version, flags, decoded.Length);
            }

            return ReadFrames(reader, version, flags, stream.Position + size);
        }

        private static (string Title, string Artist) ReadFrames(BinaryReader reader, int version, int flags, long end)
        {
            var stream = reader.BaseStream;
            if (version >= 3 && (flags & 0x40) != 0)
            {
                if (end - stream.Position < 4)
                    return default;

                int size = ReadSize(reader.ReadBytes(4), 0, 4, syncSafe: version == 4);
                // v2.4 counts the extended header's size field as part of the header.
                int remaining = version == 4 ? size - 4 : size;
                if (size < 0 || remaining < 0 || remaining > end - stream.Position)
                    return default;

                stream.Position += remaining;
            }

            string title = null;
            string artist = null;
            int headerSize = version == 2 ? 6 : 10;
            int idSize = version == 2 ? 3 : 4;
            int sizeBytes = version == 2 ? 3 : 4;
            while (end - stream.Position >= headerSize)
            {
                byte[] header = reader.ReadBytes(headerSize);
                if (header.Length != headerSize || header[0] == 0)
                    break;

                int size = ReadSize(header, idSize, sizeBytes, syncSafe: version == 4);
                if (size <= 0 || size > end - stream.Position)
                    break;

                long next = stream.Position + size;
                string id = Encoding.ASCII.GetString(header, 0, idSize);
                int format = version == 2 ? 0 : header[9];
                bool tagUnsynchronised = (flags & 0x80) != 0;
                if (id is "TIT2" or "TT2")
                    title = ReadTextFrame(reader, size, version, format, tagUnsynchronised);
                else if (id is "TPE1" or "TP1")
                    artist = ReadTextFrame(reader, size, version, format, tagUnsynchronised);

                if (!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(artist))
                    break;

                stream.Position = next;
            }

            return (title, artist);
        }

        private static string ReadTextFrame(BinaryReader reader, int size, int version, int format, bool tagUnsynchronised)
        {
            int prefix = 0;
            if (version == 4)
            {
                if ((format & 0x0c) != 0)
                    return null;
                if ((format & 0x40) != 0)
                    prefix++;
                if ((format & 0x01) != 0)
                    prefix += 4;
            }
            else if (version == 3)
            {
                if ((format & 0xc0) != 0)
                    return null;
                if ((format & 0x20) != 0)
                    prefix++;
            }

            byte[] data = reader.ReadBytes(size);
            int length = version == 4 && (tagUnsynchronised || (format & 0x02) != 0)
                ? RemoveUnsynchronisation(data)
                : data.Length;
            if (length <= prefix + 1)
                return null;

            int offset = prefix + 1;
            var encoding = data[prefix] switch
            {
                0 => Latin1,
                1 => data[offset] == 0xfe ? Encoding.BigEndianUnicode : Encoding.Unicode,
                2 => Encoding.BigEndianUnicode,
                3 => Encoding.UTF8,
                _ => null
            };
            return encoding == null ? null : CleanText(encoding.GetString(data, offset, length - offset));
        }

        private static (string Title, string Artist) ReadVersion1(BinaryReader reader)
        {
            var stream = reader.BaseStream;
            const int tagSize = 128;
            if (stream.Length < tagSize)
                return default;

            stream.Seek(-tagSize, SeekOrigin.End);
            byte[] tag = reader.ReadBytes(tagSize);
            if (tag.Length != tagSize || tag[0] != 'T' || tag[1] != 'A' || tag[2] != 'G')
                return default;

            return (CleanText(Latin1.GetString(tag, 3, 30)), CleanText(Latin1.GetString(tag, 33, 30)));
        }

        private static int ReadSize(byte[] bytes, int offset, int count, bool syncSafe)
        {
            if (bytes.Length < offset + count)
                return -1;

            int value = 0;
            int shift = syncSafe ? 7 : 8;
            for (int i = offset; i < offset + count; i++)
            {
                if (syncSafe && (bytes[i] & 0x80) != 0)
                    return -1;

                value = (value << shift) | bytes[i];
            }

            return value;
        }

        private static int RemoveUnsynchronisation(byte[] bytes)
        {
            int length = 0;
            for (int i = 0; i < bytes.Length; i++)
            {
                byte value = bytes[i];
                bytes[length++] = value;
                if (value == 0xff && i + 1 < bytes.Length && bytes[i + 1] == 0)
                    i++;
            }

            return length;
        }

        private static string CleanText(string value) =>
            string.Join(", ", value.Replace("\ufeff", "").Split('\0').Select(word => word.Trim()).Where(word => word.Length > 0));
    }
}
