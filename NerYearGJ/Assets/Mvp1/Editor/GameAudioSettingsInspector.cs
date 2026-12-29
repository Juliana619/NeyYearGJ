using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NewYearHustle
{
    [CustomEditor(typeof(GameAudioSettings))]
    internal sealed class GameAudioSettingsInspector : Editor
    {
        private const string AudioFolder = "Assets/Mvp1/Resources/Audio";
        private const string MusicFolder = AudioFolder + "/Music/";
        private const string SettingsPath = AudioFolder + "/AudioManager.asset";
        private const float MaxGain = 2f;
        private static readonly GUIContent Listen = new("Слушать", "Прослушать с текущей громкостью");
        private static readonly GUIContent Stop = new("Стоп", "Остановить прослушивание");
        private static GameAudioSettingsInspector activePreview;

        private static readonly Dictionary<string, string> EffectLabels = new(StringComparer.Ordinal)
        {
            ["677861__el_boss__ui-button-click"] = "Нажатие на кнопку",
            ["dooropen"] = "Открытие холодильника",
            ["doorclose"] = "Закрытие холодильника",
            ["kuritsa--nejnoe-rasscheplenie"] = "Перекус",
            ["make-up-the-bed"] = "Шорох постели",
            ["computer-boot-background-sound"] = "Приближение к компьютеру",
            ["Three-Quick-Wooden-Message-Taps"] = "Получение идеи",
            ["478285__joao_janz__finger-tap-2_5"] = "Перемещение предмета",
            ["Ascending-Chime-Task-Success-Tone"] = "Успешное объединение",
            ["Bubbly-Pop-Incoming-Chat-Message"] = "Неверное объединение",
            ["352175__inspectorj__dropping-wood-l"] = "Удаление предмета",
            ["Uplifting-Chime-For-Completed-Task"] = "Выполненная задача",
            ["email-notification-inbox-whisper"] = "Просроченная задача",
            ["Calm-Duo-Marimba-App-Notification"] = "Входящее сообщение",
            ["soft"] = "Сохранение фотографии",
            ["shut-down-the-computer"] = "Завершение рабочего дня",
            ["slow-careful-step"] = "Шаги",
            ["refrigerator-running"] = "Гул холодильника",
            ["cat-purr-3d-surround-sound"] = "Мурлыканье кота",
            ["Solstice-Five-Note-Completion-Chime"] = "Входящий звонок"
        };

        private readonly Dictionary<AudioClip, string> musicLabels = new();
        private Scene previewScene;
        private AudioSource previewSource;
        private AudioClip previewClip;

        [MenuItem("Tools/" + GameIdentity.Name + "/Аудиоменеджер")]
        private static void Open()
        {
            var settings = AssetDatabase.LoadAssetAtPath<GameAudioSettings>(SettingsPath);
            if (settings == null)
            {
                settings = CreateInstance<GameAudioSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            RefreshClips(settings);
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }

        private void OnEnable()
        {
            var credits = Resources.Load<MusicTrackCredits>(MusicTrackCredits.ResourcePath);
            if (credits == null)
                return;

            foreach (var entry in credits.Entries)
            {
                if (entry.Clip != null && !string.IsNullOrEmpty(entry.Title))
                    musicLabels[entry.Clip] = string.IsNullOrEmpty(entry.Artist)
                        ? entry.Title : $"{entry.Title} — {entry.Artist}";
            }
        }

        private void OnDisable() => StopPreview();

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("«Слушать» проигрывает клип с уровнем ползунка. 1 — исходный уровень, 0 — тишина. " +
                "В игре дополнительно учитывается общая громкость.", MessageType.Info);
            if (GUILayout.Button("Обновить список из проекта"))
            {
                StopPreview();
                RefreshClips((GameAudioSettings)target);
            }

            serializedObject.Update();
            DrawLevels("Звуки", serializedObject.FindProperty("effects"), isMusic: false);
            DrawLevels("Музыка", serializedObject.FindProperty("music"), isMusic: true);
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawLevels(string heading, SerializedProperty levels, bool isMusic)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(heading, EditorStyles.boldLabel);
            for (int i = 0; i < levels.arraySize; i++)
            {
                SerializedProperty level = levels.GetArrayElementAtIndex(i);
                var clip = level.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
                if (clip == null)
                    continue;

                string label;
                if (isMusic)
                    label = musicLabels.TryGetValue(clip, out string song) ? song
                        : clip.name == "RoomLoop" ? "Тихая смена" : clip.name;
                else
                    label = EffectLabels.TryGetValue(clip.name, out string effect) ? effect : clip.name;

                var gain = level.FindPropertyRelative("gain");
                bool listening = previewClip == clip;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.Slider(gain, 0, MaxGain, new GUIContent(label, clip.name));
                    if (listening)
                        SetPreviewGain(gain.floatValue);

                    if (GUILayout.Button(listening ? Stop : Listen, GUILayout.Width(70)))
                    {
                        if (listening)
                            StopPreview();
                        else
                            PlayPreview(clip, gain.floatValue);
                    }
                }
            }
        }

        private void PlayPreview(AudioClip clip, float gain)
        {
            if (activePreview != null)
                activePreview.StopPreview();

            previewScene = EditorSceneManager.NewPreviewScene();
            var host = EditorUtility.CreateGameObjectWithHideFlags("Audio Manager Preview", HideFlags.HideAndDontSave,
                typeof(AudioSource));
            SceneManager.MoveGameObjectToScene(host, previewScene);
            if (!UnityEngine.Object.FindObjectsByType<AudioListener>()
                    .Any(listener => listener.isActiveAndEnabled))
                host.AddComponent<AudioListener>();

            previewSource = host.GetComponent<AudioSource>();
            previewSource.playOnAwake = false;
            previewSource.spatialBlend = 0f;
            previewSource.bypassListenerEffects = true;
            previewSource.bypassReverbZones = true;
            previewClip = clip;
            activePreview = this;

            SetPreviewGain(gain);
            // AudioSource.volume is limited to 1. The one-shot scale gives the slider room up to 2.
            previewSource.PlayOneShot(clip, MaxGain);
            EditorApplication.update += PollPreview;
            EditorApplication.playModeStateChanged += StopPreviewOnPlayModeChange;
            AssemblyReloadEvents.beforeAssemblyReload += StopPreview;
            Repaint();
        }

        private void SetPreviewGain(float gain)
        {
            float volume = Mathf.Clamp01(gain / MaxGain);
            if (!Mathf.Approximately(previewSource.volume, volume))
                previewSource.volume = volume;
        }

        private void PollPreview()
        {
            if (previewClip == null || previewSource == null
                || (!previewSource.isPlaying && previewClip.loadState != AudioDataLoadState.Loading))
                StopPreview();
        }

        private void StopPreviewOnPlayModeChange(PlayModeStateChange _) => StopPreview();

        private void StopPreview()
        {
            if (activePreview != this)
                return;

            EditorApplication.update -= PollPreview;
            EditorApplication.playModeStateChanged -= StopPreviewOnPlayModeChange;
            AssemblyReloadEvents.beforeAssemblyReload -= StopPreview;

            if (previewSource != null)
            {
                previewSource.Stop();
                DestroyImmediate(previewSource.gameObject);
            }
            if (previewScene.IsValid())
                EditorSceneManager.ClosePreviewScene(previewScene);

            activePreview = null;
            previewClip = null;
            previewSource = null;
            previewScene = default;
            Repaint();
        }

        private static void RefreshClips(GameAudioSettings settings)
        {
            var effects = new List<AudioClip>();
            var music = new List<AudioClip>();
            var paths = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
            foreach (string path in paths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                    continue;

                bool isMusic = path.StartsWith(MusicFolder, StringComparison.OrdinalIgnoreCase)
                    || path.Equals(AudioFolder + "/RoomLoop.wav", StringComparison.OrdinalIgnoreCase);
                (isMusic ? music : effects).Add(clip);
            }

            var data = new SerializedObject(settings);
            SyncLevels(data.FindProperty("effects"), effects);
            SyncLevels(data.FindProperty("music"), music);
            if (data.ApplyModifiedProperties())
                AssetDatabase.SaveAssetIfDirty(settings);
        }

        private static void SyncLevels(SerializedProperty levels, List<AudioClip> clips)
        {
            var previous = new Dictionary<AudioClip, float>();
            for (int i = 0; i < levels.arraySize; i++)
            {
                SerializedProperty entry = levels.GetArrayElementAtIndex(i);
                var clip = entry.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
                if (clip != null)
                    previous[clip] = entry.FindPropertyRelative("gain").floatValue;
            }

            levels.arraySize = clips.Count;
            for (int i = 0; i < clips.Count; i++)
            {
                SerializedProperty entry = levels.GetArrayElementAtIndex(i);
                AudioClip clip = clips[i];
                entry.FindPropertyRelative("clip").objectReferenceValue = clip;
                entry.FindPropertyRelative("gain").floatValue = previous.TryGetValue(clip, out float value) ? value : 1f;
            }
        }
    }
}
