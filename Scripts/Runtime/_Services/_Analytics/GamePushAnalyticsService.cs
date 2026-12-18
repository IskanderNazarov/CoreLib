#if GAMEPUSH
using System;
using System.Collections.Generic;
using GamePush;
using UnityEngine;

namespace _Services._Analytics {
    /// <summary>
    /// Реализация аналитики для GamePush.
    /// - LogGoal(...) -> GP_Analytics.Goal(...) (цели для воронок и конверсий).
    /// - LogEvent(name, Dictionary) -> не отправляется в GP_Analytics.Goal, чтобы не создавать мусорные цели.
    ///   Для отправки структурированных событий в Яндекс.Метрику используйте UseDirectYandexMetricaBridge.
    /// </summary>
    public class GamePushAnalyticsService : IAnalyticsService {
        public void LogGoal(string goalId, Dictionary<string, object> parameters = null) {
            if (string.IsNullOrWhiteSpace(goalId)) return;
            SafeGoal(goalId, "");
        }

        public void LogGoal(string goalPrefix, int step, Dictionary<string, object> parameters = null) {
            if (string.IsNullOrWhiteSpace(goalPrefix)) return;
            SafeGoal(goalPrefix, step);
        }

        public void LogEvent(string eventName) {
            // Legacy compatibility: old projects may call LogEvent("game_started") expecting a GP goal.
            if (string.IsNullOrWhiteSpace(eventName)) return;
            SafeGoal(eventName, "");
        }

        public void LogEvent(string eventName, Dictionary<string, object> parameters) {
            // Intentionally no-op: GP_Analytics.Goal does not support structured dictionaries
            // and concatenating key-value pairs produces unusable goal identifiers in Yandex Metrika.
        }

        [Obsolete("Use LogGoal(...) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        public void LogEvent(string eventName, string value) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            SafeGoal(eventName, value ?? "");
        }

        [Obsolete("Use LogGoal(prefix, step) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        public void LogEvent(string eventName, int value) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            SafeGoal(eventName, value);
        }

        private static void SafeGoal(string eventName, string value) {
            try {
                GP_Analytics.Goal(eventName, value);
            } catch (Exception ex) {
                Debug.LogWarning($"[GamePushAnalyticsService] Failed to send goal '{eventName}': {ex.Message}");
            }
        }

        private static void SafeGoal(string eventName, int value) {
            try {
                GP_Analytics.Goal(eventName, value);
            } catch (Exception ex) {
                Debug.LogWarning($"[GamePushAnalyticsService] Failed to send goal '{eventName}' ({value}): {ex.Message}");
            }
        }
    }
}
#endif
