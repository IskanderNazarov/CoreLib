using System;
using System.Collections.Generic;
using _Services._AdsService;
using _Services._Localization;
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
    public class PlatformConfig {
        public SupportedPlatform platform;
        public AdPlacementType allowedPlacements = AdPlacementType.All;
        public string leaderboardID;
        [Tooltip("Are ads available on this platform.")]
        public bool adsEnabled = true;
        [Tooltip("Are in-app purchases available on this platform.")]
        public bool iapEnabled = true;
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

    [CreateAssetMenu(fileName = "ProjectSettings", menuName = "Data/ProjectSettings", order = 10)]
    public class ProjectSettings : ScriptableObject {
        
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

#if UNITY_EDITOR
        private void OnValidate() {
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
