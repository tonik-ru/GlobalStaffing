#region using

using System;
using System.Diagnostics;
using System.IO;
using System.ServiceProcess;
using System.Threading;
using SCE.ViaBtc.Common.Models;
using SCE.ViaBtc.Common.Models.ViaBtc;
using SCE.ViaBtc.Common.Services;

#endregion     

namespace SCE.ViaBtc.Service
{
    public partial class ViaBtcService : ServiceBase
    {

        #region Fields and properties

        private const string SERVICE_NAME = "SCE.ViaBtc.Service";
        private Settings _settings;
        private FileLogger _logger;
        private TelegramBotService _bot;
        private RefreshTokenService _refreshTokenService;
        private CancellationTokenSource _ctsTelegram;
        private WcfListener _viaBtcListener;
        private static object _lockObject = new object();

        private Thread processingWcfService;
        private Thread processingTelegramBot;
        private Thread processingTelegramNotifications;
        private Thread processingPushViaBtcToken;
        private Thread processingRefreshViaBtcToken;

        public bool IsDebugMode { get; set; } = false;

        #endregion

        #region ctors

        static ViaBtcService()
        {
            AppDomain.CurrentDomain.UnhandledException += AppDomainUnhandledException;
        }

        public ViaBtcService()
        {
            InitializeComponent();
            this.CanPauseAndContinue = true;
            _logger = new FileLogger();
            _bot = new TelegramBotService();
            _refreshTokenService = new RefreshTokenService();
        }

        #endregion

        #region Service Handlers

