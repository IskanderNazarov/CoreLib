namespace _Services._Achievements {
    /// <summary>
    /// Дефолтная заглушка сервиса достижений для мобильных платформ.
    /// </summary>
    public class AchievementsService_Mobile : IAchievementsService {
        public bool IsSupported => false;

        public void Unlock(string achievementId) {
        }

        public void SetProgress(string achievementId, int progress) {
        }

        public bool Has(string achievementId) {
            return false;
        }

        public int GetProgress(string achievementId) {
            return 0;
        }

        public void ShowUI() {
        }
    }
}
