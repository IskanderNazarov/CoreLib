using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Services._Analytics {
    /// <summary>
    /// Позволяет отправлять события сразу нескольким провайдерам аналитики с защитой от исключений.
    /// </summary>
    public class CompositeAnalyticsService : IAnalyticsService {
        private readonly List<IAnalyticsService> _services;

        public CompositeAnalyticsService(params IAnalyticsService[] services) {
            _services = new List<IAnalyticsService>();
            if (services == null) return;

            for (int i = 0; i < services.Length; i++) {
                if (services[i] != null) {
                    _services.Add(services[i]);
                }
            }
        }

        public void LogGoal(string goalId, Dictionary<string, object> parameters = null) {
            for (int i = 0; i < _services.Count; i++) {
                try {
                    _services[i].LogGoal(goalId, parameters);
                } catch (Exception ex) {
                    Debug.LogError($"[CompositeAnalyticsService] LogGoal('{goalId}') failed in {_services[i].GetType().Name}: {ex.Message}");
                }
            }
        }

        public void LogGoal(string goalPrefix, int step, Dictionary<string, object> parameters = null) {
            for (int i = 0; i < _services.Count; i++) {
                try {
                    _services[i].LogGoal(goalPrefix, step, parameters);
                } catch (Exception ex) {
                    Debug.LogError($"[CompositeAnalyticsService] LogGoal('{goalPrefix}', {step}) failed in {_services[i].GetType().Name}: {ex.Message}");
                }
            }
        }

        public void LogEvent(string eventName) {
            for (int i = 0; i < _services.Count; i++) {
                try {
                    _services[i].LogEvent(eventName);
                } catch (Exception ex) {
                    Debug.LogError($"[CompositeAnalyticsService] LogEvent('{eventName}') failed in {_services[i].GetType().Name}: {ex.Message}");
                }
            }
        }

        public void LogEvent(string eventName, Dictionary<string, object> parameters) {
            for (int i = 0; i < _services.Count; i++) {
                try {
                    _services[i].LogEvent(eventName, parameters);
                } catch (Exception ex) {
                    Debug.LogError($"[CompositeAnalyticsService] LogEvent('{eventName}', params) failed in {_services[i].GetType().Name}: {ex.Message}");
                }
            }
        }

#pragma warning disable 0618
        [Obsolete("Use LogGoal(...) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        public void LogEvent(string eventName, string value) {
            for (int i = 0; i < _services.Count; i++) {
                try {
                    _services[i].LogEvent(eventName, value);
                } catch (Exception ex) {
                    Debug.LogError($"[CompositeAnalyticsService] LogEvent('{eventName}', '{value}') failed in {_services[i].GetType().Name}: {ex.Message}");
                }
            }
        }

        [Obsolete("Use LogGoal(prefix, step) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        public void LogEvent(string eventName, int value) {
            for (int i = 0; i < _services.Count; i++) {
                try {
                    _services[i].LogEvent(eventName, value);
                } catch (Exception ex) {
                    Debug.LogError($"[CompositeAnalyticsService] LogEvent('{eventName}', {value}) failed in {_services[i].GetType().Name}: {ex.Message}");
                }
            }
        }
#pragma warning restore 0618
    }
}
