using System.Collections.Generic;
using _Data;
using _Services._Achievements;
using _Services._AdsService;
using _Services._Analytics;
using _Services._Events;
using _Services._Leaderboards;
using _Services._Localization;
using _Services._PlatformActions;
using _Services._Purchasing;
using _Services._RemoteConfig;
using _Services._RewardsHandling;
using _Services._Saving;
using _Services._Social;
using _Services._SoundManagement;
using UnityEngine;
using Zenject;

namespace __CoreGameLib._Scripts._Installers {
    public class CoreServicesInstaller : MonoInstaller {
        [SerializeField] private ProjectSettings _projectSettings;
        private List<IAnalyticsService> _analyticsServices;

        public override void InstallBindings() {
            
            _analyticsServices = new List<IAnalyticsService>();
#if UNITY_EDITOR
            _analyticsServices.Add(new ConsoleAnalyticsService());
            InstallFor_Editor();
#else
            if (_projectSettings != null) {
                var provider = _projectSettings.GetAnalyticsProvider();
                switch (provider) {
                    case AnalyticsProviderType.YandexMetricaDirect:
                        _analyticsServices.Add(new YandexMetricaAnalyticsService(_projectSettings.YandexMetricaCounterId));
                        break;
                    case AnalyticsProviderType.Playgama:
#if PLAYGAMA && UNITY_WEBGL
                        _analyticsServices.Add(new PlaygamaAnalyticsService());
#else
                        Debug.LogWarning("[CoreServicesInstaller] AnalyticsProviderType.Playgama selected, but PLAYGAMA && UNITY_WEBGL defines are not active.");
#endif
                        break;
                    case AnalyticsProviderType.GamePush:
#if GAMEPUSH
                        _analyticsServices.Add(new GamePushAnalyticsService());
#else
                        Debug.LogWarning("[CoreServicesInstaller] AnalyticsProviderType.GamePush selected, but GAMEPUSH define is not active.");
#endif
                        break;
                    case AnalyticsProviderType.Console:
                        _analyticsServices.Add(new ConsoleAnalyticsService());
                        break;
                    case AnalyticsProviderType.None:
                    default:
                        break;
                }
            }

#if PLAYGAMA && UNITY_WEBGL
            if (_projectSettings.SDKType == SDK_Type.Playgama) {
                InstallFor_Playgama();
            }
#endif
#if GAMEPUSH
            if (_projectSettings.SDKType == SDK_Type.GamePush) {
                InstallFor_GamePush();
            }
#endif
            if (_projectSettings != null && _projectSettings.SDKType == SDK_Type.Mobile) {
                InstallFor_Mobile();
            }
#endif

            Container.Bind<NazCore>().FromNew().AsSingle().NonLazy();
            Container.Bind<Localizer>().FromNew().AsSingle().NonLazy();
            Container.Bind<ProjectSettings>().FromScriptableObject(_projectSettings).AsSingle();
            Container.Bind<SoundManager>().FromNew().AsSingle().NonLazy();
            Container.Bind<RewardHandler>().FromNew().AsSingle().NonLazy();
            Container.Bind<IAnalyticsService>().To<CompositeAnalyticsService>().AsSingle().WithArguments(_analyticsServices.ToArray()).NonLazy();
        }

