using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace _Services._Analytics {
    /// <summary>
    /// Sends analytics directly to Yandex Metrika via WebGL jslib bridge:
    /// - LogGoal(...) -> ym(counterId, 'reachGoal', goalId, params)
    /// - LogEvent(...) -> ym(counterId, 'params', { [eventName]: params })
    /// </summary>
    public class YandexMetricaAnalyticsService : IAnalyticsService {
        private readonly long _counterId;

#if !UNITY_EDITOR && UNITY_WEBGL
        [DllImport("__Internal")]
        private static extern void YandexMetricaBridge_ReachGoal(double counterId, string eventName, string paramsJson);

        [DllImport("__Internal")]
        private static extern void YandexMetricaBridge_SendParams(double counterId, string eventName, string paramsJson);
#endif

        public YandexMetricaAnalyticsService(long counterId = 0) {
            _counterId = counterId;
        }

        public void LogGoal(string goalId, Dictionary<string, object> parameters = null) {
            if (string.IsNullOrWhiteSpace(goalId)) return;
            SendGoal(goalId, SerializeParams(parameters));
        }

        public void LogGoal(string goalPrefix, int step, Dictionary<string, object> parameters = null) {
            if (string.IsNullOrWhiteSpace(goalPrefix)) return;
            LogGoal($"{goalPrefix}_{step}", parameters);
        }

        public void LogEvent(string eventName) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            SendParams(eventName, null);
        }

        public void LogEvent(string eventName, Dictionary<string, object> parameters) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            SendParams(eventName, SerializeParams(parameters));
        }

        [Obsolete("Use LogGoal(...) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        public void LogEvent(string eventName, string value) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            if (string.IsNullOrEmpty(value)) {
                SendParams(eventName, null);
            } else {
                var dict = new Dictionary<string, object> { { "value", value } };
                SendParams(eventName, SerializeParams(dict));
            }
        }

        [Obsolete("Use LogGoal(prefix, step) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        public void LogEvent(string eventName, int value) {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            var dict = new Dictionary<string, object> { { "value", value } };
            SendParams(eventName, SerializeParams(dict));
        }

        private void SendGoal(string goalId, string paramsJson) {
#if !UNITY_EDITOR && UNITY_WEBGL
            try {
                YandexMetricaBridge_ReachGoal(_counterId, goalId, paramsJson ?? string.Empty);
            } catch (Exception ex) {
                Debug.LogError($"[YandexMetricaAnalyticsService] Failed to send goal '{goalId}': {ex.Message}");
            }
#else
            Debug.Log($"[YandexMetrica (Simulated)] GOAL: {goalId} | Params: {paramsJson ?? "none"} (CounterId: {_counterId})");
#endif
        }

        private void SendParams(string eventName, string paramsJson) {
#if !UNITY_EDITOR && UNITY_WEBGL
            try {
                YandexMetricaBridge_SendParams(_counterId, eventName, paramsJson ?? string.Empty);
            } catch (Exception ex) {
                Debug.LogError($"[YandexMetricaAnalyticsService] Failed to send params '{eventName}': {ex.Message}");
            }
#else
            Debug.Log($"[YandexMetrica (Simulated)] EVENT: {eventName} | Params: {paramsJson ?? "none"} (CounterId: {_counterId})");
#endif
        }

        private static string SerializeParams(Dictionary<string, object> parameters) {
            if (parameters == null || parameters.Count == 0) return null;

            var sb = new StringBuilder();
            sb.Append("{");
            bool first = true;
            foreach (var kvp in parameters) {
                if (string.IsNullOrEmpty(kvp.Key)) continue;
                if (!first) sb.Append(",");
                first = false;

                sb.Append("\"").Append(EscapeJson(kvp.Key)).Append("\":");
                if (kvp.Value == null) {
                    sb.Append("null");
                } else if (kvp.Value is string s) {
                    sb.Append("\"").Append(EscapeJson(s)).Append("\"");
                } else if (kvp.Value is bool b) {
                    sb.Append(b ? "true" : "false");
                } else if (kvp.Value is int || kvp.Value is long || kvp.Value is short || kvp.Value is byte ||
                           kvp.Value is float || kvp.Value is double || kvp.Value is decimal) {
                    sb.Append(Convert.ToString(kvp.Value, System.Globalization.CultureInfo.InvariantCulture));
                } else {
                    sb.Append("\"").Append(EscapeJson(kvp.Value.ToString())).Append("\"");
                }
            }
            sb.Append("}");
            return first ? null : sb.ToString();
        }

        private static string EscapeJson(string str) {
            if (string.IsNullOrEmpty(str)) return "";
            return str
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");
        }
    }
}
