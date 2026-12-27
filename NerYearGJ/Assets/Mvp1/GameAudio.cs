using System;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class GameAudio
    {
        private const string EffectsPreference = "NewYearHustle.EffectsVolume";
        private const string MusicPreference = "NewYearHustle.MusicVolume";
        private const string MusicEnabledPreference = "NewYearHustle.MusicEnabled";

        private readonly AudioSource music;
        private readonly AudioSource effects;
        private readonly AudioClip menuClick;
        private readonly AudioClip notification;
        private readonly AudioClip[] tracks;
        private readonly bool usesDefaultTrack;
        private int trackIndex;
        private bool startedTrack;
        private bool settingsChanged;

        internal int EffectsVolume => Mathf.RoundToInt(effects.volume * 100);
        internal int MusicVolume => Mathf.RoundToInt(music.volume * 100);
        internal bool MusicEnabled { get; private set; }
        internal int TrackCount => tracks.Length;
        internal int TrackNumber => trackIndex + 1;
        internal string TrackTitle => music.clip == null ? "" : usesDefaultTrack ? "Тихая смена" : music.clip.name;

        internal GameAudio(Transform owner)
        {
            if (UnityEngine.Object.FindFirstObjectByType<AudioListener>() == null)
                owner.gameObject.AddComponent<AudioListener>();

            MusicEnabled = PlayerPrefs.GetInt(MusicEnabledPreference, 1) != 0;
            tracks = Resources.LoadAll<AudioClip>("Audio/Music");
            if (tracks.Length > 0)
            {
                Array.Sort(tracks, (first, second) => StringComparer.OrdinalIgnoreCase.Compare(first.name, second.name));
            }
            else
            {
                var clip = Resources.Load<AudioClip>("Audio/RoomLoop");
                if (clip != null)
                {
                    tracks = new[] { clip };
                    usesDefaultTrack = true;
                }
            }

            music = CreateSource(owner, "Music", PlayerPrefs.GetInt(MusicPreference, 28));
            music.clip = tracks.Length > 0 ? tracks[0] : null;
            music.loop = true;
            effects = CreateSource(owner, "Effects", PlayerPrefs.GetInt(EffectsPreference, 65));
            menuClick = Resources.Load<AudioClip>("Audio/MenuClick");
            notification = Resources.Load<AudioClip>("Audio/Message");

#if !UNITY_WEBGL || UNITY_EDITOR
            StartMusic();
#endif
        }

        private static AudioSource CreateSource(Transform parent, string name, int volume)
        {
            var channel = new GameObject(name, typeof(AudioSource));
            channel.transform.SetParent(parent, false);

            AudioSource source = channel.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = Mathf.Clamp01(volume / 100f);
            return source;
        }

        internal void StartMusic()
        {
            if (!MusicEnabled || startedTrack || music.clip == null)
                return;

            music.Play();
            startedTrack = true;
        }

        internal void ToggleMusic()
        {
            if (TrackCount == 0)
                return;

            MusicEnabled = !MusicEnabled;
            if (!MusicEnabled)
                music.Pause();
            else if (startedTrack)
                music.UnPause();
            else
                StartMusic();

            PlayerPrefs.SetInt(MusicEnabledPreference, MusicEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        internal void StepTrack(int direction)
        {
            if (TrackCount < 2)
                return;

            trackIndex = (trackIndex + Math.Sign(direction) + TrackCount) % TrackCount;
            music.Stop();
            music.clip = tracks[trackIndex];
            startedTrack = false;
            StartMusic();
        }

        internal void PlayClick()
        {
            if (menuClick != null && effects.volume > 0)
                effects.PlayOneShot(menuClick);
        }

        internal void PlayNotification()
        {
            if (notification != null && effects.volume > 0)
                effects.PlayOneShot(notification);
        }

        internal void SetEffectsVolume(int volume) => SetVolume(effects, EffectsPreference, volume);
        internal void SetMusicVolume(int volume) => SetVolume(music, MusicPreference, volume);

        private void SetVolume(AudioSource source, string preference, int volume)
        {
            int value = Mathf.Clamp(volume, 0, 100);
            source.volume = value / 100f;
            PlayerPrefs.SetInt(preference, value);
            settingsChanged = true;
        }

        internal void SaveSettings()
        {
            if (!settingsChanged)
                return;

            PlayerPrefs.Save();
            settingsChanged = false;
        }
    }
}

