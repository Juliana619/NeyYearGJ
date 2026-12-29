using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class MusicPlaylist
    {
        private const string EnabledPreference = "NewYearHustle.MusicEnabled";
        private const string ShufflePreference = "NewYearHustle.MusicShuffle";
        private const string RepeatPreference = "NewYearHustle.MusicRepeatTrack";
        private const string TrackPreferencePrefix = "NewYearHustle.MusicTrack.";

        private readonly AudioSource source;
        private readonly GameAudioSettings tuning;
        private readonly AudioClip[] tracks;
        private readonly bool fallback;
        private readonly Dictionary<AudioClip, MusicTrackCredits.Entry> credits = new();
        private readonly bool[] included;
        private readonly string[] trackPreferences;
        private readonly System.Random random = new();
        private readonly HashSet<int> played = new();
        private readonly List<int> candidates = new();
        private readonly List<int> history = new();
        private bool startedTrack;
        private float masterVolume;

        internal event Action Changed;

        internal bool MusicEnabled { get; private set; }
        internal bool Shuffle { get; private set; }
        internal bool RepeatTrack { get; private set; }
        internal int TrackCount => tracks.Length;
        internal int Volume => Mathf.RoundToInt(masterVolume * 100);
        internal int IncludedCount { get; private set; }
        internal int CurrentTrack { get; private set; } = -1;
        internal bool CanGoNext => IncludedCount > (CurrentTrack >= 0 && included[CurrentTrack] ? 1 : 0);
        internal bool CanGoBack => CanGoNext
            && (!Shuffle || history.Exists(index => included[index] && index != CurrentTrack));

        internal int CurrentNumber
        {
            get
            {
                int position = 0;
                for (int i = 0; i <= CurrentTrack; i++)
                {
                    if (included[i])
                        position++;
                }

                return position;
            }
        }

        internal MusicPlaylist(AudioSource source, GameAudioSettings tuning)
        {
            this.source = source;
            this.tuning = tuning;
            masterVolume = source.volume;
            MusicEnabled = PlayerPrefs.GetInt(EnabledPreference, 1) != 0;
            Shuffle = PlayerPrefs.GetInt(ShufflePreference, 1) != 0;
            RepeatTrack = PlayerPrefs.GetInt(RepeatPreference) != 0;

            tracks = Resources.LoadAll<AudioClip>(MusicTrackCredits.ResourceFolder);
            if (tracks.Length > 0)
            {
                Array.Sort(tracks, CompareTracks);
                var catalog = Resources.Load<MusicTrackCredits>(MusicTrackCredits.ResourcePath);
                if (catalog != null)
                {
                    foreach (var track in catalog.Entries)
                    {
                        if (track.Clip != null)
                            credits[track.Clip] = track;
                    }
                }
            }
            else
            {
                var clip = Resources.Load<AudioClip>("Audio/RoomLoop");
                if (clip != null)
                {
                    tracks = new[] { clip };
                    fallback = true;
                }
            }

            included = new bool[tracks.Length];
            trackPreferences = new string[tracks.Length];
            var copies = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < tracks.Length; i++)
            {
                string name = tracks[i].name;
                copies.TryGetValue(name, out int copy);
                copies[name] = copy + 1;
                trackPreferences[i] = $"{TrackPreferencePrefix}{name}.{copy}";
                included[i] = PlayerPrefs.GetInt(trackPreferences[i], 1) != 0;
                if (included[i])
                    IncludedCount++;
            }

            SetSelection(NextIndex());
        }

        internal string TitleAt(int index)
        {
            if (fallback)
                return "Тихая смена";

            AudioClip clip = tracks[index];
            return credits.TryGetValue(clip, out var track) && !string.IsNullOrEmpty(track.Title)
                ? track.Title
                : clip.name;
        }

        internal string ArtistAt(int index) =>
            credits.TryGetValue(tracks[index], out var track) ? track.Artist : "";

        internal bool IsIncluded(int index) => included[index];

        internal void Start()
        {
            if (!MusicEnabled || startedTrack || CurrentTrack < 0)
                return;

            source.Play();
            startedTrack = true;
        }

        internal void Tick()
        {
            ApplyVolume();
            if (!MusicEnabled || !startedTrack || AudioListener.pause || source.isPlaying
                || source.clip.loadState == AudioDataLoadState.Loading)
                return;

            if (RepeatTrack)
                Select(CurrentTrack);
            else
                Advance();
        }

        internal void SetVolume(float volume)
        {
            masterVolume = volume;
            ApplyVolume();
        }

        private void ApplyVolume()
        {
            float volume = Mathf.Clamp01(masterVolume * (tuning?.MusicGain(source.clip) ?? 1f));
            if (!Mathf.Approximately(source.volume, volume))
                source.volume = volume;
        }

        internal void TogglePlayback()
        {
            if (CurrentTrack < 0)
                return;

            MusicEnabled = !MusicEnabled;
            if (!MusicEnabled)
                source.Pause();
            else if (startedTrack)
                source.UnPause();
            else
                Start();

            SaveFlag(EnabledPreference, MusicEnabled);
            Changed?.Invoke();
        }

        internal void ToggleShuffle()
        {
            Shuffle = !Shuffle;
            played.Clear();
            history.Clear();
            if (Shuffle && CurrentTrack >= 0)
                played.Add(CurrentTrack);

            SaveFlag(ShufflePreference, Shuffle);
            Changed?.Invoke();
        }

        internal void ToggleRepeat()
        {
            RepeatTrack = !RepeatTrack;
            UpdateLoop();
            SaveFlag(RepeatPreference, RepeatTrack);
            Changed?.Invoke();
        }

        internal void ToggleTrack(int index)
        {
            bool enabled = !included[index];
            included[index] = enabled;
            IncludedCount += enabled ? 1 : -1;
            SaveFlag(trackPreferences[index], enabled);

            if (CurrentTrack < 0 || (CurrentTrack == index && !enabled))
            {
                Advance();
                return;
            }

            UpdateLoop();
            Changed?.Invoke();
        }

        internal void PlayTrack(int index)
        {
            if (!MusicEnabled)
            {
                MusicEnabled = true;
                SaveFlag(EnabledPreference, true);
            }

            SelectNext(index);
        }

        internal void Next()
        {
            if (CanGoNext)
                Advance();
        }

        internal void Previous()
        {
            if (!CanGoBack)
                return;

            if (!Shuffle)
            {
                Select(FindSequential(-1));
                return;
            }

            while (history.Count > 0)
            {
                int last = history.Count - 1;
                int index = history[last];
                history.RemoveAt(last);
                if (included[index] && index != CurrentTrack)
                {
                    Select(index);
                    return;
                }
            }
        }

        private void Advance() => SelectNext(NextIndex());

        private void SelectNext(int next)
        {
            if (Shuffle && CurrentTrack >= 0 && next >= 0 && next != CurrentTrack && included[CurrentTrack])
            {
                if (history.Count >= tracks.Length)
                    history.RemoveAt(0);
                history.Add(CurrentTrack);
            }

            Select(next);
        }

        private int NextIndex()
        {
            if (IncludedCount == 0)
                return -1;
            if (!Shuffle)
                return FindSequential(1);

            candidates.Clear();
            for (int i = 0; i < included.Length; i++)
            {
                if (included[i] && !played.Contains(i))
                    candidates.Add(i);
            }

            if (candidates.Count == 0)
            {
                played.Clear();
                for (int i = 0; i < included.Length; i++)
                {
                    if (included[i] && (IncludedCount == 1 || i != CurrentTrack))
                        candidates.Add(i);
                }
            }

            return candidates[random.Next(candidates.Count)];
        }

        private int FindSequential(int step)
        {
            int index = CurrentTrack < 0 ? tracks.Length - 1 : CurrentTrack;
            do
            {
                index = (index + step + tracks.Length) % tracks.Length;
            } while (!included[index]);

            return index;
        }

        private void Select(int index)
        {
            SetSelection(index);
            Start();
            Changed?.Invoke();
        }

        private void SetSelection(int index)
        {
            source.Stop();
            source.clip = index >= 0 ? tracks[index] : null;
            ApplyVolume();
            CurrentTrack = index;
            startedTrack = false;
            if (Shuffle && index >= 0)
                played.Add(index);
            UpdateLoop();
        }

        private void UpdateLoop() => source.loop = CurrentTrack >= 0
            && (RepeatTrack || IncludedCount == 1 && included[CurrentTrack]);

        private static void SaveFlag(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        private static int CompareTracks(AudioClip first, AudioClip second)
        {
            int byName = StringComparer.OrdinalIgnoreCase.Compare(first.name, second.name);
            if (byName != 0)
                return byName;

            int bySpelling = StringComparer.Ordinal.Compare(first.name, second.name);
            return bySpelling != 0 ? bySpelling : first.samples.CompareTo(second.samples);
        }
    }
}
