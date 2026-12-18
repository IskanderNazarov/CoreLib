using System;
using System.Collections.Generic;

namespace _Services._Analytics {
    /// <summary>
    /// Абстракция для отправки аналитических событий и целевых конверсий.
    /// Разделяет:
    /// - LogGoal(...) — целевые события для воронок и конверсий (Яндекс.Метрика reachGoal / GamePush Goal).
    /// - LogEvent(...) — структурированные аналитические события с параметрами (Яндекс.Метрика params / Playgama Bridge.analytics.Send).
    /// </summary>
    public interface IAnalyticsService {
        /// <summary>
        /// Отправляет целевое событие для воронок и конверсий (например: "event_icon_click", "purchase_success").
        /// Идентификатор goalId передаётся в финальном виде без скрытых склеек.
        /// </summary>
        void LogGoal(string goalId, Dictionary<string, object> parameters = null);

        /// <summary>
        /// Отправляет целевое событие с числовым шагом: "{goalPrefix}_{step}" в Яндекс.Метрике/GamePush
        /// (например: LogGoal("level_complete", 30) -> "level_complete_30")
        /// и как стабильное событие goalPrefix с параметром "value": step в Playgama.
        /// </summary>
        void LogGoal(string goalPrefix, int step, Dictionary<string, object> parameters = null);

        /// <summary>
        /// Отправляет простое аналитическое событие (без параметров) в поток событий/параметров визита.
        /// Для целей воронок используйте LogGoal(...).
        /// </summary>
        void LogEvent(string eventName);

        /// <summary>
        /// Отправляет структурированное аналитическое событие со стабильным именем и словарём параметров.
        /// В Яндекс.Метрике уходит в параметры визита (ym('params', ...)), в Playgama — в Bridge.analytics.Send(...).
        /// </summary>
        void LogEvent(string eventName, Dictionary<string, object> parameters);

        /// <summary>
        /// [Legacy] Оставлено для обратной совместимости со старыми проектами.
        /// Используйте LogGoal(...) для целей воронок или LogEvent(name, Dictionary) для событий с параметрами.
        /// </summary>
        [Obsolete("Use LogGoal(...) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        void LogEvent(string eventName, string value);

        /// <summary>
        /// [Legacy] Оставлено для обратной совместимости со старыми проектами.
        /// Используйте LogGoal(prefix, step) для целей по уровням или LogEvent(name, Dictionary) для событий с параметрами.
        /// </summary>
        [Obsolete("Use LogGoal(prefix, step) for funnel goals or LogEvent(name, Dictionary<string, object>) for structured analytics events.")]
        void LogEvent(string eventName, int value);
    }
}
