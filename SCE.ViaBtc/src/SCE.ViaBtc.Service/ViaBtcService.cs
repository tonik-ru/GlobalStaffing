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
        private CancellationTokenSource _ctsTelegram;
        private WcfListener _viaBtcListener;
        private static object _lockObject = new object();

        private Thread processingWcfService;
        private Thread processingTelegramBot;
        private Thread processingTelegramNotifications;
        private Thread processingPushViaBtcToken;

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

        private void tmrViaBtcTokenPush_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            lock (_lockObject)
                if (processingPushViaBtcToken == null || !processingPushViaBtcToken.IsAlive)
                {
                    StartPushViaBtcToken();
                }
        }

        private void EnableTimers()
        {
            tmrMain.Enabled = true;
            tmrTelegramUsers.Enabled = true;
            tmrViaBtcTokenPush.Enabled = true;
        }

        private void DisableTimers()
        {
            tmrMain.Enabled = false;
            tmrTelegramUsers.Enabled = false;
            tmrViaBtcTokenPush.Enabled = false;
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

        private void StartPushViaBtcToken()
        {
            processingPushViaBtcToken = new Thread(() =>
                {
                    try
                    {
                        var sett = LocalConfig.Instance.GetSettings();
                        foreach (var viaBtcUser in sett?.ViaBtcUsers)
                        {
                            try
                            {
                                if (!viaBtcUser.IsBusy && viaBtcUser.ViaBtcSomeAccToPushApis > 0 && viaBtcUser.ViaBtcTokenInfo.ViaBtcTokenIsActive)
                                {
                                    viaBtcUser.IsBusy = true;
                                    ViaBtcClient client = new ViaBtcClient(viaBtcUser.ViaBtcTokenInfo.ViaBtcToken);
                                    var response = client.SetUserId(new SetUserIdRequest { id = viaBtcUser.ViaBtcSomeAccToPushApis }).GetAwaiter().GetResult();

                                    if (response.Code == 401)
                                        viaBtcUser.ViaBtcTokenInfo.ViaBtcTokenIsActive = false;
                                    else if (response.Code != 0)
                                    {
                                        _logger.LogError($"Unexpected error with push token for account [{viaBtcUser.Email}]." +
                                                         $" AccountId [{viaBtcUser.ViaBtcSomeAccToPushApis}]. " +
                                                         $"Code [{response.Code}]. Message [{response.Message}]",
                                            null);
                                    }
                                }
                            }
                            catch (Exception exc)
                            {
                                EventLog.WriteEntry($"StartPushViaBtcToken Error - [{exc.Message}]. User - [{viaBtcUser.Email}]", EventLogEntryType.Error);
                                _logger?.LogError($"{SERVICE_NAME}[StartPushViaBtcToken] Unexpected error!. User - [{viaBtcUser.Email}]", exc);
                                processingPushViaBtcToken = null;
                            }
                            finally
                            {
                                viaBtcUser.IsBusy = false;
                            }
                        }
                    }
                    catch (Exception exc)
                    {
                        EventLog.WriteEntry($"StartPushViaBtcToken Error - [{exc.Message}]", EventLogEntryType.Error);
                        _logger?.LogError($"{SERVICE_NAME}[StartPushViaBtcToken] Unexpected error!.", exc);
                        processingPushViaBtcToken = null;
                    }
                });

            processingPushViaBtcToken.Start();
        }

        #endregion

    }
}
