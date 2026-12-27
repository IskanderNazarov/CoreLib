using System;
using System.Collections.Generic;
using System.Globalization;
using _Services._AdsService;
using _Services._Localization;
using _Services._RemoteConfig;
#if GAMEPUSH
using GamePush;
#endif
using UnityEngine;
using UnityEngine.Serialization;

namespace _Data {
    
    // 1. Твой единый язык платформ
    public enum SupportedPlatform {
        Unknown,
        Yandex,
        VK,
        CrazyGames,
        Poki,
        GameDistribution,
        GamePix,
        Playgama,
        GameMonetize,
        Mobile,
        // Added in 1.3.1. Append only: values are serialized as ints.
        Lagged,
        Xiaomi,
        YouTube,
        MicrosoftStore,
        Samsung,
        GameSnacks,
        Facebook,
        Reddit,
        MSN
    }

    [Serializable]
    public class RemoteConfigOverrideEntry {
        [Tooltip("Remote Config key name to override for this platform.")]
        public string key = "";
        [Tooltip("Platform-specific default value stored as a string.")]
        public string defaultValue = "";
        [Tooltip("Optional note explaining why this platform uses a different default.")]
        [TextArea(1, 2)]
        public string comment = "";
    }

    [Serializable]
    public class PlatformConfig {
        public SupportedPlatform platform;
        public AdPlacementType allowedPlacements = AdPlacementType.All;
        public string leaderboardID;
        [Tooltip("Are ads available on this platform.")]
        public bool adsEnabled = true;
        [Tooltip("Are in-app purchases available on this platform.")]
        public bool iapEnabled = true;
        [Tooltip("Optional Remote Config default overrides applied only on this platform.")]
        public List<RemoteConfigOverrideEntry> remoteConfigOverrides = new List<RemoteConfigOverrideEntry>();
    }

    [Serializable]
    public class SdkFeaturesConfig {
        public SDK_Type sdkType;
        [Tooltip("Are ads available for this SDK type.")]
        public bool adsEnabled = true;
        [Tooltip("Are in-app purchases available for this SDK type.")]
        public bool iapEnabled = true;
        [Tooltip("Analytics provider used when this SDK type is active. Auto uses SDK default (or legacy UseDirectYandexMetricaBridge).")]
        public AnalyticsProviderType analyticsProvider = AnalyticsProviderType.Auto;
    }

    [Serializable]
    public class RemoteConfigDefaultEntry {
        [Tooltip("Remote Config key name (must be unique).")]
        public string key = "";
        [Tooltip("Default value stored as a string.")]
        public string defaultValue = "";
        [Tooltip("Optional note explaining what this key controls and its allowed values.")]
        [TextArea(1, 3)]
        public string comment = "";
    }

    [CreateAssetMenu(fileName = "ProjectSettings", menuName = "Data/ProjectSettings", order = 10)]
    public class ProjectSettings : ScriptableObject, IKeysStorage {
        
        [Header("SDK Selection")]
        public SDK_Type SDKType = SDK_Type.Playgama;
        //public string[] PublicKeysFor_GP;
        
        [Header("Ads Global Settings (Playgama Only)")]
        public int FirstInterstitialTime = 60;
        public int minimumDelayBetweenInterstitial = 60;

        [Header("Features Availability Config (Ads / IAP)")]
        [Tooltip("Ads / IAP availability per SDK type. A missing SDK type means everything is enabled.")]
        public List<SdkFeaturesConfig> sdkFeaturesConfigs = new List<SdkFeaturesConfig>();

        [FormerlySerializedAs("defaultAdConfig")]
        public PlatformConfig defaultConfig; // Если платформа не найдена
        [FormerlySerializedAs("platformAdConfigs")]
        public List<PlatformConfig> platformConfigs = new List<PlatformConfig>();
        
        public LocalesSettings LocalesSettings;

