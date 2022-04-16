using SCE.ViaBtc.Common.Models;
using System;
using System.IO;

namespace SCE.ViaBtc.Common.Services
{
    public class LocalConfig
    {
        private const string FILE_NAME = "ViaBtcConfig.json";

        private static LocalConfig _instance = null;
        private static readonly object _lockObject = new object();

        private Settings _settings = null;

        private LocalConfig()
        {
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
                    _settings = SerializerService.ReadFromJsonFile<Settings>(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FILE_NAME));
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

                SerializerService.WriteToJsonFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FILE_NAME), _settings);
            }
        }
    }
}
