using SCE.ViaBtc.Common.Models;
using System;
using System.IO;

namespace SCE.ViaBtc.Common.Services
{
    public class LocalConfig
    {
        private readonly string _fileName = "ViaBtcConfig.json";
        private static LocalConfig _instance = null;
        private static readonly object _lockObject = new object();

        private Settings _settings = null;

        private LocalConfig()
        {
            string variableValue = Environment.GetEnvironmentVariable("ViaBtc", EnvironmentVariableTarget.User);
            if (variableValue == "local")
                _fileName = "ViaBtcConfig_debug.json";
            else
                _fileName = "ViaBtcConfig.json";
        }

        public static LocalConfig Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lockObject)
                    {
                        if (_instance == null)
                        {
                            _instance = new LocalConfig();
                        }
                    }
                }

                return _instance;
            }
        }

        public Settings GetSettings()
        {
            lock (_lockObject)
            {
                if (_settings == null)
                {
                    _settings = SerializerService.ReadFromJsonFile<Settings>(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _fileName));
                }

                return _settings;
            }
        }

        public void Save()
        {
            lock (_lockObject)
            {
                if (_settings == null)
                    return;

                SerializerService.WriteToJsonFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _fileName), _settings);
            }
        }
    }
}
