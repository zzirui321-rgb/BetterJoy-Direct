using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Resources;

namespace BetterJoyForCemu {
    public sealed class UiTextCatalog {
        public static readonly string[] RequiredKeys = {
            "WindowTitle", "WaitingInitial", "DriverChecking", "Player", "Disconnected", "Locate",
            "ConnectBluetooth", "TestXbox", "ThirdParty", "Calibrate", "GuideTab",
            "LogTab", "AdvancedTab", "GuideBody", "SaveRestart", "AutoReconnect", "StartInTray",
            "Exit", "TrayHint", "WaitingStatus", "ConnectedStatus", "DriverUnavailable",
            "DriverReady", "DriverReadyNoShortcuts", "LanguageName", "LanguageAuto", "SettingSaveError",
            "SteamShortcutsToggle", "GyroModeLabel", "GyroOff",
            "GyroLeftStick", "GyroRightStick", "GyroMouse", "DriverInstallTitle",
            "DriverInstallPrompt", "DriverInstallerMissing", "DriverInstallFailed",
            "DriverRestartRequired", "DriverInstallRetryFailed",
            "ButtonLayoutXbox", "ButtonLayoutNintendo", "ButtonLayoutCustom",
            "ButtonLayoutHintXbox", "ButtonLayoutHintNintendo", "ButtonLayoutHintCustom",
            "ProjectIdentity", "VideoLink", "UpdateGuide", "CheckUpdatesAtStartup", "CheckUpdates", "UpdateChecking", "UpdateAvailable", "UpdateRetry", "UpdateTrayHint", "UpdateCurrent", "UpdateLocalNewer", "UpdateFailed", "UpdateVersions", "UpdateInstructions", "UpdateAssetMissing", "UpdateOpenPrompt", "OpenPageFailed"
        };

        // Every language is one embedded resource, Strings\<language>_<REGION>.resx
        // (for example Strings\en_US.resx). Adding a language means adding one more .resx
        // file to the project; no code has to change.
        private const string ResourcePrefix = "BetterJoyForCemu.Strings.";
        private const string ResourceSuffix = ".resources";
        public const string FallbackCode = "en-US";

        private static readonly Assembly Source = typeof(UiTextCatalog).Assembly;
        private static string[] available;

        private readonly IDictionary<string, string> values;

        public string Code { get; private set; }

        public string this[string key] {
            get {
                string value;
                return values.TryGetValue(key, out value) ? value : key;
            }
        }

        private UiTextCatalog(string code, IDictionary<string, string> values) {
            Code = code;
            this.values = values;
        }

        public const string AutoCode = "auto";

        // Language codes that ship in this build, for example "en-US" and "zh-CN".
        public static IList<string> AvailableCodes {
            get {
                if (available == null) {
                    available = Source.GetManifestResourceNames()
                        .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal) && n.EndsWith(ResourceSuffix, StringComparison.Ordinal))
                        .Select(n => n.Substring(ResourcePrefix.Length, n.Length - ResourcePrefix.Length - ResourceSuffix.Length).Replace('_', '-'))
                        .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                        .ToArray();
                }
                return available;
            }
        }

        // Resolves a configured language code to a catalog.
        // "auto" (or an empty value) follows the Windows display language. A language that is not
        // available falls back to another region of the same language (zh-TW -> zh-CN), then to English.
        public static UiTextCatalog ForCode(string code) {
            return ForCode(code, null);
        }

        public static UiTextCatalog ForCode(string code, CultureInfo systemCulture) {
            if (String.IsNullOrWhiteSpace(code) || code.Trim().Equals(AutoCode, StringComparison.OrdinalIgnoreCase))
                code = (systemCulture ?? CultureInfo.CurrentUICulture).Name;
            return Load(Match(code));
        }

        public static bool IsAuto(string code) {
            return String.IsNullOrWhiteSpace(code) || code.Trim().Equals(AutoCode, StringComparison.OrdinalIgnoreCase);
        }

        private static string Match(string code) {
            code = (code ?? String.Empty).Trim();
            if (code.Length == 0)
                return FallbackCode;
            IList<string> codes = AvailableCodes;
            string exact = codes.FirstOrDefault(c => c.Equals(code, StringComparison.OrdinalIgnoreCase));
            if (exact != null)
                return exact;
            string language = code.Split('-', '_')[0];
            if (language.Equals("zh", StringComparison.OrdinalIgnoreCase) && IsTraditionalChinese(code)) {
                string traditional = codes.FirstOrDefault(c => c.Equals("zh-TW", StringComparison.OrdinalIgnoreCase));
                if (traditional != null)
                    return traditional;
            }
            string sameLanguage = codes.FirstOrDefault(c => c.Split('-')[0].Equals(language, StringComparison.OrdinalIgnoreCase));
            return sameLanguage ?? FallbackCode;
        }

        // Traditional Chinese regions and script tags; every other zh-* code uses Simplified Chinese.
        private static bool IsTraditionalChinese(string code) {
            string upper = code.ToUpperInvariant();
            return upper.Contains("TW") || upper.Contains("HK") || upper.Contains("MO") || upper.Contains("HANT");
        }

        private static IDictionary<string, string> Read(string code) {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            string baseName = ResourcePrefix + code.Replace('-', '_');
            var manager = new ResourceManager(baseName, Source);
            ResourceSet set = manager.GetResourceSet(CultureInfo.InvariantCulture, true, false);
            if (set == null)
                return result;
            foreach (System.Collections.DictionaryEntry entry in set) {
                string value = entry.Value as string;
                if (value != null)
                    result[(string)entry.Key] = value;
            }
            return result;
        }

        // A key missing from a translation shows the English text instead of the key name.
        private static UiTextCatalog Load(string code) {
            IDictionary<string, string> texts = Read(code);
            if (!code.Equals(FallbackCode, StringComparison.OrdinalIgnoreCase)) {
                foreach (KeyValuePair<string, string> pair in Read(FallbackCode)) {
                    if (!texts.ContainsKey(pair.Key))
                        texts[pair.Key] = pair.Value;
                }
            }
            return new UiTextCatalog(code, texts);
        }

        // Name of this language written in itself, for the language drop-down.
        public static string NameOf(string code) {
            return Load(code)["LanguageName"];
        }

        public bool Contains(string key) {
            return values.ContainsKey(key);
        }
    }
}
