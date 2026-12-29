using System.Collections.Generic;
using UnityEngine;

namespace NewYearHustle
{
    internal enum GameSound
    {
        Click,
        FridgeOpen,
        FridgeClose,
        Bite,
        Bedding,
        MonitorZoom,
        ItemDrawn,
        ItemPlaced,
        MergeSucceeded,
        MergeRejected,
        Trash,
        OrderDelivered,
        Deadline,
        Message,
        PictureSaved,
        EndWorkday
    }

    internal sealed class GameAudio
    {
        private const string EffectsPreference = "NewYearHustle.EffectsVolume";
        private const string MusicPreference = "NewYearHustle.MusicVolume";
        private const int DefaultVolume = 50;
        private const float StepGain = 0.9f;

        private readonly GameAudioSettings tuning;
        private readonly AudioSource effects;
        private readonly AudioSource footsteps;
        private readonly FadingSound fridge;
        private readonly FadingSound cat;
        private readonly FadingSound roomActivity;
        private readonly FadingSound call;
        private readonly Dictionary<GameSound, (AudioClip Clip, float Gain)> sounds;
        private bool alternateStep;
        private bool settingsChanged;

        internal int EffectsVolume => Mathf.RoundToInt(effects.volume * 100);
        internal int MusicVolume => Playlist.Volume;
        internal MusicPlaylist Playlist { get; }

        internal GameAudio(Transform owner)
        {
            if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null)
                owner.gameObject.AddComponent<AudioListener>();

            tuning = Resources.Load<GameAudioSettings>(GameAudioSettings.ResourcePath);
            var music = CreateSource(owner, "Music", PlayerPrefs.GetInt(MusicPreference, DefaultVolume));
            Playlist = new MusicPlaylist(music, tuning);
            effects = CreateSource(owner, "Effects", PlayerPrefs.GetInt(EffectsPreference, DefaultVolume));
            footsteps = CreateSource(owner, "Footsteps", 0);
            footsteps.clip = Load("slow-careful-step");
            fridge = new FadingSound(CreateSource(owner, "Refrigerator", 0), tuning, Load("refrigerator-running"), 0.36f, loop: true);
            cat = new FadingSound(CreateSource(owner, "Cat Purr", 0), tuning, Load("cat-purr-3d-surround-sound"), 0.6f, loop: true);
            roomActivity = new FadingSound(CreateSource(owner, "Room Activity", 0), tuning);
            call = new FadingSound(CreateSource(owner, "Incoming Call", 0), tuning,
                Load("Solstice-Five-Note-Completion-Chime"), 0.24f, loop: true);
            sounds = new()
            {
                [GameSound.Click] = (Load("677861__el_boss__ui-button-click"), 0.55f),
                [GameSound.FridgeOpen] = (Load("dooropen"), 0.58f),
                [GameSound.FridgeClose] = (Load("doorclose"), 0.43f),
                [GameSound.Bite] = (Load("kuritsa--nejnoe-rasscheplenie"), 0.58f),
                [GameSound.Bedding] = (Load("make-up-the-bed"), 0.54f),
                [GameSound.MonitorZoom] = (Load("computer-boot-background-sound"), 0.62f),
                [GameSound.ItemDrawn] = (Load("Three-Quick-Wooden-Message-Taps"), 0.35f),
                [GameSound.ItemPlaced] = (Load("478285__joao_janz__finger-tap-2_5"), 0.95f),
                [GameSound.MergeSucceeded] = (Load("Ascending-Chime-Task-Success-Tone"), 0.36f),
                [GameSound.MergeRejected] = (Load("Bubbly-Pop-Incoming-Chat-Message"), 0.21f),
                [GameSound.Trash] = (Load("352175__inspectorj__dropping-wood-l"), 0.45f),
                [GameSound.OrderDelivered] = (Load("Uplifting-Chime-For-Completed-Task"), 0.51f),
                [GameSound.Deadline] = (Load("email-notification-inbox-whisper"), 0.33f),
                [GameSound.Message] = (Load("Calm-Duo-Marimba-App-Notification"), 0.36f),
                [GameSound.PictureSaved] = (Load("soft"), 0.76f),
                [GameSound.EndWorkday] = (Load("shut-down-the-computer"), 0.63f)
            };

#if !UNITY_WEBGL || UNITY_EDITOR
            StartMusic();
#endif
        }

