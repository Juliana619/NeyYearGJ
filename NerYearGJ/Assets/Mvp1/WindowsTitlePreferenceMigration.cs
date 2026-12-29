#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace NewYearHustle
{
    internal static class WindowsTitlePreferenceMigration
    {
        private const string PreviousName = "Новогодняя суета";
        private const string PreferencePrefix = "NewYearHustle.";
        private const string MigrationKey = PreferencePrefix + "TitlePreferencesImported";
        private const int NoMoreValues = 259;
        private const int QueryValueAccess = 1;
        private const uint StringValue = 1;
        private const uint BinaryValue = 3;
        private const uint IntegerValue = 4;
        private static readonly IntPtr CurrentUser = new IntPtr(unchecked((int)0x80000001));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void MigratePreferences()
        {
            if (Application.productName != GameIdentity.Name || PlayerPrefs.HasKey(MigrationKey))
                return;

#if UNITY_EDITOR_WIN
            const string scope = @"Software\Unity\UnityEditor";
#else
            const string scope = @"Software";
#endif
            if (RegOpenKeyEx(CurrentUser, $@"{scope}\{PreviousName}\{PreviousName}", 0, QueryValueAccess, out IntPtr key) != 0)
                return;

            try
            {
                if (ImportPreferences(key))
                    PlayerPrefs.SetInt(MigrationKey, 1);
                PlayerPrefs.Save();
            }
            finally
            {
                RegCloseKey(key);
            }
        }

        private static bool ImportPreferences(IntPtr key)
        {
            // The Windows limit is 16,383 characters plus the terminating null.
            var name = new StringBuilder(16384);
            bool complete = true;
            for (uint index = 0; ; index++)
            {
                uint nameLength = (uint)name.Capacity;
                int result = RegEnumValue(key, index, name, ref nameLength, IntPtr.Zero, out uint kind,
                    IntPtr.Zero, out uint dataLength);
                if (result != 0)
                    return result == NoMoreValues && complete;

                string storedName = name.ToString();
                if (storedName.StartsWith(PreferencePrefix, StringComparison.Ordinal))
                    complete &= ImportPreference(key, storedName, kind, dataLength);
            }
        }

        private static bool ImportPreference(IntPtr key, string storedName, uint kind, uint length)
        {
            // PlayerPrefs appends a Unity-generated suffix to its Windows registry names.
            int suffix = storedName.LastIndexOf("_h", StringComparison.Ordinal);
            string preference = suffix >= PreferencePrefix.Length && uint.TryParse(storedName.Substring(suffix + 2), out _)
                ? storedName.Substring(0, suffix) : storedName;
            if (PlayerPrefs.HasKey(preference) || kind is not (StringValue or BinaryValue or IntegerValue))
                return true;

            var data = new byte[length];
            if (RegQueryValueEx(key, storedName, IntPtr.Zero, out kind, data, ref length) != 0)
                return false;

            if (kind == IntegerValue && length == sizeof(int))
                PlayerPrefs.SetInt(preference, BitConverter.ToInt32(data, 0));
            else if (kind is StringValue or BinaryValue)
            {
                Encoding encoding = kind == StringValue ? Encoding.Unicode : Encoding.UTF8;
                PlayerPrefs.SetString(preference, encoding.GetString(data, 0, (int)length).TrimEnd('\0'));
            }

            return true;
        }

        [DllImport("advapi32.dll", EntryPoint = "RegOpenKeyExW", CharSet = CharSet.Unicode)]
        private static extern int RegOpenKeyEx(IntPtr root, string path, uint options, int access, out IntPtr key);

        [DllImport("advapi32.dll", EntryPoint = "RegEnumValueW", CharSet = CharSet.Unicode)]
        private static extern int RegEnumValue(IntPtr key, uint index, StringBuilder name, ref uint nameLength,
            IntPtr reserved, out uint kind, IntPtr data, out uint dataLength);

        [DllImport("advapi32.dll", EntryPoint = "RegQueryValueExW", CharSet = CharSet.Unicode)]
        private static extern int RegQueryValueEx(IntPtr key, string name, IntPtr reserved, out uint kind,
            [Out] byte[] data, ref uint dataLength);

        [DllImport("advapi32.dll")]
        private static extern int RegCloseKey(IntPtr key);
    }
}
#endif
