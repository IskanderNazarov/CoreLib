# Changelog
All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/).

## [1.3.1] - 2026-12-17
### Added
- New `SupportedPlatform` entries matching Playgama Bridge platform ids: `Lagged` (`lagged`), `Xiaomi` (`xiaomi`), `YouTube` (`youtube`), `MicrosoftStore` (`microsoft_store`), `Samsung` (`samsung`), `GameSnacks` (`gamesnacks`), `Facebook` (`facebook`), `Reddit` (`reddit`), `MSN` (`msn`).
- `PlatformActionProvider_PG` maps these ids to the new platforms.

## [1.3.0] - 2026-12-17
### Added
- Ads / IAP availability switches in `ProjectSettings`: per SDK type (`sdkFeaturesConfigs`, all enabled by default) and per platform (`PlatformConfig.adsEnabled` / `iapEnabled`).
- `ProjectSettings.IsAdsEnabled` / `IsIapEnabled` (SDK type AND platform must allow the feature).
- `AdsService_GP` / `AdsService_PG` skip ads when they are disabled.
### Changed
- **Breaking:** removed the `iapSupported` parameter from both `NazCore.Initialize` overloads; IAP support is now taken from `ProjectSettings`.
- `platformAdConfigs` renamed to `platformConfigs` (old data is kept via `FormerlySerializedAs`).

## [1.2.1] - 2026-12-12
### Fixed
- Guarded `PLAYGAMA` implementations (`*_PG.cs`) and `CoreServicesInstaller` Playgama bindings with `UNITY_WEBGL` so compiling for Android/iOS with `com.playgama.bridge` installed does not fail.

## [1.2.0] - 2026-12-12
### Added
- Added `SDK_Type.Mobile` and `SupportedPlatform.Mobile` in `ProjectSettings`.
- Added `DataSaver_Mobile` (JSON file storage in `Application.persistentDataPath/Saves`).
- Added default mobile stub implementations: `AdsService_Mobile`, `Purchaser_Mobile`, `RemoteConfig_Mobile`, `PlatformActionProvider_Mobile`, `LeaderboardService_Mobile`, `RatingService_Mobile`, `AchievementsService_Mobile`, and `LiveEventsService_Mobile`.
- Added `InstallFor_Mobile()` bindings and `MOBILE` define support in `CoreServicesInstaller`.
- Added `Mobile` option (`SwitchToMobile`, `DEFINE_MOBILE = "MOBILE"`) to `BuildPlatformSwitcher` and `BuildPlatformSwitcherWindow`.

## [1.1.8] - 2026-11-19
### Changed
- Added `EditorEventMode` (`Disabled`, `MockActiveEvent`) and `EditorTestEventId` to `ProjectSettings` for controlling editor live event simulation without hardcoding `"TEST_EVENT"`.
- Updated `LiveEventsService_Editor` to dynamically sync mock events from `ProjectSettings`.
- Hardened `LiveEventsService_GP` date parsing (`CultureInfo.InvariantCulture`) and added `IDisposable`.

## [1.1.0] - 2026-10-10
### Added
- Added `ILiveEventsService` for handling in-game events.
- Added `LiveEventsService_GP` implementation for GamePush SDK integration.
- Added `LiveEventsService_PG` stub implementation for Playgama.
- Added `LiveEventsService_Editor` mock implementation for testing events within the Unity Editor.

## [1.1.1] - 2026-10-10
### Changed
- Fixed installing serivce for gp and pg. Binded ILiveEventService to its different implementtions.

## [1.1.2] - 2026-10-17
### Added
- Searchable AdvancedDropdown for TranslationKeyAttribute property drawer with search filter, mouse scrolling, and alphabetical sorting.

## [1.1.5] - 2026-10-28
### Fixed
- Fixed Purchaser_PG: initialized productsInfo list by default and added null-safe check in GetProdInfoByID to prevent ArgumentNullException when payments are unsupported or uninitialized.

## [1.1.4] - 2026-10-26
### Changed
- Fixed `DataSaver_GP.Load` to read synchronized player data after `GP_Init.isReady` without calling `GP_Player.Load()` (prevents extra paid server requests, 5s timeout, and overwriting platform/local fields).
- Added `IsInitialized` guard in `SaveManager<T>` to prevent saving default data before initialization completes.
- Added optional `saveImmediate` flag to `IBoosterInventory` and `BoosterInventory`.
