using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Services._Purchasing {
    /// <summary>
    /// Дефолтная заглушка сервиса покупок для мобильных платформ до подключения Unity IAP / сторов.
    /// </summary>
    public class Purchaser_Mobile : IPurchaser {
        public event Action<string, bool> OnPurchaseCompletedEvent;

        public bool IsAvailable => _isSupported;

        private bool _isSupported;

        public UniTask Initialize(bool isSupported) {
            _isSupported = isSupported;
            Debug.Log($"[Purchaser_Mobile] Initialized (default stub, isSupported={isSupported}).");
            return UniTask.CompletedTask;
        }

        public void BuyItem(string id) {
            Debug.LogWarning($"[Purchaser_Mobile] BuyItem('{id}') called on default stub.");
            OnPurchaseCompletedEvent?.Invoke(id, false);
        }

        public ProductInfo GetProdInfoByID(string id) {
            return new ProductInfo {
                id = id
            };
        }

        public void ConsumePurchase(string id) {
        }
    }
}