        [Header("Analytics Settings")]
        [Tooltip("Legacy fallback (used only when SdkFeaturesConfig.analyticsProvider is Auto). Configure per-SDK analytics in Sdk Features Configs above.")]
        public bool UseDirectYandexMetricaBridge = false;
        [Tooltip("Optional custom Yandex Metrika Counter ID (leave 0 to use window.yandexMetricaCounterId or auto-detected).")]
        public long YandexMetricaCounterId = 0;

        [Header("Editor Live Events Testing")]
        [Tooltip("Controls how live events behave when running inside Unity Editor.")]
        public EditorEventMode EditorEventMode = EditorEventMode.Disabled;
        [Tooltip("Event ID used in Unity Editor when EditorEventMode is MockActiveEvent (e.g., halloween_2026, new_year_2027).")]
        public string EditorTestEventId = "";

        [Header("Remote Config Defaults")]
        [Tooltip("Default Remote Config key/value pairs (all values are strings).")]
        public List<RemoteConfigDefaultEntry> remoteConfigDefaults = new List<RemoteConfigDefaultEntry>();

        [NonSerialized] private Dictionary<string, object> _rcDefaultsCache;
        [NonSerialized] private List<string> _rcKeysCache;
        [NonSerialized] private Dictionary<string, object> _rcRuntimeOverrides;
        [NonSerialized] private SupportedPlatform _activePlatform = SupportedPlatform.Unknown;

        public SupportedPlatform ActiveRemoteConfigPlatform => _activePlatform;

        public bool HasRemoteConfigDefaults {
            get {
                if ((remoteConfigDefaults != null && remoteConfigDefaults.Count > 0) ||
                    (_rcRuntimeOverrides != null && _rcRuntimeOverrides.Count > 0)) {
                    return true;
                }

                if (platformConfigs != null) {
                    for (int i = 0; i < platformConfigs.Count; i++) {
                        var cfg = platformConfigs[i];
                        if (cfg?.remoteConfigOverrides != null && cfg.remoteConfigOverrides.Count > 0) {
                            return true;
                        }
                    }
                }

                return false;
            }
        }

        // Метод для быстрого получения конфига
        public PlatformConfig GetAdConfig(SupportedPlatform currentPlatform) {
            var config = platformConfigs.Find(c => c.platform == currentPlatform);
            return config ?? defaultConfig;
        }

        private SdkFeaturesConfig GetSdkFeatures(SDK_Type sdkType) {
            return sdkFeaturesConfigs.Find(c => c.sdkType == sdkType);
        }

        /// <summary>Ads are available only if enabled for both the current SDK type and the platform.</summary>
        public bool IsAdsEnabled(SupportedPlatform currentPlatform) {
            var sdk = GetSdkFeatures(SDKType);
            var platform = GetAdConfig(currentPlatform);
            return (sdk == null || sdk.adsEnabled) && (platform == null || platform.adsEnabled);
        }

        /// <summary>In-app purchases are available only if enabled for both the current SDK type and the platform.</summary>
        public bool IsIapEnabled(SupportedPlatform currentPlatform) {
            var sdk = GetSdkFeatures(SDKType);
            var platform = GetAdConfig(currentPlatform);
            return (sdk == null || sdk.iapEnabled) && (platform == null || platform.iapEnabled);
        }

        /// <summary>
        /// Resolves the analytics provider for the currently active SDKType.
        /// Falls back to legacy UseDirectYandexMetricaBridge or SDK defaults when set to Auto.
        /// </summary>
        public AnalyticsProviderType GetAnalyticsProvider() {
            var sdk = GetSdkFeatures(SDKType);
            if (sdk != null && sdk.analyticsProvider != AnalyticsProviderType.Auto) {
                return sdk.analyticsProvider;
            }

            if (UseDirectYandexMetricaBridge) {
                return AnalyticsProviderType.YandexMetricaDirect;
            }

            return SDKType switch {
                SDK_Type.Playgama => AnalyticsProviderType.Playgama,
                SDK_Type.GamePush => AnalyticsProviderType.GamePush,
                SDK_Type.Mobile => AnalyticsProviderType.Console,
                _ => AnalyticsProviderType.None
            };
        }

