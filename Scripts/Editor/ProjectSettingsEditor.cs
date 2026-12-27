using System;
using System.Collections.Generic;
using System.Text;
using _Services._AdsService;
using UnityEditor;
using UnityEngine;

namespace _Data.Editor {
    [CustomEditor(typeof(ProjectSettings))]
    public class ProjectSettingsEditor : UnityEditor.Editor {
        private const string PrefPrefix = "CoreLib.ProjectSettingsEditor.";

        private static readonly string[] KnownProperties = {
            "m_Script",
            "SDKType",
            "FirstInterstitialTime",
            "minimumDelayBetweenInterstitial",
            "sdkFeaturesConfigs",
            "defaultConfig",
            "platformConfigs",
            "LocalesSettings",
            "UseDirectYandexMetricaBridge",
            "YandexMetricaCounterId",
            "EditorEventMode",
            "EditorTestEventId",
            "remoteConfigDefaults"
        };

        private SerializedProperty _sdkTypeProp;
        private SerializedProperty _firstInterstitialProp;
        private SerializedProperty _minDelayInterstitialProp;
        private SerializedProperty _sdkFeaturesProp;
        private SerializedProperty _defaultConfigProp;
        private SerializedProperty _platformConfigsProp;
        private SerializedProperty _localesSettingsProp;
        private SerializedProperty _useDirectYandexBridgeProp;
        private SerializedProperty _yandexCounterIdProp;
        private SerializedProperty _editorEventModeProp;
        private SerializedProperty _editorTestEventIdProp;
        private SerializedProperty _remoteConfigDefaultsProp;

        private bool _foldoutSdk;
        private bool _foldoutAdsIap;
        private bool _foldoutPlatforms;
        private bool _foldoutAnalytics;
        private bool _foldoutRemoteConfig;
        private bool _foldoutEditorTesting;
        private bool _foldoutOther;

        private readonly Dictionary<int, bool> _expandedPlatforms = new Dictionary<int, bool>();
        private readonly Dictionary<int, PlatformOverrideDraft> _platformOverrideDrafts = new Dictionary<int, PlatformOverrideDraft>();

        private string _rcSearchQuery = "";
        private bool _rcShowIssuesOnly;
        private string _newRcKey = "";
        private string _newRcValue = "";
        private string _newRcComment = "";

        private GUIStyle _sectionBoxStyle;
        private GUIStyle _cardStyle;
        private GUIStyle _commentLabelStyle;
        private GUIStyle _badgeErrorStyle;
        private GUIStyle _badgeWarnStyle;
        private GUIStyle _badgeOkStyle;
        private bool _stylesInitialized;

        private void OnEnable() {
            _sdkTypeProp = serializedObject.FindProperty("SDKType");
            _firstInterstitialProp = serializedObject.FindProperty("FirstInterstitialTime");
            _minDelayInterstitialProp = serializedObject.FindProperty("minimumDelayBetweenInterstitial");
            _sdkFeaturesProp = serializedObject.FindProperty("sdkFeaturesConfigs");
            _defaultConfigProp = serializedObject.FindProperty("defaultConfig");
            _platformConfigsProp = serializedObject.FindProperty("platformConfigs");
            _localesSettingsProp = serializedObject.FindProperty("LocalesSettings");
            _useDirectYandexBridgeProp = serializedObject.FindProperty("UseDirectYandexMetricaBridge");
            _yandexCounterIdProp = serializedObject.FindProperty("YandexMetricaCounterId");
            _editorEventModeProp = serializedObject.FindProperty("EditorEventMode");
            _editorTestEventIdProp = serializedObject.FindProperty("EditorTestEventId");
            _remoteConfigDefaultsProp = serializedObject.FindProperty("remoteConfigDefaults");

            _foldoutSdk = EditorPrefs.GetBool(PrefPrefix + "SDK", true);
            _foldoutAdsIap = EditorPrefs.GetBool(PrefPrefix + "AdsIap", false);
            _foldoutPlatforms = EditorPrefs.GetBool(PrefPrefix + "Platforms", false);
            _foldoutAnalytics = EditorPrefs.GetBool(PrefPrefix + "Analytics", false);
            _foldoutRemoteConfig = EditorPrefs.GetBool(PrefPrefix + "RemoteConfig", true);
            _foldoutEditorTesting = EditorPrefs.GetBool(PrefPrefix + "EditorTesting", false);
            _foldoutOther = EditorPrefs.GetBool(PrefPrefix + "Other", false);
        }

        private void InitStyles() {
            if (_stylesInitialized) {
                return;
            }

            _sectionBoxStyle = new GUIStyle(EditorStyles.helpBox) {
                padding = new RectOffset(8, 8, 6, 8),
                margin = new RectOffset(0, 0, 2, 4)
            };

            _cardStyle = new GUIStyle(EditorStyles.helpBox) {
                padding = new RectOffset(6, 6, 4, 4),
                margin = new RectOffset(0, 0, 2, 2)
            };

            _commentLabelStyle = new GUIStyle(EditorStyles.miniLabel) {
                wordWrap = true
            };

            _badgeErrorStyle = CreateBadgeStyle(new Color(0.85f, 0.25f, 0.25f));
            _badgeWarnStyle = CreateBadgeStyle(new Color(0.85f, 0.62f, 0.15f));
            _badgeOkStyle = CreateBadgeStyle(new Color(0.25f, 0.68f, 0.35f));

            _stylesInitialized = true;
        }

