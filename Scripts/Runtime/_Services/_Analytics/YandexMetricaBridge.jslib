var YandexMetricaBridgePlugin = {
    $yandexMetricaBridge: {
        findCounterId: function () {
            if (typeof window === 'undefined') return 0;
            if (window.yandexMetricaCounterId) {
                return window.yandexMetricaCounterId;
            }
            if (window.metricaCounterId) {
                return window.metricaCounterId;
            }
            if (typeof window.Ya !== 'undefined' && window.Ya._metrika && window.Ya._metrika.counters) {
                var keys = Object.keys(window.Ya._metrika.counters);
                if (keys.length > 0) return parseInt(keys[0], 10) || 0;
            }
            return 0;
        },

        parseParams: function (paramsJson) {
            if (!paramsJson || paramsJson.length === 0) return undefined;
            try {
                return JSON.parse(paramsJson);
            } catch (e) {
                console.warn('[YandexMetricaBridge] Failed to parse params JSON:', e);
                return undefined;
            }
        },

        sendGoal: function (counterId, eventName, paramsJson) {
            if (typeof window === 'undefined' || !eventName) return;

            var targetCounterId = counterId || yandexMetricaBridge.findCounterId();
            var parsedParams = yandexMetricaBridge.parseParams(paramsJson);

            // 1. Try window.ym standard function
            if (typeof window.ym === 'function') {
                try {
                    if (targetCounterId) {
                        if (parsedParams !== undefined) {
                            window.ym(targetCounterId, 'reachGoal', eventName, parsedParams);
                        } else {
                            window.ym(targetCounterId, 'reachGoal', eventName);
                        }
                        return;
                    } else {
                        if (parsedParams !== undefined) {
                            window.ym('reachGoal', eventName, parsedParams);
                        } else {
                            window.ym('reachGoal', eventName);
                        }
                        return;
                    }
                } catch (e) {
                    console.error('[YandexMetricaBridge] Error calling window.ym reachGoal:', e);
                }
            }

            // 2. Fallback to Ya.Metrika / yaCounterXXXXX
            if (targetCounterId) {
                var yaCounterName = 'yaCounter' + targetCounterId;
                if (typeof window[yaCounterName] !== 'undefined' && typeof window[yaCounterName].reachGoal === 'function') {
                    try {
                        if (parsedParams !== undefined) {
                            window[yaCounterName].reachGoal(eventName, parsedParams);
                        } else {
                            window[yaCounterName].reachGoal(eventName);
                        }
                        return;
                    } catch (e) {
                        console.error('[YandexMetricaBridge] Error calling ' + yaCounterName + '.reachGoal:', e);
                    }
                }
            }

            console.warn('[YandexMetricaBridge] Yandex Metrika is not initialized (ym or counter not found). Goal:', eventName, parsedParams);
        },

        sendParams: function (counterId, eventName, paramsJson) {
            if (typeof window === 'undefined' || !eventName) return;

            var targetCounterId = counterId || yandexMetricaBridge.findCounterId();
            var parsedParams = yandexMetricaBridge.parseParams(paramsJson);
            var payload = {};
            payload[eventName] = parsedParams !== undefined ? parsedParams : true;

            // 1. Try window.ym standard function
            if (typeof window.ym === 'function') {
                try {
                    if (targetCounterId) {
                        window.ym(targetCounterId, 'params', payload);
                        return;
                    } else {
                        window.ym('params', payload);
                        return;
                    }
                } catch (e) {
                    console.error('[YandexMetricaBridge] Error calling window.ym params:', e);
                }
            }

            // 2. Fallback to Ya.Metrika / yaCounterXXXXX
            if (targetCounterId) {
                var yaCounterName = 'yaCounter' + targetCounterId;
                if (typeof window[yaCounterName] !== 'undefined' && typeof window[yaCounterName].params === 'function') {
                    try {
                        window[yaCounterName].params(payload);
                        return;
                    } catch (e) {
                        console.error('[YandexMetricaBridge] Error calling ' + yaCounterName + '.params:', e);
                    }
                }
            }

            console.warn('[YandexMetricaBridge] Yandex Metrika is not initialized (ym or counter not found). Params:', payload);
        }
    },

    YandexMetricaBridge_ReachGoal: function (counterId, eventNamePtr, paramsJsonPtr) {
        var eventName = UTF8ToString(eventNamePtr);
        var paramsJson = paramsJsonPtr ? UTF8ToString(paramsJsonPtr) : '';
        try {
            yandexMetricaBridge.sendGoal(counterId, eventName, paramsJson);
        } catch (e) {
            console.error('[YandexMetricaBridge] ReachGoal error:', e);
        }
    },

    YandexMetricaBridge_SendParams: function (counterId, eventNamePtr, paramsJsonPtr) {
        var eventName = UTF8ToString(eventNamePtr);
        var paramsJson = paramsJsonPtr ? UTF8ToString(paramsJsonPtr) : '';
        try {
            yandexMetricaBridge.sendParams(counterId, eventName, paramsJson);
        } catch (e) {
            console.error('[YandexMetricaBridge] SendParams error:', e);
        }
    }
};

autoAddDeps(YandexMetricaBridgePlugin, '$yandexMetricaBridge');
mergeInto(LibraryManager.library, YandexMetricaBridgePlugin);