        #region IKeysStorage (Remote Config Defaults)

        public List<string> GetAllKeys() {
            EnsureRemoteConfigCache();
            return new List<string>(_rcKeysCache);
        }

        public Dictionary<string, object> GetDefaultValues() {
            EnsureRemoteConfigCache();
            return new Dictionary<string, object>(_rcDefaultsCache);
        }

        public T GetDefaultValue<T>(string key) {
            if (string.IsNullOrWhiteSpace(key)) {
                return default;
            }

            EnsureRemoteConfigCache();

            if (!_rcDefaultsCache.TryGetValue(key, out var value) &&
                !_rcDefaultsCache.TryGetValue(key.Trim(), out value)) {
                return default;
            }

            if (value is T tValue) {
                return tValue;
            }

            if (value is string str && TryConvertString(str, out T converted)) {
                return converted;
            }

            return default;
        }

        public void TryToAddDefaultValue(string key, object value) {
            if (string.IsNullOrWhiteSpace(key)) {
                Debug.LogWarning("[ProjectSettings] Ignored TryToAddDefaultValue with empty key.");
                return;
            }

            var normalizedKey = key.Trim();
            _rcRuntimeOverrides ??= new Dictionary<string, object>();
            _rcRuntimeOverrides[normalizedKey] = value ?? string.Empty;
            InvalidateRemoteConfigCache();
        }

        public void ClearRuntimeRemoteConfigOverrides() {
            _rcRuntimeOverrides?.Clear();
            InvalidateRemoteConfigCache();
        }

        public bool HasRemoteConfigKey(string key) {
            if (string.IsNullOrWhiteSpace(key)) {
                return false;
            }

            EnsureRemoteConfigCache();
            return _rcDefaultsCache.ContainsKey(key) || _rcDefaultsCache.ContainsKey(key.Trim());
        }

        public string GetRemoteConfigDefaultString(string key, string fallback = "") {
            if (string.IsNullOrWhiteSpace(key)) {
                return fallback;
            }

            EnsureRemoteConfigCache();
            if (_rcDefaultsCache.TryGetValue(key, out var value) ||
                _rcDefaultsCache.TryGetValue(key.Trim(), out value)) {
                return value?.ToString() ?? fallback;
            }

            return fallback;
        }

        public void SetRemoteConfigPlatform(SupportedPlatform platform) {
            if (_activePlatform == platform) {
                return;
            }

            _activePlatform = platform;
            InvalidateRemoteConfigCache();
        }

        public Dictionary<string, object> GetDefaultValuesForPlatform(SupportedPlatform platform) {
            return BuildDefaultsDictionary(platform, logWarnings: false);
        }

        public string GetRemoteConfigDefaultString(string key, SupportedPlatform platform, string fallback = "") {
            if (string.IsNullOrWhiteSpace(key)) {
                return fallback;
            }

            var values = BuildDefaultsDictionary(platform, logWarnings: false);
            if (values.TryGetValue(key, out var value) ||
                values.TryGetValue(key.Trim(), out value)) {
                return value?.ToString() ?? fallback;
            }

            return fallback;
        }

        public void InvalidateRemoteConfigCache() {
            _rcDefaultsCache = null;
            _rcKeysCache = null;
        }

        private void EnsureRemoteConfigCache() {
            if (_rcDefaultsCache != null && _rcKeysCache != null) {
                return;
            }

            _rcDefaultsCache = BuildDefaultsDictionary(_activePlatform, logWarnings: true);
            _rcKeysCache = new List<string>(_rcDefaultsCache.Keys);
        }

