using System;

namespace _Services._Social {
    /// <summary>
    /// Дефолтная заглушка сервиса оценки приложения для мобильных платформ.
    /// </summary>
    public class RatingService_Mobile : IRatingService {
        public bool IsReviewSupported() {
            return false;
        }

        public void RequestNativeReview(Action<bool> onComplete = null) {
            onComplete?.Invoke(false);
        }
    }
}