        private static AudioClip Load(string name) => Resources.Load<AudioClip>($"Audio/{name}");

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

        internal void StartMusic() => Playlist.Start();

        internal void Play(GameSound sound)
        {
            var (clip, gain) = sounds[sound];
            float volume = gain * (tuning?.EffectGain(clip) ?? 1f);
            if (clip != null && effects.volume > 0 && volume > 0)
                effects.PlayOneShot(clip, volume);
        }

        internal void PlayClick() => Play(GameSound.Click);

        internal void PlayFootstep()
        {
            if (footsteps.clip == null || effects.volume <= 0)
                return;

            footsteps.pitch = alternateStep ? 1.06f : 0.96f;
            alternateStep = !alternateStep;
            UpdateFootstepVolume();
            if (footsteps.volume > 0)
                footsteps.Play();
        }

        internal void PlayRoomActivity(GameSound sound)
        {
            var (clip, gain) = sounds[sound];
            roomActivity.Play(clip, gain);
        }

        internal void SetFridgeRunning(bool isOpen) => fridge.SetActive(isOpen);
        internal void SetCatPurring(bool isPetting) => cat.SetActive(isPetting);

        internal void StopRoomSounds()
        {
            fridge.SetActive(false);
            cat.SetActive(false);
            roomActivity.SetActive(false);
            footsteps.Stop();
        }

        internal void Tick(float seconds, bool gameplay, bool incomingCall, float ringPan)
        {
            Playlist.Tick();
            call.SetActive(incomingCall);
            call.SetPan(ringPan);
            float volume = effects.volume;
            fridge.Tick(seconds, volume, gameplay);
            cat.Tick(seconds, volume, gameplay);
            roomActivity.Tick(seconds, volume, gameplay);
            call.Tick(seconds, volume, gameplay);
        }

        internal void SetEffectsVolume(int volume)
        {
            effects.volume = SetVolumePreference(EffectsPreference, volume);
            UpdateFootstepVolume();
        }

        internal void SetMusicVolume(int volume) => Playlist.SetVolume(SetVolumePreference(MusicPreference, volume));

        private void UpdateFootstepVolume() =>
            footsteps.volume = Mathf.Clamp01(effects.volume * StepGain * (tuning?.EffectGain(footsteps.clip) ?? 1f));

        private float SetVolumePreference(string preference, int volume)
        {
            int value = Mathf.Clamp(volume, 0, 100);
            PlayerPrefs.SetInt(preference, value);
            settingsChanged = true;
            return value / 100f;
        }

        internal void SaveSettings()
        {
            if (!settingsChanged)
                return;

            PlayerPrefs.Save();
            settingsChanged = false;
        }

        private sealed class FadingSound
        {
            private const float FadeSeconds = 0.14f;
            private readonly AudioSource source;
            private readonly GameAudioSettings tuning;
            private float gain;
            private float level;
            private bool requested;
            private bool started;

            internal FadingSound(AudioSource source, GameAudioSettings tuning, AudioClip clip = null, float gain = 0,
                bool loop = false)
            {
                this.source = source;
                this.tuning = tuning;
                this.gain = gain;
                source.clip = clip;
                source.loop = loop;
            }

            internal void SetActive(bool active) => requested = active;

            internal void SetPan(float pan) => source.panStereo = pan;

            internal void Play(AudioClip clip, float gain)
            {
                source.Stop();
                source.clip = clip;
                this.gain = gain;
                level = 0;
                requested = true;
                started = false;
            }

            internal void Tick(float seconds, float volume, bool gameplay)
            {
                float mix = volume * gain * (tuning?.EffectGain(source.clip) ?? 1f);
                bool active = requested && gameplay && mix > 0 && source.clip != null;
                level = Mathf.MoveTowards(level, active ? 1 : 0, seconds / FadeSeconds);
                source.volume = Mathf.Clamp01(mix * level);
                if (active && !started)
                {
                    source.Play();
                    started = true;
                }
                else if (!active && level <= 0 && started)
                {
                    source.Stop();
                    started = false;
                }
            }
        }
    }
}