        private static GUIStyle CreateBadgeStyle(Color textColor) {
            var style = new GUIStyle(EditorStyles.miniLabel) {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            style.normal.textColor = textColor;
            return style;
        }

        public override void OnInspectorGUI() {
            InitStyles();

            var settings = (ProjectSettings)target;
            serializedObject.Update();

            var rcValidation = ValidateRemoteConfig(_remoteConfigDefaultsProp);
            var globalDefaultsMap = BuildGlobalDefaultsMap(_remoteConfigDefaultsProp);
            var platformOverrideIndex = BuildPlatformOverridesIndex(_platformConfigsProp);
            var platformOverrideStats = ValidateAllPlatformOverrides(_platformConfigsProp, rcValidation.NormalizedKeys);
            var sdkDuplicateCount = CountDuplicateEnums(_sdkFeaturesProp, "sdkType");
            var platformDuplicateCount = CountDuplicateEnums(_platformConfigsProp, "platform");

            int totalErrors = rcValidation.ErrorCount + platformOverrideStats.ErrorCount;
            int totalWarnings = rcValidation.WarningCount + platformOverrideStats.WarningCount + sdkDuplicateCount + platformDuplicateCount;

            DrawHeaderSummary(settings, totalErrors, totalWarnings);

            DrawSection(
                "SDK & Localization",
                "SDK",
                ref _foldoutSdk,
                $"{settings.SDKType}",
                0,
                0,
                DrawSdkAndLocalizationSection);

            DrawSection(
                "Ads & IAP",
                "AdsIap",
                ref _foldoutAdsIap,
                $"{_sdkFeaturesProp.arraySize} SDK",
                0,
                sdkDuplicateCount,
                () => DrawAdsAndIapSection(sdkDuplicateCount));

            DrawSection(
                "Platforms",
                "Platforms",
                ref _foldoutPlatforms,
                platformOverrideStats.TotalOverrides > 0
                    ? $"{_platformConfigsProp.arraySize} platforms, {platformOverrideStats.TotalOverrides} RC ovr"
                    : $"{_platformConfigsProp.arraySize} platforms",
                platformOverrideStats.ErrorCount,
                platformDuplicateCount + platformOverrideStats.WarningCount,
                () => DrawPlatformsSection(platformDuplicateCount, globalDefaultsMap, rcValidation));

            DrawSection(
                "Analytics",
                "Analytics",
                ref _foldoutAnalytics,
                $"{settings.GetAnalyticsProvider()}",
                0,
                0,
                () => DrawAnalyticsSection(settings));

            DrawSection(
                "Remote Config Defaults",
                "RemoteConfig",
                ref _foldoutRemoteConfig,
                $"{_remoteConfigDefaultsProp.arraySize} keys",
                rcValidation.ErrorCount,
                rcValidation.WarningCount,
                () => DrawRemoteConfigSection(settings, rcValidation, platformOverrideIndex));

            DrawSection(
                "Editor Live Events Testing",
                "EditorTesting",
                ref _foldoutEditorTesting,
                $"{settings.EditorEventMode}",
                0,
                0,
                DrawEditorTestingSection);

            DrawOtherPropertiesIfAny();

            if (serializedObject.ApplyModifiedProperties()) {
                settings.InvalidateRemoteConfigCache();
            }
        }

        private void DrawHeaderSummary(ProjectSettings settings, int totalErrors, int totalWarnings) {
            using (new EditorGUILayout.VerticalScope(_sectionBoxStyle)) {
                using (new EditorGUILayout.HorizontalScope()) {
                    GUILayout.Label("Project Settings", EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();

                    if (totalErrors > 0) {
                        GUILayout.Label($"Errors: {totalErrors}", _badgeErrorStyle);
                    }
                    if (totalWarnings > 0) {
                        GUILayout.Space(6);
                        GUILayout.Label($"Warnings: {totalWarnings}", _badgeWarnStyle);
                    }
                    if (totalErrors == 0 && totalWarnings == 0) {
                        GUILayout.Label("Valid", _badgeOkStyle);
                    }
                }

                EditorGUILayout.LabelField(
                    $"SDK: {settings.SDKType}  |  Analytics: {settings.GetAnalyticsProvider()}  |  Platforms: {_platformConfigsProp.arraySize}  |  RC Keys: {_remoteConfigDefaultsProp.arraySize}",
                    EditorStyles.miniLabel);

                using (new EditorGUILayout.HorizontalScope()) {
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Expand All", EditorStyles.miniButtonLeft, GUILayout.Width(80))) {
                        SetAllFoldouts(true);
                    }
                    if (GUILayout.Button("Collapse All", EditorStyles.miniButtonRight, GUILayout.Width(85))) {
                        SetAllFoldouts(false);
                    }
                }
            }
        }

        private void SetAllFoldouts(bool expanded) {
            SetFoldout("SDK", ref _foldoutSdk, expanded);
            SetFoldout("AdsIap", ref _foldoutAdsIap, expanded);
            SetFoldout("Platforms", ref _foldoutPlatforms, expanded);
            SetFoldout("Analytics", ref _foldoutAnalytics, expanded);
            SetFoldout("RemoteConfig", ref _foldoutRemoteConfig, expanded);
            SetFoldout("EditorTesting", ref _foldoutEditorTesting, expanded);
            SetFoldout("Other", ref _foldoutOther, expanded);
        }

        private static void SetFoldout(string key, ref bool field, bool value) {
            field = value;
            EditorPrefs.SetBool(PrefPrefix + key, value);
        }

        private void DrawSection(
            string title,
            string prefKey,
            ref bool isExpanded,
            string summary,
            int errorCount,
            int warningCount,
            Action drawContent) {
            using (new EditorGUILayout.VerticalScope(_sectionBoxStyle)) {
                using (new EditorGUILayout.HorizontalScope()) {
                    bool nextExpanded = EditorGUILayout.Foldout(isExpanded, title, true, EditorStyles.foldoutHeader);
                    if (nextExpanded != isExpanded) {
                        SetFoldout(prefKey, ref isExpanded, nextExpanded);
                    }

                    GUILayout.FlexibleSpace();

                    if (!string.IsNullOrEmpty(summary)) {
                        GUILayout.Label(summary, EditorStyles.miniLabel);
                    }

                    if (errorCount > 0) {
                        GUILayout.Space(4);
                        GUILayout.Label($"[{errorCount} err]", _badgeErrorStyle);
                    }
                    if (warningCount > 0) {
                        GUILayout.Space(4);
                        GUILayout.Label($"[{warningCount} warn]", _badgeWarnStyle);
                    }
                }

                if (isExpanded) {
                    EditorGUILayout.Space(4);
                    drawContent();
                }
            }
        }

        private void DrawSdkAndLocalizationSection() {
            EditorGUILayout.PropertyField(_sdkTypeProp, new GUIContent("Active SDK Type"));
            EditorGUILayout.PropertyField(_localesSettingsProp, new GUIContent("Locales Settings"));
        }

        private void DrawAdsAndIapSection(int duplicateSdkCount) {
            EditorGUILayout.LabelField("Interstitial Timing (Playgama Only)", EditorStyles.miniBoldLabel);
            using (new EditorGUILayout.HorizontalScope()) {
                float oldLabelWidth = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 105f;
                EditorGUILayout.PropertyField(_firstInterstitialProp, new GUIContent("First Delay (s)"));
                GUILayout.Space(8);
                EditorGUILayout.PropertyField(_minDelayInterstitialProp, new GUIContent("Min Delay (s)"));
                EditorGUIUtility.labelWidth = oldLabelWidth;
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("SDK Features Matrix", EditorStyles.miniBoldLabel);

            if (duplicateSdkCount > 0) {
                EditorGUILayout.HelpBox($"Found {duplicateSdkCount} duplicate SDK_Type entry(s) in sdkFeaturesConfigs.", MessageType.Warning);
            }

            using (new EditorGUILayout.HorizontalScope()) {
                GUILayout.Label("SDK", EditorStyles.miniLabel, GUILayout.Width(85));
                GUILayout.Label("Ads", EditorStyles.miniLabel, GUILayout.Width(36));
                GUILayout.Label("IAP", EditorStyles.miniLabel, GUILayout.Width(36));
                GUILayout.Label("Analytics Provider", EditorStyles.miniLabel);
            }

            var seenSdk = new HashSet<int>();
            for (int i = 0; i < _sdkFeaturesProp.arraySize; i++) {
                var item = _sdkFeaturesProp.GetArrayElementAtIndex(i);
                var sdkProp = item.FindPropertyRelative("sdkType");
                var adsProp = item.FindPropertyRelative("adsEnabled");
                var iapProp = item.FindPropertyRelative("iapEnabled");
                var analyticsProp = item.FindPropertyRelative("analyticsProvider");

                bool isDup = !seenSdk.Add(sdkProp.enumValueIndex);
                Color prevBg = GUI.backgroundColor;
                if (isDup) {
                    GUI.backgroundColor = new Color(1f, 0.85f, 0.55f);
                }

                using (new EditorGUILayout.HorizontalScope(_cardStyle)) {
                    EditorGUILayout.PropertyField(sdkProp, GUIContent.none, GUILayout.Width(85));
                    GUILayout.Space(8);
                    EditorGUILayout.PropertyField(adsProp, GUIContent.none, GUILayout.Width(28));
                    GUILayout.Space(8);
                    EditorGUILayout.PropertyField(iapProp, GUIContent.none, GUILayout.Width(28));
                    GUILayout.Space(4);
                    EditorGUILayout.PropertyField(analyticsProp, GUIContent.none);
                }

                GUI.backgroundColor = prevBg;
            }
        }

        private void DrawPlatformsSection(
            int duplicatePlatformCount,
            Dictionary<string, string> globalDefaultsMap,
            RcValidationResult globalRcValidation) {
            if (_defaultConfigProp != null) {
                DrawPlatformCard(_defaultConfigProp, "Default Fallback Config", -1, false, globalDefaultsMap, globalRcValidation, out _);
            }

            EditorGUILayout.Space(4);

            using (new EditorGUILayout.HorizontalScope()) {
                EditorGUILayout.LabelField($"Platform Overrides ({_platformConfigsProp.arraySize})", EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("+ Add Platform", EditorStyles.miniButton, GUILayout.Width(100))) {
                    AddNextMissingPlatform();
                }
            }

            if (duplicatePlatformCount > 0) {
                EditorGUILayout.HelpBox($"Found {duplicatePlatformCount} duplicate platform override(s). Remove duplicates to avoid ambiguous behavior.", MessageType.Warning);
            }

            var seenPlatforms = new HashSet<int>();
            int indexToDelete = -1;

            for (int i = 0; i < _platformConfigsProp.arraySize; i++) {
                var item = _platformConfigsProp.GetArrayElementAtIndex(i);
                var platformProp = item.FindPropertyRelative("platform");
                bool isDup = !seenPlatforms.Add(platformProp.enumValueIndex);
                string title = Enum.GetName(typeof(SupportedPlatform), platformProp.enumValueIndex) ?? $"Index {i}";

                DrawPlatformCard(item, title, i, isDup, globalDefaultsMap, globalRcValidation, out bool deleteClicked);
                if (deleteClicked) {
                    indexToDelete = i;
                }
            }

            if (indexToDelete >= 0) {
                _platformConfigsProp.DeleteArrayElementAtIndex(indexToDelete);
                _expandedPlatforms.Clear();
                _platformOverrideDrafts.Clear();
            }
        }

        private void DrawPlatformCard(
            SerializedProperty prop,
            string title,
            int index,
            bool isDuplicate,
            Dictionary<string, string> globalDefaultsMap,
            RcValidationResult globalRcValidation,
            out bool deleteClicked) {
            deleteClicked = false;
            var adsProp = prop.FindPropertyRelative("adsEnabled");
            var iapProp = prop.FindPropertyRelative("iapEnabled");
            var placementsProp = prop.FindPropertyRelative("allowedPlacements");
            var lbProp = prop.FindPropertyRelative("leaderboardID");
            var overridesProp = index >= 0 ? prop.FindPropertyRelative("remoteConfigOverrides") : null;
            var overridesValidation = overridesProp != null
                ? ValidatePlatformOverrides(overridesProp, globalRcValidation.NormalizedKeys)
                : null;

            bool expanded = _expandedPlatforms.TryGetValue(index, out var val) && val;

            Color prevBg = GUI.backgroundColor;
            if (isDuplicate) {
                GUI.backgroundColor = new Color(1f, 0.85f, 0.55f);
            }

            using (new EditorGUILayout.VerticalScope(_cardStyle)) {
                using (new EditorGUILayout.HorizontalScope()) {
                    bool nextExpanded = EditorGUILayout.Foldout(expanded, title, true);
                    if (nextExpanded != expanded) {
                        _expandedPlatforms[index] = nextExpanded;
                        expanded = nextExpanded;
                    }

                    GUILayout.FlexibleSpace();

                    string flags = $"Ads:{(adsProp.boolValue ? "ON" : "OFF")}  IAP:{(iapProp.boolValue ? "ON" : "OFF")}";
                    if (!string.IsNullOrEmpty(lbProp.stringValue)) {
                        flags += $"  LB:{lbProp.stringValue}";
                    }
                    if (overridesProp != null && overridesProp.arraySize > 0) {
                        flags += $"  RC:{overridesProp.arraySize}";
                    }
                    if (isDuplicate) {
                        flags += "  [DUP]";
                    }
                    bool hasOverrideErr = overridesValidation != null && overridesValidation.ErrorCount > 0;
                    bool hasOverrideWarn = overridesValidation != null && overridesValidation.WarningCount > 0;
                    var badgeStyle = (hasOverrideErr) ? _badgeErrorStyle : (isDuplicate || hasOverrideWarn) ? _badgeWarnStyle : EditorStyles.miniLabel;
                    GUILayout.Label(flags, badgeStyle);

                    if (index >= 0) {
                        GUILayout.Space(4);
                        if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(20))) {
                            deleteClicked = true;
                        }
                    }
                }

                if (expanded) {
                    EditorGUI.indentLevel++;
                    if (index >= 0) {
                        EditorGUILayout.PropertyField(prop.FindPropertyRelative("platform"));
                    }
                    EditorGUILayout.PropertyField(placementsProp);
                    EditorGUILayout.PropertyField(lbProp, new GUIContent("Leaderboard ID"));
                    using (new EditorGUILayout.HorizontalScope()) {
                        EditorGUILayout.PropertyField(adsProp, new GUIContent("Ads Enabled"));
                        EditorGUILayout.PropertyField(iapProp, new GUIContent("IAP Enabled"));
                    }

                    if (overridesProp != null) {
                        EditorGUILayout.Space(4);
                        DrawPlatformRemoteConfigOverrides(index, title, overridesProp, overridesValidation, globalDefaultsMap);
                    }
                    EditorGUI.indentLevel--;
                }
            }

            GUI.backgroundColor = prevBg;
        }

