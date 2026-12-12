using System;

namespace _Services._Leaderboards {
    /// <summary>
    /// Дефолтная заглушка сервиса лидербордов для мобильных платформ.
    /// </summary>
    public class LeaderboardService_Mobile : ILeaderboardService {
        public bool IsInitialized => false;
        public bool IsPlayerAuthorized => false;

#pragma warning disable 0067
        public event Action OnInitialized;
#pragma warning restore 0067

        public void SetPlayerScore(string leaderboardName, int score, Action<bool> onComplete) {
            onComplete?.Invoke(false);
        }

        public void ShowNativeLeaderboard(string leaderboardName, Action<bool> onComplete) {
            onComplete?.Invoke(false);
        }

        public void GetLeaderboardEntries(string leaderboardName, Action<LeaderboardData> onSuccess, Action<string> onError) {
            onError?.Invoke("LeaderboardService_Mobile: not implemented.");
        }

        public void AuthorizePlayer(Action<bool> onComplete) {
            onComplete?.Invoke(false);
        }
    }
}
