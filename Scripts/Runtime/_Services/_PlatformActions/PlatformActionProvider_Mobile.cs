using _Data;
using UnityEngine;
using Zenject;

namespace _Services._PlatformActions {
    /// <summary>
    /// Дефолтный провайдер платформенных действий для мобильных устройств (Android / iOS).
    /// </summary>
    public class PlatformActionProvider_Mobile : IPlatformActionProvider {
        private readonly ProjectSettings _projectSettings;

        public PlatformConfig PlatformConfig { get; private set; }

        [Inject]
        public PlatformActionProvider_Mobile(ProjectSettings settings) {
            _projectSettings = settings;
        }

        public void Initialize() {
            PlatformConfig = _projectSettings != null ? _projectSettings.GetAdConfig(GetCurrentPlatform()) : null;
        }

        public SupportedPlatform GetCurrentPlatform() {
            return SupportedPlatform.Mobile;
        }

        public string GetISO() {
            return Application.systemLanguage switch {
                SystemLanguage.Russian => "ru",
                SystemLanguage.English => "en",
                SystemLanguage.Turkish => "tr",
                SystemLanguage.German => "de",
                SystemLanguage.French => "fr",
                SystemLanguage.Spanish => "es",
                SystemLanguage.Italian => "it",
                SystemLanguage.Portuguese => "pt",
                SystemLanguage.Ukrainian => "uk",
                SystemLanguage.Japanese => "ja",
                SystemLanguage.Korean => "ko",
                SystemLanguage.Chinese or SystemLanguage.ChineseSimplified => "zh",
                _ => "en"
            };
        }

        public void CallGameReadyAPI() {
        }

        public void CallGameplayStart() {
        }

        public void CallGameplayEnd() {
        }

        public void SetMinimalDelayForInterstitial() {
        }

        public bool IsRemoteConfigSupported() {
            return false;
        }
    }
}
