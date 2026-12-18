#if PLAYGAMA && UNITY_WEBGL
using System;
using System.Collections.Generic;
using Playgama;
using UnityEngine;

namespace _Services._Analytics {
    /// <summary>
    /// Реализация аналитики для Playgama Bridge SDK (Bridge.analytics.Send).
    /// Передаёт стабильные имена событий в snake_case и плоский словарь параметров.
    /// Для LogGoal(prefix, step) значение step помещается в словарь ("value"), а не в имя события,
    /// согласно гайдлайнам Playgama Bridge.
    /// </summary>
    public class PlaygamaAnalyticsService : IAnalyticsService {
        public void LogGoal(string goalId, Dictionary<string, object> parameters = null) {
            if (string.IsNullOrWhiteSpace(goalId)) return;
            Send(goalId, parameters);
        }

        public void LogGoal(string goalPrefix, int step, Dictionary<string, object> parameters = null) {
            if (string.IsNullOrWhiteSpace(goalPrefix)) return;

            var payload = parameters != null
                ? new Dictionary<string, object>(parameters)
                : new Dictionary<string, object>(1);
            payload["value"] = step;

            Send(goalPrefix, payload);
        }

        public void LogEvent(string eventName) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            Send(eventName, null);
        }

        public void LogEvent(string eventName, Dictionary<string, object> parameters) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            Send(eventName, parameters);
        }

        [Obsolete("Use LogGoal(...) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        public void LogEvent(string eventName, string value) {
            if (string.IsNullOrWhiteSpace(eventName)) return;

            if (string.IsNullOrEmpty(value)) {
                Send(eventName, null);
            } else {
                Send(eventName, new Dictionary<string, object> { { "value", value } });
            }
        }

        [Obsolete("Use LogGoal(prefix, step) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        public void LogEvent(string eventName, int value) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            Send(eventName, new Dictionary<string, object> { { "value", value } });
        }

        private static void Send(string eventName, Dictionary<string, object> parameters) {
            try {
                if (Bridge.analytics == null) return;
                Bridge.analytics.Send(eventName, parameters);
            } catch (Exception ex) {
                Debug.LogWarning($"[PlaygamaAnalyticsService] Failed to send event '{eventName}': {ex.Message}");
            }
        }
    }
}
#endif