        private void DrawPlatformRemoteConfigOverrides(
            int platformIndex,
            string platformName,
            SerializedProperty overridesProp,
            RcValidationResult validation,
            Dictionary<string, string> globalDefaultsMap) {
            if (!_platformOverrideDrafts.TryGetValue(platformIndex, out var draft)) {
                draft = new PlatformOverrideDraft();
                _platformOverrideDrafts[platformIndex] = draft;
            }

            EditorGUILayout.LabelField($"Remote Config Overrides ({overridesProp.arraySize})", EditorStyles.miniBoldLabel);

            if (validation.ErrorCount > 0 || validation.WarningCount > 0) {
                var sb = new StringBuilder();
                if (validation.EmptyKeyCount > 0) sb.AppendLine($"• Empty keys: {validation.EmptyKeyCount}");
                if (validation.DuplicateKeyCount > 0) sb.AppendLine($"• Duplicate keys: {validation.DuplicateKeyCount}");
                if (validation.UnknownKeyCount > 0) sb.AppendLine($"• Keys missing in global defaults: {validation.UnknownKeyCount}");
                if (validation.CaseCollisionCount > 0) sb.AppendLine($"• Case collisions: {validation.CaseCollisionCount}");
                if (validation.WhitespaceKeyCount > 0) sb.AppendLine($"• Keys with leading/trailing spaces: {validation.WhitespaceKeyCount}");
                EditorGUILayout.HelpBox(sb.ToString().TrimEnd(), validation.ErrorCount > 0 ? MessageType.Error : MessageType.Warning);

                bool fixedAny = false;
                using (new EditorGUILayout.HorizontalScope()) {
                    if (validation.WhitespaceKeyCount > 0 && GUILayout.Button("Trim Keys", EditorStyles.miniButton)) {
                        TrimKeysInList(overridesProp);
                        fixedAny = true;
                    }
                    if (!fixedAny && validation.EmptyKeyCount > 0 && GUILayout.Button("Remove Empty", EditorStyles.miniButton)) {
                        RemoveEmptyKeysInList(overridesProp);
                        fixedAny = true;
                    }
                    if (!fixedAny && validation.DuplicateKeyCount > 0 && GUILayout.Button("Deduplicate", EditorStyles.miniButton)) {
                        RemoveDuplicateKeysInList(overridesProp);
                        fixedAny = true;
                    }
                }
                if (fixedAny) {
                    return;
                }
            }

            // Add / Pick override bar
            using (new EditorGUILayout.VerticalScope(_cardStyle)) {
                string trimmedNewKey = (draft.key ?? "").Trim();
                bool isEmpty = string.IsNullOrEmpty(trimmedNewKey);
                bool isDuplicate = !isEmpty && validation.NormalizedKeys.Contains(trimmedNewKey);

                using (new EditorGUILayout.HorizontalScope()) {
                    float oldLabel = EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth = 30f;
                    draft.key = EditorGUILayout.TextField("Key", draft.key);
                    EditorGUIUtility.labelWidth = 28f;
                    draft.value = EditorGUILayout.TextField("Val", draft.value, GUILayout.MaxWidth(110));
                    EditorGUIUtility.labelWidth = oldLabel;

                    if (GUILayout.Button("Pick", EditorStyles.miniButtonLeft, GUILayout.Width(38))) {
                        ShowPlatformOverrideKeyMenu(platformIndex, globalDefaultsMap, validation.NormalizedKeys);
                    }
                    using (new EditorGUI.DisabledScope(isEmpty || isDuplicate)) {
                        if (GUILayout.Button("+ Add", EditorStyles.miniButtonRight, GUILayout.Width(48))) {
                            int newIdx = overridesProp.arraySize;
                            overridesProp.InsertArrayElementAtIndex(newIdx);
                            var elem = overridesProp.GetArrayElementAtIndex(newIdx);
                            elem.FindPropertyRelative("key").stringValue = trimmedNewKey;
                            elem.FindPropertyRelative("defaultValue").stringValue = draft.value ?? "";
                            elem.FindPropertyRelative("comment").stringValue = draft.comment ?? "";
                            draft.key = "";
                            draft.value = "";
                            draft.comment = "";
                            GUI.FocusControl(null);
                            return;
                        }
                    }
                }

                using (new EditorGUILayout.HorizontalScope()) {
                    float oldLabel = EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth = 32f;
                    draft.comment = EditorGUILayout.TextField("Note", draft.comment);
                    EditorGUIUtility.labelWidth = oldLabel;
                }

                if (isDuplicate) {
                    EditorGUILayout.HelpBox($"'{trimmedNewKey}' is already overridden on {platformName}.", MessageType.Error);
                } else if (!isEmpty && !globalDefaultsMap.ContainsKey(trimmedNewKey)) {
                    EditorGUILayout.HelpBox($"'{trimmedNewKey}' is not in global Remote Config Defaults (will act as platform-only key).", MessageType.Info);
                }
            }

            // Override rows
            int deleteOverrideIndex = -1;
            int prevIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            for (int i = 0; i < overridesProp.arraySize; i++) {
                var elem = overridesProp.GetArrayElementAtIndex(i);
                var keyProp = elem.FindPropertyRelative("key");
                var valProp = elem.FindPropertyRelative("defaultValue");
                var commentProp = elem.FindPropertyRelative("comment");

                var issue = validation.GetIssue(i);
                string trimmedKey = (keyProp.stringValue ?? "").Trim();
                bool hasGlobal = globalDefaultsMap.TryGetValue(trimmedKey, out var globalVal);

                Color prevBg = GUI.backgroundColor;
                if ((issue & RcIssueFlags.ErrorMask) != 0) {
                    GUI.backgroundColor = new Color(1f, 0.78f, 0.78f);
                } else if ((issue & RcIssueFlags.WarningMask) != 0) {
                    GUI.backgroundColor = new Color(1f, 0.92f, 0.68f);
                }

                using (new EditorGUILayout.VerticalScope(_cardStyle)) {
                    using (new EditorGUILayout.HorizontalScope()) {
                        EditorGUILayout.PropertyField(keyProp, GUIContent.none, GUILayout.MinWidth(95), GUILayout.ExpandWidth(true));
                        GUILayout.Space(4);
                        EditorGUILayout.PropertyField(valProp, GUIContent.none, GUILayout.MinWidth(60), GUILayout.MaxWidth(120));
                        if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(20))) {
                            deleteOverrideIndex = i;
                        }
                    }

                    using (new EditorGUILayout.HorizontalScope()) {
                        GUILayout.Label("Note", _commentLabelStyle, GUILayout.Width(32));
                        commentProp.stringValue = EditorGUILayout.TextField(commentProp.stringValue, EditorStyles.miniTextField);
                    }

                    string globalHint = hasGlobal ? $"Global: \"{globalVal}\"" : "Platform-only key (not in global defaults)";
                    GUILayout.Label(globalHint, EditorStyles.miniLabel);

                    if (issue != RcIssueFlags.None) {
                        bool isErr = (issue & RcIssueFlags.ErrorMask) != 0;
                        GUILayout.Label(BuildIssueMessage(issue), isErr ? _badgeErrorStyle : _badgeWarnStyle);
                    }
                }