        private void InstallFor_Editor() {
            Container.Bind<IDataSaver>().To<DataSaver_Editor>().AsSingle();
            Container.BindInterfacesAndSelfTo<AdsService_Editor>().FromNew().AsSingle();
            Container.BindInterfacesAndSelfTo<Purchaser_Editor>().FromNew().AsSingle();

#if GAMEPUSH
            Container.Bind<IRemoteConfig>().To<RemoteConfig_GP>().FromNew().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<LeaderboardService_GP>().AsSingle().NonLazy();
            Container.Bind<IPlatformActionProvider>().To<PlatformActionProvider_GP>().AsSingle().NonLazy();
#elif PLAYGAMA && UNITY_WEBGL
            Container.Bind<IRemoteConfig>().To<RemoteConfig_PG>().FromNew().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<LeaderboardService_PG>().AsSingle().NonLazy();
            Container.Bind<IPlatformActionProvider>().To<PlatformActionProvider_PG>().AsSingle().NonLazy();
#else
            Container.Bind<IRemoteConfig>().To<RemoteConfig_Mobile>().FromNew().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<LeaderboardService_Mobile>().AsSingle().NonLazy();
            Container.Bind<IPlatformActionProvider>().To<PlatformActionProvider_Mobile>().AsSingle().NonLazy();
#endif
            Container.Bind<IRatingService>().To<RatingService_Editor>().AsSingle().NonLazy();
            Container.Bind<IAchievementsService>().To<AchievementsService_Editor>().AsSingle().NonLazy();
            Container.Bind<ILiveEventsService>().To<LiveEventsService_Editor>().AsSingle().NonLazy();
        }

#if PLAYGAMA && UNITY_WEBGL
        private void InstallFor_Playgama() {
            Container.Bind<IDataSaver>().To<DataSaver_PG>().FromNew().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<AdsService_PG>().FromNew().AsSingle();

            Container.BindInterfacesAndSelfTo<Purchaser_PG>().FromNew().AsSingle();
            Container.Bind<IRemoteConfig>().To<RemoteConfig_PG>().FromNew().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<LeaderboardService_PG>().AsSingle().NonLazy();
            Container.Bind<IPlatformActionProvider>().To<PlatformActionProvider_PG>().AsSingle().NonLazy();
            Container.Bind<IRatingService>().To<RatingService_PG>().AsSingle().NonLazy();

            Container.Bind<IAchievementsService>().To<AchievementsService_PG>().AsSingle().NonLazy();
            Container.Bind<ILiveEventsService>().To<LiveEventsService_PG>().AsSingle().NonLazy();
        }
#endif

#if GAMEPUSH
        private void InstallFor_GamePush() {
            Container.Bind<IDataSaver>().To<DataSaver_GP>().FromNew().AsSingle() /*.WithArguments(_projectSettings.PublicKeysFor_GP)*/.NonLazy();
            Container.BindInterfacesAndSelfTo<AdsService_GP>().FromNew().AsSingle().WithArguments(_projectSettings);

            Container.BindInterfacesAndSelfTo<Purchaser_GP>().FromNew().AsSingle();
            Container.Bind<IRemoteConfig>().To<RemoteConfig_GP>().FromNew().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<LeaderboardService_GP>().AsSingle().NonLazy();
            Container.Bind<IPlatformActionProvider>().To<PlatformActionProvider_GP>().AsSingle().NonLazy();
            Container.Bind<IRatingService>().To<RatingService_GP>().AsSingle().NonLazy();

            Container.Bind<IAchievementsService>().To<AchievementsService_GP>().AsSingle().NonLazy();
            Container.Bind<ILiveEventsService>().To<LiveEventsService_GP>().AsSingle().NonLazy();
        }
#endif

        private void InstallFor_Mobile() {
            Container.Bind<IDataSaver>().To<DataSaver_Mobile>().FromNew().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<AdsService_Mobile>().FromNew().AsSingle();
            Container.BindInterfacesAndSelfTo<Purchaser_Mobile>().FromNew().AsSingle();
            Container.Bind<IRemoteConfig>().To<RemoteConfig_Mobile>().FromNew().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<LeaderboardService_Mobile>().AsSingle().NonLazy();
            Container.Bind<IPlatformActionProvider>().To<PlatformActionProvider_Mobile>().AsSingle().NonLazy();
            Container.Bind<IRatingService>().To<RatingService_Mobile>().AsSingle().NonLazy();
            Container.Bind<IAchievementsService>().To<AchievementsService_Mobile>().AsSingle().NonLazy();
            Container.Bind<ILiveEventsService>().To<LiveEventsService_Mobile>().AsSingle().NonLazy();
        }
    }
}
