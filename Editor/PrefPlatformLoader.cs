using System;
using System.Globalization;
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEngine;

namespace PlayerPrefsEditor.Window
{
    /// <summary>
    /// Loads all PlayerPrefs keys from platform-specific storage and provides shared pref-write helpers.
    /// Windows reads from the registry; macOS converts the binary plist to XML via plutil.
    /// </summary>
    internal static class PrefPlatformLoader
    {
        /// <summary>
        /// Clears the store and reloads all keys from platform storage.
        /// Returns an error message string, or null on success.
        /// </summary>
        public static string Load(PrefStore store)
        {
            store.Clear();

#if UNITY_EDITOR_WIN
            return LoadFromWindowsRegistry(store);
#elif UNITY_EDITOR_OSX
            return LoadFromMacPlist(store);
#else
            return "Key enumeration is not supported on this platform. Add keys manually.";
#endif
        }

        /// <summary>Writes a pref value for any type via the correct PlayerPrefs API.</summary>
        public static void ApplyPrefWrite(string key, string rawValue, PrefType type)
        {
            switch (type)
            {
                case PrefType.Int:
                    PlayerPrefs.SetInt(key, int.TryParse(rawValue, out var iv) ? iv : 0);
                    break;
                case PrefType.Float:
                    PlayerPrefs.SetFloat(key,
                        float.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var fv)
                        ? fv : 0f);
                    break;
                default:
                    PlayerPrefs.SetString(key, rawValue ?? string.Empty);
                    break;
            }
        }

        /// <summary>Reads the current live value from PlayerPrefs as a raw string.</summary>
        public static string ReadCurrentRawValue(string key, PrefType type) =>
            type switch
            {
                PrefType.Int   => PlayerPrefs.GetInt(key).ToString(),
                PrefType.Float => PlayerPrefs.GetFloat(key).ToString("G"),
                _              => PlayerPrefs.GetString(key),
            };

#if UNITY_EDITOR_WIN
        private static string LoadFromWindowsRegistry(PrefStore store)
        {
            try
            {
                var regPath = $@"Software\Unity\UnityEditor\{PlayerSettings.companyName}\{PlayerSettings.productName}";
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(regPath);
                if (key == null) return "No registry key found for this project.";

                foreach (var valueName in key.GetValueNames())
                {
                    var cleanKey = StripRegistryHash(valueName);
                    var rawObj   = key.GetValue(valueName);
                    PrefType type; string rawVal;

                    switch (rawObj)
                    {
                        case int i:
                            if (PlayerPrefs.HasKey(cleanKey))
                            {
                                var  fv  = PlayerPrefs.GetFloat(cleanKey, float.MinValue);
                                bool isF = fv != float.MinValue
                                           && BitConverter.ToSingle(BitConverter.GetBytes(i), 0) == fv;
                                if (isF) { type = PrefType.Float; rawVal = fv.ToString("G"); }
                                else     { type = PrefType.Int;   rawVal = PlayerPrefs.GetInt(cleanKey).ToString(); }
                            }
                            else { type = PrefType.Int; rawVal = i.ToString(); }
                            break;

                        case long l:
                            if (PlayerPrefs.HasKey(cleanKey))
                            {
                                var  fv  = PlayerPrefs.GetFloat(cleanKey, float.MinValue);
                                bool isF = fv != float.MinValue
                                           && (float)BitConverter.Int64BitsToDouble(l) == fv;
                                if (isF) { type = PrefType.Float; rawVal = fv.ToString("G"); }
                                else     { type = PrefType.Int;   rawVal = l.ToString(); }
                            }
                            else { type = PrefType.Int; rawVal = l.ToString(); }
                            break;

                        case byte[] bytes:
                            type   = PrefType.String;
                            rawVal = System.Text.Encoding.UTF8.GetString(bytes).TrimEnd('\0');
                            break;

                        default:
                            type   = PrefType.String;
                            rawVal = rawObj?.ToString() ?? string.Empty;
                            break;
                    }

                    store.Add(new PrefEntry { Key = cleanKey, RawValue = rawVal, Type = type });
                }
                return null;
            }
            catch (Exception ex) { return $"Registry error: {ex.Message}"; }
        }

        private static string StripRegistryHash(string name)
        {
            var idx = name.LastIndexOf("_h", StringComparison.Ordinal);
            if (idx >= 0 && long.TryParse(name.Substring(idx + 2), out _))
                return name.Substring(0, idx);
            return name;
        }
#endif

#if UNITY_EDITOR_OSX
        private static string LoadFromMacPlist(PrefStore store)
        {
            try
            {
                var plistName = $"unity.{PlayerSettings.companyName}.{PlayerSettings.productName}.plist";
                var plistPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Library", "Preferences", plistName);

                if (!File.Exists(plistPath))
                    return $"Plist not found: {plistPath}";

                var xmlPath = Path.GetTempFileName();
                var proc = new System.Diagnostics.Process
                {
                    StartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName               = "plutil",
                        Arguments              = $"-convert xml1 -o \"{xmlPath}\" \"{plistPath}\"",
                        UseShellExecute        = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError  = true,
                        CreateNoWindow         = true,
                    }
                };
                proc.Start();
                proc.WaitForExit();
                ParsePlistXml(store, xmlPath);
                File.Delete(xmlPath);
                return null;
            }
            catch (Exception ex) { return $"Plist error: {ex.Message}"; }
        }

        private static void ParsePlistXml(PrefStore store, string xmlPath)
        {
            var doc = new XmlDocument();
            doc.Load(xmlPath);
            var dict = doc.SelectSingleNode("//dict");
            if (dict == null) return;

            var ch = dict.ChildNodes;
            for (int i = 0; i + 1 < ch.Count; i += 2)
            {
                var kn = ch[i]; var vn = ch[i + 1];
                if (kn?.Name != "key") continue;
                var key = kn.InnerText;
                PrefType type; string rawVal;
                switch (vn?.Name)
                {
                    case "integer": type = PrefType.Int;    rawVal = PlayerPrefs.GetInt(key).ToString();      break;
                    case "real":    type = PrefType.Float;  rawVal = PlayerPrefs.GetFloat(key).ToString("G"); break;
                    default:        type = PrefType.String; rawVal = PlayerPrefs.GetString(key);              break;
                }
                store.Add(new PrefEntry { Key = key, RawValue = rawVal, Type = type });
            }
        }
#endif
    }
}
