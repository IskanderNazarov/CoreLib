using System;
using Cysharp.Threading.Tasks;

namespace _Services._Events {
    /// <summary>
    /// Дефолтная заглушка сервиса живых событий для мобильных платформ.
    /// </summary>
    public class LiveEventsService_Mobile : ILiveEventsService {
#pragma warning disable 0067
        public event Action<string> OnEventStarted;
        public event Action<string> OnEventEnded;
        public event Action<string> OnEventJoined;
#pragma warning restore 0067

        public bool IsEventActive(string eventId) => false;
        public bool IsJoined(string eventId) => false;
        public TimeSpan GetTimeLeft(string eventId) => TimeSpan.Zero;
        public LiveEventData GetEventData(string eventId) => null;
        public LiveEventData[] GetAllActiveEvents() => Array.Empty<LiveEventData>();
        public UniTask<bool> JoinEventAsync(string eventId) => UniTask.FromResult(false);
    }
}
