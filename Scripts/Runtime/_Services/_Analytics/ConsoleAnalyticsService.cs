using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _Services._Analytics {
    /// <summary>
    /// Логирует цели и аналитические события в консоль Unity для отладки в редакторе.
    /// </summary>
    public class ConsoleAnalyticsService : IAnalyticsService {
        private const string Prefix = "[Analytics]";

        public void LogGoal(string goalId, Dictionary<string, object> parameters = null) {
            if (string.IsNullOrWhiteSpace(goalId)) return;
            Debug.Log($"{Prefix} GOAL: {goalId}{FormatParams(parameters)}");
        }

        public void LogGoal(string goalPrefix, int step, Dictionary<string, object> parameters = null) {
            if (string.IsNullOrWhiteSpace(goalPrefix)) return;
            Debug.Log($"{Prefix} GOAL: {goalPrefix}_{step}{FormatParams(parameters)}");
        }

        public void LogEvent(string eventName) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            Debug.Log($"{Prefix} EVENT: {eventName}");
        }

        public void LogEvent(string eventName, Dictionary<string, object> parameters) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            Debug.Log($"{Prefix} EVENT: {eventName}{FormatParams(parameters)}");
        }

        [Obsolete("Use LogGoal(...) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        public void LogEvent(string eventName, string value) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            Debug.Log($"{Prefix} EVENT (legacy): {eventName} | value={value}");
        }

        [Obsolete("Use LogGoal(prefix, step) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        public void LogEvent(string eventName, int value) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            Debug.Log($"{Prefix} EVENT (legacy): {eventName} | value={value}");
        }

        private static string FormatParams(Dictionary<string, object> parameters) {
            if (parameters == null || parameters.Count == 0) return string.Empty;
            string joined = string.Join(", ", parameters.Select(kvp => $"{kvp.Key}={kvp.Value}"));
            return $" | {joined}";
        }
    }
}
