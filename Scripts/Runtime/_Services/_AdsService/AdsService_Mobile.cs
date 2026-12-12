using System;
using UnityEngine;

namespace _Services._AdsService {
    /// <summary>
    /// Дефолтная заглушка рекламного сервиса для мобильных платформ до подключения реального SDK.
    /// </summary>
    public class AdsService_Mobile : IAdsService {
        public event Action OnAdStart;
        public event Action OnResumeToGameAfterAd;

        public void Initialize() {
            Debug.Log("[AdsService_Mobile] Initialized (default stub).");
        }

        public void ShowInterstitial(AdPlacementType placementType, Action onAdClosed) {
            OnAdStart?.Invoke();
            OnResumeToGameAfterAd?.Invoke();
            onAdClosed?.Invoke();
        }

        public void ShowRewarded(Action onRewardGranted, Action onAdClosed) {
            onRewardGranted?.Invoke();
            onAdClosed?.Invoke();
        }

        public void ShowPreloader(Action onAdClosed) {
            onAdClosed?.Invoke();
        }
    }
}