        private Dictionary<string, object> BuildDefaultsDictionary(SupportedPlatform platform, bool logWarnings) {
            var result = new Dictionary<string, object>();
            var duplicateGlobalKeys = logWarnings ? new HashSet<string>() : null;

            // 1. Global defaults
            if (remoteConfigDefaults != null) {
                for (int i = 0; i < remoteConfigDefaults.Count; i++) {
                    var entry = remoteConfigDefaults[i];
                    if (entry == null || string.IsNullOrWhiteSpace(entry.key)) {
                        continue;
                    }

                    var trimmedKey = entry.key.Trim();
                    if (result.ContainsKey(trimmedKey)) {
                        if (logWarnings && duplicateGlobalKeys.Add(trimmedKey)) {
                            Debug.LogWarning($"[ProjectSettings] Duplicate Remote Config key '{trimmedKey}' at index {i}. Keeping the first value.");
                        }
                        continue;
                    }

                    result.Add(trimmedKey, entry.defaultValue ?? string.Empty);
                }
            }

            // 2. Platform-specific overrides
            if (platform != SupportedPlatform.Unknown && platformConfigs != null) {
                var platformConfig = platformConfigs.Find(c => c != null && c.platform == platform);
                if (platformConfig?.remoteConfigOverrides != null) {
                    var seenOverrideKeys = new HashSet<string>();
                    var duplicateOverrideKeys = logWarnings ? new HashSet<string>() : null;

                    for (int i = 0; i < platformConfig.remoteConfigOverrides.Count; i++) {
                        var entry = platformConfig.remoteConfigOverrides[i];
                        if (entry == null || string.IsNullOrWhiteSpace(entry.key)) {
                            continue;
                        }

                        var trimmedKey = entry.key.Trim();
                        if (!seenOverrideKeys.Add(trimmedKey)) {
                            if (logWarnings && duplicateOverrideKeys.Add(trimmedKey)) {
                                Debug.LogWarning($"[ProjectSettings] Duplicate Remote Config override '{trimmedKey}' on platform '{platform}' at index {i}. Keeping the first override.");
                            }
                            continue;
                        }

                        result[trimmedKey] = entry.defaultValue ?? string.Empty;
                    }
                }
            }

            // 3. Runtime overrides (highest local priority; never mutates asset)
            if (_rcRuntimeOverrides != null) {
                foreach (var kv in _rcRuntimeOverrides) {
                    result[kv.Key] = kv.Value ?? string.Empty;
                }
            }

            return result;
        }

        private static bool TryConvertString<T>(string str, out T result) {
            result = default;
            var targetType = typeof(T);

            if (targetType == typeof(int) && int.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out var intVal)) {
                result = (T)(object)intVal;
                return true;
            }

            if (targetType == typeof(long) && long.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out var longVal)) {
                result = (T)(object)longVal;
                return true;
            }

            if (targetType == typeof(float) && float.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out var floatVal)) {
                result = (T)(object)floatVal;
                return true;
            }

            if (targetType == typeof(bool)) {
                if (bool.TryParse(str, out var boolVal)) {
                    result = (T)(object)boolVal;
                    return true;
                }

                if (int.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out var boolInt)) {
                    result = (T)(object)(boolInt != 0);
                    return true;
                }
            }

            return false;
        }

        #endregion

        private void OnEnable() {
            _activePlatform = SupportedPlatform.Unknown;
            InvalidateRemoteConfigCache();
        }

#if UNITY_EDITOR
        private void OnValidate() {
            InvalidateRemoteConfigCache();

            if (sdkFeaturesConfigs == null) {
                sdkFeaturesConfigs = new List<SdkFeaturesConfig>();
            }

            foreach (SDK_Type type in Enum.GetValues(typeof(SDK_Type))) {
                if (!sdkFeaturesConfigs.Exists(c => c.sdkType == type)) {
                    sdkFeaturesConfigs.Add(new SdkFeaturesConfig { sdkType = type });
                }
            }
        }
#endif
    }
    
    public enum SDK_Type {
        Playgama, 
        GamePush,
        Mobile
    }

    public enum AnalyticsProviderType {
        Auto = 0,
        YandexMetricaDirect = 1,
        GamePush = 2,
        Playgama = 3,
        Console = 4,
        None = 5
    }

    public enum EditorEventMode {
        Disabled,
        MockActiveEvent
    }
}
