using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewYearHustle
{
    public sealed class MusicTrackCredits : ScriptableObject
    {
        public const string ResourceFolder = "Audio/Music";
        public const string ResourcePath = "Audio/MusicCredits";

        [Serializable]
        public struct Entry
        {
            public AudioClip Clip;
            public string Title;
            public string Artist;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

#if UNITY_EDITOR
        public void SetEntries(Entry[] trackCredits) => entries = trackCredits;
#endif
    }
}
