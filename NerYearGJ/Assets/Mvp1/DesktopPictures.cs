using System.Collections.Generic;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class DesktopPicture
    {
        internal static readonly DesktopPicture ShopWindow = new DesktopPicture("ShopWindow", "Вечерняя витрина");
        internal static readonly DesktopPicture SnowyYard = new DesktopPicture("SnowyYard", "Снежный двор");

        private Texture2D texture;

        private DesktopPicture(string key, string title)
        {
            Key = key;
            Title = title;
        }

        internal string Key { get; }
        internal string Title { get; }

        internal Texture2D GetTexture()
        {
            if (texture == null)
                texture = Resources.Load<Texture2D>("Pictures/" + Key);
            return texture;
        }
    }

    internal sealed class DesktopPictures
    {
        private const string SavedPrefix = "NewYearHustle.SavedPicture.";
        private const string WallpaperPreference = "NewYearHustle.DesktopWallpaper";
        private static readonly DesktopPicture[] Catalog = { DesktopPicture.ShopWindow, DesktopPicture.SnowyYard };
        private readonly List<DesktopPicture> saved = new List<DesktopPicture>();

        internal DesktopPictures()
        {
            string wallpaperKey = PlayerPrefs.GetString(WallpaperPreference);
            foreach (DesktopPicture picture in Catalog)
            {
                if (PlayerPrefs.GetInt(SavedPrefix + picture.Key) == 0)
                    continue;

                saved.Add(picture);
                if (picture.Key == wallpaperKey)
                    Wallpaper = picture;
            }

            saved.Sort((left, right) => PlayerPrefs.GetInt(SavedPrefix + left.Key)
                .CompareTo(PlayerPrefs.GetInt(SavedPrefix + right.Key)));
        }

        internal IReadOnlyList<DesktopPicture> Saved => saved;
        internal DesktopPicture Wallpaper { get; private set; }

        internal bool IsSaved(DesktopPicture picture) => saved.Contains(picture);

        internal bool Save(DesktopPicture picture)
        {
            if (picture == null || IsSaved(picture))
                return false;

            saved.Add(picture);
            PlayerPrefs.SetInt(SavedPrefix + picture.Key, saved.Count);
            PlayerPrefs.Save();
            return true;
        }

        internal bool SetWallpaper(DesktopPicture picture)
        {
            if (picture == Wallpaper || (picture != null && !IsSaved(picture)))
                return false;

            Wallpaper = picture;
            if (picture == null)
                PlayerPrefs.DeleteKey(WallpaperPreference);
            else
                PlayerPrefs.SetString(WallpaperPreference, picture.Key);
            PlayerPrefs.Save();
            return true;
        }
    }
}

