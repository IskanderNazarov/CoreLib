using Cysharp.Threading.Tasks;

namespace _Services._RemoteConfig {
    /// <summary>
    /// Дефолтная мобильная реализация RemoteConfig, возвращающая значения по умолчанию до подключения Firebase/аналога.
    /// </summary>
    public class RemoteConfig_Mobile : IRemoteConfig {
        private DataParserTool _dataParserTool;

        public UniTask LoadConfigs(IKeysStorage keysStorage, bool loadPlatformVariables = false) {
            if (keysStorage != null) {
                var defValues = keysStorage.GetDefaultValues();
                _dataParserTool = new DataParserTool(defValues, keysStorage);
            }

            return UniTask.CompletedTask;
        }

        public string GetValue(string key) {
            return _dataParserTool != null ? _dataParserTool.GetDataString(key) : string.Empty;
        }
    }
}