        private static void AppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            EventLog.WriteEntry(SERVICE_NAME, $@"{DateTime.Now:O} - {e.ExceptionObject}{Environment.NewLine}", EventLogEntryType.Error);
            File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    $"{SERVICE_NAME}_UnhandledExceptions.log"),
                $@"{DateTime.Now:O} - {e.ExceptionObject}{Environment.NewLine}");
        }

        protected override void OnStart(string[] args)
        {
            StartImp();
        }

        public void Start()
        {
            StartImp();
        }

        private void StartImp()
        {
            try
            {
                //System.Diagnostics.Debugger.Launch();
                EventLog.WriteEntry("Service Started", EventLogEntryType.Information);
                _logger?.LogInfo($"{SERVICE_NAME}[OnStart]...");
                _settings = LocalConfig.Instance.GetSettings();

                EnableTimers();
            }
            catch (Exception exc)
            {
                _logger?.LogError($"[{SERVICE_NAME}][OnStart] Unexpected error!", exc);
                throw;
            }
        }

        protected override void OnStop()
        {
            try
            {
                EventLog.WriteEntry("Service Stopped", EventLogEntryType.Information);
                _logger?.LogInfo($"{SERVICE_NAME}[OnStop]...");

                DisableTimers();
                _ctsTelegram.Cancel();
                _viaBtcListener.StopListener();
                LocalConfig.Instance.Save();
            }
            catch (Exception exc)
            {
                _logger?.LogError($"{SERVICE_NAME}[OnStop] Unexpected error!", exc);
                throw;
            }
        }

        protected override void OnPause()
        {
            try
            {
                EventLog.WriteEntry("Service Paused", EventLogEntryType.Information);
                _logger?.LogInfo($"{SERVICE_NAME}[OnPause]...");

                DisableTimers();
                _ctsTelegram.Cancel();
                _viaBtcListener.StopListener();
                processingWcfService = null;
                processingTelegramBot = null;
                LocalConfig.Instance.Save();
            }
            catch (Exception exc)
            {
                _logger?.LogError($"{SERVICE_NAME}[OnPause] Unexpected error!", exc);
                throw;
            }
        }

        protected override void OnContinue()
        {
            try
            {
                EventLog.WriteEntry("Service Continued", EventLogEntryType.Information);
                _logger?.LogInfo($"{SERVICE_NAME}[OnContinue]...");

                _settings = LocalConfig.Instance.GetSettings();
                EnableTimers();
            }
            catch (Exception exc)
            {
                _logger?.LogError($"{SERVICE_NAME}[OnStop] Unexpected error!", exc);
                throw;
            }
        }

        #endregion

        #region Timers

        private void tmrMain_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            lock (_lockObject)
            {
                if (processingWcfService == null)
                {
                    StartViaBtcListener();
                }

                if (processingTelegramBot == null)
                {
                    if(!IsDebugMode)
                        StartTelegramBot();
                }
            }
        }

        private void tmrTelegramUsers_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            lock (_lockObject)
                if (processingTelegramNotifications == null || !processingTelegramNotifications.IsAlive)
                {
                    StartTelegramNotifications();
                }
        }

        private void tmrResfreshToken_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            lock (_lockObject)
                if (processingRefreshViaBtcToken == null || !processingRefreshViaBtcToken.IsAlive)
                {
                    StartResfreshToken();
                }
        }

        private void EnableTimers()
        {
            tmrMain.Enabled = true;
            if (!IsDebugMode)
                tmrTelegramUsers.Enabled = true;
            tmrResfreshToken.Enabled = true;
        }

        private void DisableTimers()
        {
            tmrMain.Enabled = false;
            tmrTelegramUsers.Enabled = false;
            tmrResfreshToken.Enabled = false;
        }

        #endregion

        #region Services

        private void StartViaBtcListener()
        {

            processingWcfService = new Thread(() =>
            {
                try
                {
                    _viaBtcListener = new WcfListener();
                    _viaBtcListener.StartListener(_settings.ViaBtcServiceHostUrl);
                }
                catch (Exception exc)
                {
                    EventLog.WriteEntry($"StartViaBtcListener Error - [{exc.Message}]", EventLogEntryType.Error);
                    _logger?.LogError($"{SERVICE_NAME}[StartViaBtcListener] Unexpected error!", exc);
                    processingWcfService = null;
                }
            });

            processingWcfService.Start();
        }

        private void StartTelegramBot()
        {
            processingTelegramBot = new Thread(() =>
            {
                try
                {
                    _ctsTelegram = new CancellationTokenSource();
                    _bot.StartListen(_settings.TelegramBotToken, _ctsTelegram).GetAwaiter().GetResult();
                }
                catch (Exception exc)
                {
                    EventLog.WriteEntry($"StartTelegramBot Error - [{exc.Message}]", EventLogEntryType.Error);
                    _logger?.LogError($"{SERVICE_NAME}[StartTelegramBot] Unexpected error!", exc);
                    processingTelegramBot = null;
                }
            });

            processingTelegramBot.Start();
        }

        private void StartTelegramNotifications()
        {
            processingTelegramNotifications = new Thread(() =>
                {
                    try
                    {
                        _bot.NotifyAllUsers();
                    }
                    catch (Exception exc)
                    {
                        EventLog.WriteEntry($"StartTelegramNotifications Error - [{exc.Message}]", EventLogEntryType.Error);
                        _logger?.LogError($"{SERVICE_NAME}[StartTelegramNotifications] Unexpected error!", exc);
                        processingTelegramNotifications = null;
                    }
                });

            processingTelegramNotifications.Start();
        }

        private void StartResfreshToken()
        {
            processingRefreshViaBtcToken = new Thread(() =>
            {
                try
                {
                    _refreshTokenService.ProcessRefresh();
                }
                catch (Exception exc)
                {
                    EventLog.WriteEntry($"StartResfreshToken Error - [{exc.Message}]", EventLogEntryType.Error);
                    _logger?.LogError($"{SERVICE_NAME}[StartResfreshToken] Unexpected error!", exc);
                    processingRefreshViaBtcToken = null;
                }
            });

            processingRefreshViaBtcToken.Start();
        }

        #endregion

    }
}
