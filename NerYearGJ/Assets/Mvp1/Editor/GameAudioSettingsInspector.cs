using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NewYearHustle
{
    [CustomEditor(typeof(GameAudioSettings))]
    internal sealed class GameAudioSettingsInspector : Editor
    {
        private const string AudioFolder = "Assets/Mvp1/Resources/Audio";
        private const string MusicFolder = AudioFolder + "/Music/";
        private const string SettingsPath = AudioFolder + "/AudioManager.asset";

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

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("1 — исходная громкость, 0 — выключить. Общие ползунки игры применяются поверх этих уровней.",
                MessageType.Info);
            if (GUILayout.Button("Обновить список из проекта"))
                RefreshClips((GameAudioSettings)target);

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

                EditorGUILayout.Slider(level.FindPropertyRelative("gain"), 0, 2, new GUIContent(label, clip.name));
            }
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
