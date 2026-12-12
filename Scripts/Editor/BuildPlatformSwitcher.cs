using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using _Data;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Core.Editor {
    /// <summary>
    /// Utility for switching SDK configuration across platforms (Defines, ProjectSettings, WebGL template, etc.).
    /// Designed to be extensible for future build automation steps.
    /// </summary>
    public static class BuildPlatformSwitcher {
        public const string DEFINE_PLAYGAMA = "PLAYGAMA";
        public const string DEFINE_GAMEPUSH = "GAMEPUSH";
        public const string DEFINE_MOBILE = "MOBILE";

        public const string TEMPLATE_PLAYGAMA = "PROJECT:Bridge";
        public const string TEMPLATE_GAMEPUSH = "PROJECT:GamePush";

        public static readonly string[] ManagedDefines = {
            DEFINE_PLAYGAMA,
            DEFINE_GAMEPUSH,
            DEFINE_MOBILE
        };

        public static void SwitchToPlaygama() {
            SwitchTo(SDK_Type.Playgama);
        }

        public static void SwitchToGamePush() {
            SwitchTo(SDK_Type.GamePush);
        }

        public static void SwitchToMobile() {
            SwitchTo(SDK_Type.Mobile);
        }

        public static void SwitchTo(SDK_Type sdkType) {
            Debug.Log($"[BuildPlatformSwitcher] Starting switch to {sdkType}...");

            string targetDefine = sdkType switch {
                SDK_Type.Playgama => DEFINE_PLAYGAMA,
                SDK_Type.GamePush => DEFINE_GAMEPUSH,
                SDK_Type.Mobile => DEFINE_MOBILE,
                _ => throw new ArgumentOutOfRangeException(nameof(sdkType), sdkType, null)
            };

            string targetTemplate = sdkType switch {
                SDK_Type.Playgama => TEMPLATE_PLAYGAMA,
                SDK_Type.GamePush => TEMPLATE_GAMEPUSH,
                SDK_Type.Mobile => null,
                _ => throw new ArgumentOutOfRangeException(nameof(sdkType), sdkType, null)
            };

            // 1. Update Scripting Define Symbols
            UpdateScriptingDefines(targetDefine, ManagedDefines, sdkType == SDK_Type.Mobile);

            // 2. Update ProjectSettings asset (SDKType)
            UpdateProjectSettingsAsset(sdkType);

            // 3. Update WebGL Template in PlayerSettings (only for WebGL SDKs)
            if (!string.IsNullOrEmpty(targetTemplate)) {
                UpdateWebGLTemplate(targetTemplate);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[BuildPlatformSwitcher] Successfully switched to {sdkType}!");
        }

        /// <summary>
        /// Updates scripting define symbols for the active build target and platform targets.
        /// Replaces any existing managed defines with the specified target define.
        /// </summary>
        public static void UpdateScriptingDefines(string targetDefine, IEnumerable<string> definesToRemove, bool isMobile = false) {
            var removeSet = new HashSet<string>(definesToRemove ?? Array.Empty<string>());

            var targets = new List<NamedBuildTarget> {
                NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup)
            };

            if (isMobile) {
                targets.Add(NamedBuildTarget.Android);
                targets.Add(NamedBuildTarget.iOS);
            } else {
                targets.Add(NamedBuildTarget.WebGL);
            }

            var processedGroups = new HashSet<string>();

            foreach (var namedTarget in targets) {
                if (!processedGroups.Add(namedTarget.TargetName)) {
                    continue;
                }

                PlayerSettings.GetScriptingDefineSymbols(namedTarget, out string[] defines);
                var defineList = defines != null ? defines.ToList() : new List<string>();

                bool changed = false;

                // Remove competing defines
                for (int i = defineList.Count - 1; i >= 0; i--) {
                    string def = defineList[i].Trim();
                    if (removeSet.Contains(def) && def != targetDefine) {
                        defineList.RemoveAt(i);
                        changed = true;
                    }
                }

                // Add target define if missing
                if (!defineList.Contains(targetDefine)) {
                    defineList.Add(targetDefine);
                    changed = true;
                }

                if (changed) {
                    PlayerSettings.SetScriptingDefineSymbols(namedTarget, defineList.ToArray());
                    Debug.Log($"[BuildPlatformSwitcher] Scripting defines updated for {namedTarget.TargetName}: {string.Join(";", defineList)}");
                } else {
                    Debug.Log($"[BuildPlatformSwitcher] Scripting defines already up-to-date for {namedTarget.TargetName}.");
                }
            }
        }

        /// <summary>
        /// Finds and updates the ProjectSettings ScriptableObject located in Resources.
        /// </summary>
        public static void UpdateProjectSettingsAsset(SDK_Type sdkType) {
            ProjectSettings settings = GetProjectSettingsAsset();

            if (settings != null) {
                if (settings.SDKType != sdkType) {
                    Undo.RecordObject(settings, "Change SDK Type");
                    settings.SDKType = sdkType;
                    EditorUtility.SetDirty(settings);
                    Debug.Log($"[BuildPlatformSwitcher] ProjectSettings.asset updated: SDKType = {sdkType} at '{AssetDatabase.GetAssetPath(settings)}'");
                } else {
                    Debug.Log($"[BuildPlatformSwitcher] ProjectSettings.asset already has SDKType = {sdkType}.");
                }
            } else {
                Debug.LogWarning("[BuildPlatformSwitcher] Could not find ProjectSettings.asset in Resources or project! Please make sure it exists.");
            }
        }

        /// <summary>
        /// Updates the Direct Yandex Metrika Bridge setting on ProjectSettings.asset.
        /// </summary>
        public static void SetDirectYandexMetrica(bool enabled, long counterId = 0) {
            ProjectSettings settings = GetProjectSettingsAsset();
            if (settings != null) {
                Undo.RecordObject(settings, "Change Yandex Metrika Settings");
                settings.UseDirectYandexMetricaBridge = enabled;
                if (counterId > 0 || !enabled) {
                    settings.YandexMetricaCounterId = counterId;
                }
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
                Debug.Log($"[BuildPlatformSwitcher] Yandex Metrika Bridge updated: Enabled = {enabled}, CounterId = {settings.YandexMetricaCounterId}");
            }
        }

        public static ProjectSettings GetProjectSettingsAsset() {
            ProjectSettings settings = Resources.Load<ProjectSettings>("ProjectSettings");
            if (settings == null) {
                string[] guids = AssetDatabase.FindAssets("t:ProjectSettings");
                foreach (string guid in guids) {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var asset = AssetDatabase.LoadAssetAtPath<ProjectSettings>(path);
                    if (asset != null) {
                        return asset;
                    }
                }
            }
            return settings;
        }

        /// <summary>
        /// Updates PlayerSettings.WebGL.template to the target template name.
        /// </summary>
        public static void UpdateWebGLTemplate(string targetTemplate) {
            if (PlayerSettings.WebGL.template != targetTemplate) {
                string previousTemplate = PlayerSettings.WebGL.template;
                PlayerSettings.WebGL.template = targetTemplate;
                Debug.Log($"[BuildPlatformSwitcher] WebGL template changed from '{previousTemplate}' to '{targetTemplate}'");
            } else {
                Debug.Log($"[BuildPlatformSwitcher] WebGL template is already set to '{targetTemplate}'.");
            }
        }
    }
}