                GUI.backgroundColor = prevBg;
            }

            EditorGUI.indentLevel = prevIndent;

            if (deleteOverrideIndex >= 0) {
                overridesProp.DeleteArrayElementAtIndex(deleteOverrideIndex);
            }
        }

        private void ShowPlatformOverrideKeyMenu(
            int platformIndex,
            Dictionary<string, string> globalDefaultsMap,
            HashSet<string> existingOverrides) {
            var menu = new GenericMenu();
            var availableKeys = new List<string>();
            foreach (var kv in globalDefaultsMap) {
                if (!existingOverrides.Contains(kv.Key)) {
                    availableKeys.Add(kv.Key);
                }
            }
            availableKeys.Sort(StringComparer.OrdinalIgnoreCase);

            if (availableKeys.Count == 0) {
                menu.AddDisabledItem(new GUIContent("All global keys are already overridden"));
            } else {
                foreach (var key in availableKeys) {
                    var capturedKey = key;
                    var capturedDefault = globalDefaultsMap[key];
                    var label = $"{capturedKey}  (global: \"{capturedDefault}\")";
                    menu.AddItem(new GUIContent(label), false, () => {
                        if (!_platformOverrideDrafts.TryGetValue(platformIndex, out var draft)) {
                            draft = new PlatformOverrideDraft();
                            _platformOverrideDrafts[platformIndex] = draft;
                        }
                        draft.key = capturedKey;
                        draft.value = capturedDefault;
                        Repaint();
                    });
                }
            }

            menu.ShowAsContext();
        }

        private void AddNextMissingPlatform() {
            var existing = new HashSet<int>();
            for (int i = 0; i < _platformConfigsProp.arraySize; i++) {
                existing.Add(_platformConfigsProp.GetArrayElementAtIndex(i).FindPropertyRelative("platform").enumValueIndex);
            }

            var targetPlatform = SupportedPlatform.Yandex;
            foreach (SupportedPlatform p in Enum.GetValues(typeof(SupportedPlatform))) {
                if (p == SupportedPlatform.Unknown) {
                    continue;
                }
                if (!existing.Contains((int)p)) {
                    targetPlatform = p;
                    break;
                }
            }

            int idx = _platformConfigsProp.arraySize;
            _platformConfigsProp.InsertArrayElementAtIndex(idx);
            var elem = _platformConfigsProp.GetArrayElementAtIndex(idx);
            elem.FindPropertyRelative("platform").enumValueIndex = (int)targetPlatform;
            elem.FindPropertyRelative("allowedPlacements").intValue = (int)AdPlacementType.All;
            elem.FindPropertyRelative("leaderboardID").stringValue = "";
            elem.FindPropertyRelative("adsEnabled").boolValue = true;
            elem.FindPropertyRelative("iapEnabled").boolValue = true;
            elem.FindPropertyRelative("remoteConfigOverrides")?.ClearArray();
            _expandedPlatforms[idx] = true;
        }

        private void DrawAnalyticsSection(ProjectSettings settings) {
            EditorGUILayout.HelpBox(
                $"Resolved provider for {settings.SDKType}: {settings.GetAnalyticsProvider()}\n(Configured per SDK inside Ads & IAP -> SDK Features Matrix)",
                MessageType.Info);

            EditorGUILayout.PropertyField(_useDirectYandexBridgeProp, new GUIContent("Direct Yandex Metrica (Legacy)"));
            EditorGUILayout.PropertyField(_yandexCounterIdProp, new GUIContent("Yandex Metrica Counter ID"));
        }

        private void DrawEditorTestingSection() {
            EditorGUILayout.PropertyField(_editorEventModeProp, new GUIContent("Live Event Mode"));
            if ((EditorEventMode)_editorEventModeProp.enumValueIndex == EditorEventMode.MockActiveEvent) {
                EditorGUILayout.PropertyField(_editorTestEventIdProp, new GUIContent("Test Event ID"));
            }
        }

        private void DrawRemoteConfigSection(
            ProjectSettings settings,
            RcValidationResult validation,
            Dictionary<string, List<string>> platformOverrideIndex) {
            if (DrawRcValidationBanner(validation)) {
                return;
            }
            if (DrawRcAddEntryBar(validation)) {
                return;
            }

            EditorGUILayout.Space(4);

            using (new EditorGUILayout.HorizontalScope()) {
                EditorGUIUtility.labelWidth = 46f;
                _rcSearchQuery = EditorGUILayout.TextField("Search", _rcSearchQuery);
                EditorGUIUtility.labelWidth = 0f;

                if (!string.IsNullOrEmpty(_rcSearchQuery) && GUILayout.Button("Clear", EditorStyles.miniButton, GUILayout.Width(44))) {
                    _rcSearchQuery = "";
                    GUI.FocusControl(null);
                }

                _rcShowIssuesOnly = GUILayout.Toggle(_rcShowIssuesOnly, "Issues Only", EditorStyles.miniButton, GUILayout.Width(76));
            }

            using (new EditorGUILayout.HorizontalScope()) {
                if (GUILayout.Button("Sort A-Z", EditorStyles.miniButtonLeft)) {
                    SortRemoteConfigEntries(settings);
                    return;
                }
                if (GUILayout.Button("Trim Keys", EditorStyles.miniButtonMid)) {
                    TrimAllKeys();
                    return;
                }
                if (GUILayout.Button("Copy JSON", EditorStyles.miniButtonRight)) {
                    CopyRemoteConfigAsJson(settings);
                }
            }

            EditorGUILayout.Space(4);

            bool hasSearch = !string.IsNullOrWhiteSpace(_rcSearchQuery);
            string query = hasSearch ? _rcSearchQuery.Trim() : "";
            int shownCount = 0;
            int deleteIndex = -1;
            int moveFrom = -1;
            int moveTo = -1;

            for (int i = 0; i < _remoteConfigDefaultsProp.arraySize; i++) {
                var elem = _remoteConfigDefaultsProp.GetArrayElementAtIndex(i);
                var keyProp = elem.FindPropertyRelative("key");
                var valProp = elem.FindPropertyRelative("defaultValue");
                var commentProp = elem.FindPropertyRelative("comment");

                var issue = validation.GetIssue(i);

                if (_rcShowIssuesOnly && issue == RcIssueFlags.None) {
                    continue;
                }

                if (hasSearch && !MatchesQuery(keyProp.stringValue, valProp.stringValue, commentProp.stringValue, query)) {
                    continue;
                }

                shownCount++;

                Color prevBg = GUI.backgroundColor;
                if ((issue & RcIssueFlags.ErrorMask) != 0) {
                    GUI.backgroundColor = new Color(1f, 0.78f, 0.78f);
                } else if ((issue & RcIssueFlags.WarningMask) != 0) {
                    GUI.backgroundColor = new Color(1f, 0.92f, 0.68f);
                }

                using (new EditorGUILayout.VerticalScope(_cardStyle)) {
                    using (new EditorGUILayout.HorizontalScope()) {
                        EditorGUILayout.PropertyField(keyProp, GUIContent.none, GUILayout.MinWidth(110), GUILayout.ExpandWidth(true));
                        GUILayout.Space(4);
                        EditorGUILayout.PropertyField(valProp, GUIContent.none, GUILayout.MinWidth(70), GUILayout.MaxWidth(150));

                        if (!hasSearch && !_rcShowIssuesOnly) {
                            using (new EditorGUI.DisabledScope(i == 0)) {
                                if (GUILayout.Button("↑", EditorStyles.miniButtonLeft, GUILayout.Width(20))) {
                                    moveFrom = i;
                                    moveTo = i - 1;
                                }
                            }
                            using (new EditorGUI.DisabledScope(i == _remoteConfigDefaultsProp.arraySize - 1)) {
                                if (GUILayout.Button("↓", EditorStyles.miniButtonMid, GUILayout.Width(20))) {
                                    moveFrom = i;
                                    moveTo = i + 1;
                                }
                            }
                        }

                        if (GUILayout.Button("×", !hasSearch && !_rcShowIssuesOnly ? EditorStyles.miniButtonRight : EditorStyles.miniButton, GUILayout.Width(20))) {
                            deleteIndex = i;
                        }
                    }

                    using (new EditorGUILayout.HorizontalScope()) {
                        GUILayout.Label("Note", _commentLabelStyle, GUILayout.Width(32));
                        commentProp.stringValue = EditorGUILayout.TextField(commentProp.stringValue, EditorStyles.miniTextField);
                    }

                    string trimmedGlobalKey = (keyProp.stringValue ?? "").Trim();
                    if (!string.IsNullOrEmpty(trimmedGlobalKey) &&
                        platformOverrideIndex.TryGetValue(trimmedGlobalKey, out var overridesSummary) &&
                        overridesSummary.Count > 0) {
                        GUILayout.Label($"Platform overrides: {string.Join(", ", overridesSummary)}", _commentLabelStyle);
                    }

                    if (issue != RcIssueFlags.None) {
                        var msg = BuildIssueMessage(issue);
                        var isErr = (issue & RcIssueFlags.ErrorMask) != 0;
                        GUILayout.Label(msg, isErr ? _badgeErrorStyle : _badgeWarnStyle);
                    }
                }

                GUI.backgroundColor = prevBg;
            }

            if (shownCount == 0) {
                EditorGUILayout.HelpBox(
                    _remoteConfigDefaultsProp.arraySize == 0
                        ? "No Remote Config keys defined yet. Use the form above to add keys."
                        : "No keys match the current filter.",
                    MessageType.None);
            } else {
                EditorGUILayout.LabelField($"Showing {shownCount} of {_remoteConfigDefaultsProp.arraySize} keys", EditorStyles.miniLabel);
            }

            if (deleteIndex >= 0) {
                _remoteConfigDefaultsProp.DeleteArrayElementAtIndex(deleteIndex);
            } else if (moveFrom >= 0 && moveTo >= 0) {
                _remoteConfigDefaultsProp.MoveArrayElement(moveFrom, moveTo);
            }
        }

        private bool DrawRcValidationBanner(RcValidationResult validation) {
            if (validation.ErrorCount == 0 && validation.WarningCount == 0) {
                return false;
            }

            var sb = new StringBuilder();
            if (validation.EmptyKeyCount > 0) {
                sb.AppendLine($"• Empty keys: {validation.EmptyKeyCount}");
            }
            if (validation.DuplicateKeyCount > 0) {
                sb.AppendLine($"• Duplicate keys: {validation.DuplicateKeyCount}");
            }
            if (validation.CaseCollisionCount > 0) {
                sb.AppendLine($"• Case-insensitive key collisions: {validation.CaseCollisionCount}");
            }
            if (validation.WhitespaceKeyCount > 0) {
                sb.AppendLine($"• Keys with leading/trailing spaces: {validation.WhitespaceKeyCount}");
            }

            var msgType = validation.ErrorCount > 0 ? MessageType.Error : MessageType.Warning;
            EditorGUILayout.HelpBox(sb.ToString().TrimEnd(), msgType);

            bool modified = false;
            using (new EditorGUILayout.HorizontalScope()) {
                if (validation.WhitespaceKeyCount > 0 && GUILayout.Button("Trim All Keys", EditorStyles.miniButton)) {
                    TrimAllKeys();
                    modified = true;
                }
                if (!modified && validation.EmptyKeyCount > 0 && GUILayout.Button("Remove Empty", EditorStyles.miniButton)) {
                    RemoveEmptyKeys();
                    modified = true;
                }
                if (!modified && validation.DuplicateKeyCount > 0 && GUILayout.Button("Deduplicate (Keep First)", EditorStyles.miniButton)) {
                    RemoveDuplicateKeys();
                    modified = true;
                }
            }

            EditorGUILayout.Space(4);
            return modified;
        }

        private bool DrawRcAddEntryBar(RcValidationResult validation) {
            bool added = false;
            using (new EditorGUILayout.VerticalScope(_cardStyle)) {
                EditorGUILayout.LabelField("Add Remote Config Key", EditorStyles.miniBoldLabel);

                string trimmedNewKey = (_newRcKey ?? "").Trim();
                bool isEmpty = string.IsNullOrEmpty(trimmedNewKey);
                bool isDuplicate = !isEmpty && validation.NormalizedKeys.Contains(trimmedNewKey);
                bool hasCaseCollision = !isEmpty && !isDuplicate && validation.LowercaseKeys.Contains(trimmedNewKey.ToLowerInvariant());

                using (new EditorGUILayout.HorizontalScope()) {
                    float oldLabel = EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth = 36f;
                    _newRcKey = EditorGUILayout.TextField("Key", _newRcKey);
                    EditorGUIUtility.labelWidth = 38f;
                    _newRcValue = EditorGUILayout.TextField("Val", _newRcValue, GUILayout.MaxWidth(140));
                    EditorGUIUtility.labelWidth = oldLabel;

                    using (new EditorGUI.DisabledScope(isEmpty || isDuplicate)) {
                        if (GUILayout.Button("+ Add", EditorStyles.miniButton, GUILayout.Width(52))) {
                            int idx = _remoteConfigDefaultsProp.arraySize;
                            _remoteConfigDefaultsProp.InsertArrayElementAtIndex(idx);
                            var elem = _remoteConfigDefaultsProp.GetArrayElementAtIndex(idx);
                            elem.FindPropertyRelative("key").stringValue = trimmedNewKey;
                            elem.FindPropertyRelative("defaultValue").stringValue = _newRcValue ?? "";
                            elem.FindPropertyRelative("comment").stringValue = _newRcComment ?? "";

                            _newRcKey = "";
                            _newRcValue = "";
                            _newRcComment = "";
                            GUI.FocusControl(null);
                            added = true;
                        }
                    }
                }

                using (new EditorGUILayout.HorizontalScope()) {
                    float oldLabel = EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth = 36f;
                    _newRcComment = EditorGUILayout.TextField("Note", _newRcComment);
                    EditorGUIUtility.labelWidth = oldLabel;
                }

                if (isDuplicate) {
                    EditorGUILayout.HelpBox($"Key '{trimmedNewKey}' already exists. Duplicate keys are blocked.", MessageType.Error);
                } else if (hasCaseCollision) {
                    EditorGUILayout.HelpBox($"Key '{trimmedNewKey}' differs only by letter case from an existing key.", MessageType.Warning);
                }
            }
            return added;
        }

        private void TrimAllKeys() {
            for (int i = 0; i < _remoteConfigDefaultsProp.arraySize; i++) {
                var keyProp = _remoteConfigDefaultsProp.GetArrayElementAtIndex(i).FindPropertyRelative("key");
                if (keyProp.stringValue != null) {
                    var trimmed = keyProp.stringValue.Trim();
                    if (trimmed != keyProp.stringValue) {
                        keyProp.stringValue = trimmed;
                    }
                }
            }
        }

        private void RemoveEmptyKeys() {
            for (int i = _remoteConfigDefaultsProp.arraySize - 1; i >= 0; i--) {
                var keyProp = _remoteConfigDefaultsProp.GetArrayElementAtIndex(i).FindPropertyRelative("key");
                if (string.IsNullOrWhiteSpace(keyProp.stringValue)) {
                    _remoteConfigDefaultsProp.DeleteArrayElementAtIndex(i);
                }
            }
        }

        private void RemoveDuplicateKeys() {
            var seen = new HashSet<string>();
            for (int i = 0; i < _remoteConfigDefaultsProp.arraySize;) {
                var keyProp = _remoteConfigDefaultsProp.GetArrayElementAtIndex(i).FindPropertyRelative("key");
                var normalized = (keyProp.stringValue ?? "").Trim();
                if (!string.IsNullOrEmpty(normalized) && !seen.Add(normalized)) {
                    _remoteConfigDefaultsProp.DeleteArrayElementAtIndex(i);
                } else {
                    i++;
                }
            }
        }

        private void SortRemoteConfigEntries(ProjectSettings settings) {
            serializedObject.ApplyModifiedProperties();
            Undo.RecordObject(settings, "Sort Remote Config Defaults");
            settings.remoteConfigDefaults.Sort((a, b) =>
                string.Compare(a?.key ?? "", b?.key ?? "", StringComparison.OrdinalIgnoreCase));
            EditorUtility.SetDirty(settings);
            settings.InvalidateRemoteConfigCache();
            serializedObject.Update();
        }

        private static void CopyRemoteConfigAsJson(ProjectSettings settings) {
            var sb = new StringBuilder();
            sb.AppendLine("{");

            var seen = new HashSet<string>();
            var pairs = new List<KeyValuePair<string, string>>();
            if (settings.remoteConfigDefaults != null) {
                foreach (var entry in settings.remoteConfigDefaults) {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.key)) {
                        continue;
                    }
                    var k = entry.key.Trim();
                    if (seen.Add(k)) {
                        pairs.Add(new KeyValuePair<string, string>(k, entry.defaultValue ?? ""));
                    }
                }
            }

            for (int i = 0; i < pairs.Count; i++) {
                var kv = pairs[i];
                var suffix = i < pairs.Count - 1 ? "," : "";
                sb.AppendLine($"  \"{EscapeJson(kv.Key)}\": \"{EscapeJson(kv.Value)}\"{suffix}");
            }

            sb.Append("}");
            EditorGUIUtility.systemCopyBuffer = sb.ToString();
            Debug.Log($"[ProjectSettingsEditor] Copied {pairs.Count} Remote Config default(s) as JSON to clipboard.");
        }

        private static string EscapeJson(string value) {
            return (value ?? "")
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
        }

        private void DrawOtherPropertiesIfAny() {
            var iterator = serializedObject.GetIterator();
            var extraProps = new List<string>();
            if (iterator.NextVisible(true)) {
                do {
                    if (Array.IndexOf(KnownProperties, iterator.name) < 0) {
                        extraProps.Add(iterator.name);
                    }
                } while (iterator.NextVisible(false));
            }

            if (extraProps.Count == 0) {
                return;
            }

            DrawSection(
                "Other Fields",
                "Other",
                ref _foldoutOther,
                $"{extraProps.Count} field(s)",
                0,
                0,
                () => {
                    foreach (var propName in extraProps) {
                        var prop = serializedObject.FindProperty(propName);
                        if (prop != null) {
                            EditorGUILayout.PropertyField(prop, true);
                        }
                    }
                });
        }

        private static bool MatchesQuery(string key, string value, string comment, string query) {
            return (key != null && key.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                   (value != null && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                   (comment != null && comment.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static int CountDuplicateEnums(SerializedProperty listProp, string enumFieldName) {
            if (listProp == null) {
                return 0;
            }
            var seen = new HashSet<int>();
            int duplicates = 0;
            for (int i = 0; i < listProp.arraySize; i++) {
                var val = listProp.GetArrayElementAtIndex(i).FindPropertyRelative(enumFieldName).enumValueIndex;
                if (!seen.Add(val)) {
                    duplicates++;
                }
            }
            return duplicates;
        }

        private static RcValidationResult ValidateRemoteConfig(SerializedProperty listProp) {
            var result = new RcValidationResult();
            if (listProp == null) {
                return result;
            }

            var exactCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var lowerCounts = new Dictionary<string, int>(StringComparer.Ordinal);

            for (int i = 0; i < listProp.arraySize; i++) {
                var keyRaw = listProp.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue ?? "";
                var trimmed = keyRaw.Trim();

                if (string.IsNullOrEmpty(trimmed)) {
                    continue;
                }

                result.NormalizedKeys.Add(trimmed);
                var lower = trimmed.ToLowerInvariant();
                result.LowercaseKeys.Add(lower);

                exactCounts[trimmed] = exactCounts.TryGetValue(trimmed, out var ec) ? ec + 1 : 1;
                lowerCounts[lower] = lowerCounts.TryGetValue(lower, out var lc) ? lc + 1 : 1;
            }

            for (int i = 0; i < listProp.arraySize; i++) {
                var keyRaw = listProp.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue ?? "";
                var trimmed = keyRaw.Trim();
                var flags = RcIssueFlags.None;

                if (string.IsNullOrEmpty(trimmed)) {
                    flags |= RcIssueFlags.Empty;
                    result.EmptyKeyCount++;
                } else {
                    if (keyRaw != trimmed) {
                        flags |= RcIssueFlags.Whitespace;
                        result.WhitespaceKeyCount++;
                    }
                    if (exactCounts[trimmed] > 1) {
                        flags |= RcIssueFlags.Duplicate;
                        result.DuplicateKeyCount++;
                    } else if (lowerCounts[trimmed.ToLowerInvariant()] > 1) {
                        flags |= RcIssueFlags.CaseCollision;
                        result.CaseCollisionCount++;
                    }
                }

                if (flags != RcIssueFlags.None) {
                    result.IssuesByIndex[i] = flags;
                }
            }

            return result;
        }

        private static void TrimKeysInList(SerializedProperty listProp) {
            for (int i = 0; i < listProp.arraySize; i++) {
                var keyProp = listProp.GetArrayElementAtIndex(i).FindPropertyRelative("key");
                if (keyProp.stringValue != null) {
                    var trimmed = keyProp.stringValue.Trim();
                    if (trimmed != keyProp.stringValue) {
                        keyProp.stringValue = trimmed;
                    }
                }
            }
        }

        private static void RemoveEmptyKeysInList(SerializedProperty listProp) {
            for (int i = listProp.arraySize - 1; i >= 0; i--) {
                var keyProp = listProp.GetArrayElementAtIndex(i).FindPropertyRelative("key");
                if (string.IsNullOrWhiteSpace(keyProp.stringValue)) {
                    listProp.DeleteArrayElementAtIndex(i);
                }
            }
        }

        private static void RemoveDuplicateKeysInList(SerializedProperty listProp) {
            var seen = new HashSet<string>();
            for (int i = 0; i < listProp.arraySize;) {
                var keyProp = listProp.GetArrayElementAtIndex(i).FindPropertyRelative("key");
                var normalized = (keyProp.stringValue ?? "").Trim();
                if (!string.IsNullOrEmpty(normalized) && !seen.Add(normalized)) {
                    listProp.DeleteArrayElementAtIndex(i);
                } else {
                    i++;
                }
            }
        }

        private static Dictionary<string, string> BuildGlobalDefaultsMap(SerializedProperty globalListProp) {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            if (globalListProp == null) {
                return map;
            }
            for (int i = 0; i < globalListProp.arraySize; i++) {
                var elem = globalListProp.GetArrayElementAtIndex(i);
                var trimmedKey = (elem.FindPropertyRelative("key").stringValue ?? "").Trim();
                if (!string.IsNullOrEmpty(trimmedKey) && !map.ContainsKey(trimmedKey)) {
                    map[trimmedKey] = elem.FindPropertyRelative("defaultValue").stringValue ?? "";
                }
            }
            return map;
        }

        private static Dictionary<string, List<string>> BuildPlatformOverridesIndex(SerializedProperty platformConfigsProp) {
            var index = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            if (platformConfigsProp == null) {
                return index;
            }

            for (int i = 0; i < platformConfigsProp.arraySize; i++) {
                var platformItem = platformConfigsProp.GetArrayElementAtIndex(i);
                var platformName = Enum.GetName(typeof(SupportedPlatform), platformItem.FindPropertyRelative("platform").enumValueIndex) ?? $"#{i}";
                var overridesProp = platformItem.FindPropertyRelative("remoteConfigOverrides");
                if (overridesProp == null) {
                    continue;
                }

                for (int j = 0; j < overridesProp.arraySize; j++) {
                    var elem = overridesProp.GetArrayElementAtIndex(j);
                    var key = (elem.FindPropertyRelative("key").stringValue ?? "").Trim();
                    if (string.IsNullOrEmpty(key)) {
                        continue;
                    }
                    var val = elem.FindPropertyRelative("defaultValue").stringValue ?? "";
                    if (!index.TryGetValue(key, out var list)) {
                        list = new List<string>();
                        index[key] = list;
                    }
                    list.Add($"{platformName}={val}");
                }
            }

            return index;
        }

        private static PlatformOverrideStats ValidateAllPlatformOverrides(
            SerializedProperty platformConfigsProp,
            HashSet<string> globalKeys) {
            var stats = new PlatformOverrideStats();
            if (platformConfigsProp == null) {
                return stats;
            }

            for (int i = 0; i < platformConfigsProp.arraySize; i++) {
                var overridesProp = platformConfigsProp.GetArrayElementAtIndex(i).FindPropertyRelative("remoteConfigOverrides");
                if (overridesProp == null || overridesProp.arraySize == 0) {
                    continue;
                }

                stats.TotalOverrides += overridesProp.arraySize;
                var validation = ValidatePlatformOverrides(overridesProp, globalKeys);
                stats.ErrorCount += validation.ErrorCount;
                stats.WarningCount += validation.WarningCount;
            }

            return stats;
        }

        private static RcValidationResult ValidatePlatformOverrides(
            SerializedProperty overridesProp,
            HashSet<string> globalKeys) {
            var result = ValidateRemoteConfig(overridesProp);
            if (overridesProp == null || globalKeys == null) {
                return result;
            }

            for (int i = 0; i < overridesProp.arraySize; i++) {
                var trimmed = (overridesProp.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue ?? "").Trim();
                if (!string.IsNullOrEmpty(trimmed) && !globalKeys.Contains(trimmed)) {
                    var flags = result.GetIssue(i) | RcIssueFlags.UnknownGlobalKey;
                    result.IssuesByIndex[i] = flags;
                    result.UnknownKeyCount++;
                }
            }

            return result;
        }

        private static string BuildIssueMessage(RcIssueFlags flags) {
            var parts = new List<string>();
            if ((flags & RcIssueFlags.Empty) != 0) parts.Add("Key is empty");
            if ((flags & RcIssueFlags.Duplicate) != 0) parts.Add("Duplicate key");
            if ((flags & RcIssueFlags.CaseCollision) != 0) parts.Add("Case-insensitive collision");
            if ((flags & RcIssueFlags.Whitespace) != 0) parts.Add("Leading/trailing spaces");
            if ((flags & RcIssueFlags.UnknownGlobalKey) != 0) parts.Add("Not in global defaults (platform-only)");
            return string.Join(" | ", parts);
        }

        [Flags]
        private enum RcIssueFlags {
            None = 0,
            Empty = 1 << 0,
            Duplicate = 1 << 1,
            Whitespace = 1 << 2,
            CaseCollision = 1 << 3,
            UnknownGlobalKey = 1 << 4,

            ErrorMask = Empty | Duplicate,
            WarningMask = Whitespace | CaseCollision | UnknownGlobalKey
        }

        private class PlatformOverrideDraft {
            public string key = "";
            public string value = "";
            public string comment = "";
        }

        private struct PlatformOverrideStats {
            public int TotalOverrides;
            public int ErrorCount;
            public int WarningCount;
        }

        private class RcValidationResult {
            public readonly HashSet<string> NormalizedKeys = new HashSet<string>(StringComparer.Ordinal);
            public readonly HashSet<string> LowercaseKeys = new HashSet<string>(StringComparer.Ordinal);
            public readonly Dictionary<int, RcIssueFlags> IssuesByIndex = new Dictionary<int, RcIssueFlags>();

            public int EmptyKeyCount;
            public int DuplicateKeyCount;
            public int WhitespaceKeyCount;
            public int CaseCollisionCount;
            public int UnknownKeyCount;

            public int ErrorCount => EmptyKeyCount + DuplicateKeyCount;
            public int WarningCount => WhitespaceKeyCount + CaseCollisionCount + UnknownKeyCount;

            public RcIssueFlags GetIssue(int index) {
                return IssuesByIndex.TryGetValue(index, out var flags) ? flags : RcIssueFlags.None;
            }
        }
    }
}
