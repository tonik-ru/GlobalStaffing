#region using

using SCE.ViaBtc.Common.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SCE.ViaBtc.Common.Models;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Extensions.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.InlineQueryResults;
using Telegram.Bot.Types.ReplyMarkups;

#endregion

namespace SCE.ViaBtc.Common.Services
{
    public class TelegramBotService
    {
        private static List<ViaBtcUser> _telegramUsers = new List<ViaBtcUser>();
        private TelegramBotClient _bot;

        public async Task StartListen(string botToken, CancellationTokenSource cts)
        {
            var sett = LocalConfig.Instance.GetSettings();

            foreach (var viaBtcUser in sett.ViaBtcUsers)
            {
                _telegramUsers.Add(new ViaBtcUser
                {
                    ApiKey = viaBtcUser.ApiKey,
                    TelegramUser = viaBtcUser.TelegramUser != null
                        ? new TelegramUser { UserId = viaBtcUser.TelegramUser.UserId }
                        : null
                });
            }

            _bot = new TelegramBotClient(botToken);
            User me = await _bot.GetMeAsync();
            // StartReceiving does not block the caller thread. Receiving is done on the ThreadPool.
            ReceiverOptions receiverOptions = new ReceiverOptions() { AllowedUpdates = { } };
            _bot.StartReceiving(HandleUpdateAsync,
                               HandleErrorAsync,
                               receiverOptions,
                               cts.Token);
        }


        public void NotifyAllUsers()
        {
            var sett = LocalConfig.Instance.GetSettings();
            foreach (var telegramUser in _telegramUsers)
            {
                var viaBtcUser = sett.ViaBtcUsers.Find(u => telegramUser.TelegramUser != null && string.Equals(u.ApiKey, telegramUser.ApiKey));
                if (viaBtcUser == null) continue;

                if (viaBtcUser.TelegramUser == null || viaBtcUser.TelegramUser.UserId != telegramUser.TelegramUser.UserId)
                    viaBtcUser.TelegramUser = new TelegramUser { UserId = telegramUser.TelegramUser.UserId };
            }

            foreach (var viaBtcUser in sett.ViaBtcUsers)
            {
                if (viaBtcUser.TelegramUser != null && (!viaBtcUser.ViaBtcTokenInfo.ViaBtcTokenIsActive || !viaBtcUser.AntpoolTokenInfo.ViaBtcTokenIsActive))
                {
                    var telegramUser = _telegramUsers.Find(u => u.TelegramUser?.UserId == viaBtcUser.TelegramUser.UserId).TelegramUser;
                    if (telegramUser.LastNotifyMessageSend.AddMinutes(sett.TelegramBotMessageFreqInMinutes) >= DateTime.Now) continue;

                    telegramUser.LastNotifyMessageSend = DateTime.Now;
                    viaBtcUser.TelegramUser.LastNotifyMessageSend = DateTime.Now;
                    _bot.SendTextMessageAsync(chatId: viaBtcUser.TelegramUser.UserId,
                        text: $"You need to update {(!viaBtcUser.ViaBtcTokenInfo.ViaBtcTokenIsActive ? "ViaBtc" : "Antpool")} token for - {viaBtcUser.Email}");

                }
            }
        }

        private static Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            string errorMessage;
            switch (exception)
            {
                case ApiRequestException apiRequestException:
                    errorMessage =
                        $"Telegram API Error:\n[{apiRequestException.ErrorCode}]\n{apiRequestException.Message}";
                    break;
                default:
                    errorMessage = exception.ToString();
                    break;
            }

            Console.WriteLine(errorMessage);
            return Task.CompletedTask;
        }

        private static async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            Task handler;
            switch (update.Type)
            {
                case UpdateType.Message:
                    handler = BotOnMessageReceived(botClient, update.Message);
                    break;
                case UpdateType.EditedMessage:
                    handler = BotOnMessageReceived(botClient, update.EditedMessage);
                    break;
                default:
                    handler = UnknownUpdateHandlerAsync(botClient, update);
                    break;
            }

            try
            {
                await handler;
            }
            catch (Exception exception)
            {
                await HandleErrorAsync(botClient, exception, cancellationToken);
            }
        }

        private static async Task BotOnMessageReceived(ITelegramBotClient botClient, Message message)
        {
            if (message.Type != MessageType.Text)
                return;

            Task<Message> action;

            var authorizedUser = _telegramUsers.Find(u => u.TelegramUser?.UserId == message.Chat.Id);
            if (authorizedUser == null)
            {
                var existingUserApiKey = _telegramUsers.Find(u => string.Equals(u.ApiKey, message.Text));
                if (existingUserApiKey == null)
                {
                    action = Authorize(botClient, message);
                }
                else
                {
                    if (existingUserApiKey.TelegramUser == null)
                    {
                        existingUserApiKey.TelegramUser = new TelegramUser { UserId = message.Chat.Id };
                        action = WelcomeMessage(botClient, message);
                    }
                    else
                        action = AuthorizedMessage(botClient, message);
                }
            }
            else
                action = AuthorizedMessage(botClient, message);

            Message sentMessage = await action;
        }

        static async Task<Message> Authorize(ITelegramBotClient bot, Message message)
        {
            return await bot.SendTextMessageAsync(chatId: message.Chat.Id,
                text: "Please Write Api Key");
        }

        static async Task<Message> WelcomeMessage(ITelegramBotClient bot, Message message)
        {
            return await bot.SendTextMessageAsync(chatId: message.Chat.Id,
                text: "Api key is valid. You will receive token notifications");
        }

        static async Task<Message> AuthorizedMessage(ITelegramBotClient bot, Message message)
        {
            return await bot.SendTextMessageAsync(chatId: message.Chat.Id,
                text: "You are already authorized! No more actions needed!");
        }

        private static async Task BotOnCallbackQueryReceived(ITelegramBotClient botClient, CallbackQuery callbackQuery)
        {
            await botClient.AnswerCallbackQueryAsync(
                callbackQueryId: callbackQuery.Id,
                text: $"Received {callbackQuery.Data}");

            await botClient.SendTextMessageAsync(
                chatId: callbackQuery.Message.Chat.Id,
                text: $"Received {callbackQuery.Data}");
        }

        private static Task UnknownUpdateHandlerAsync(ITelegramBotClient botClient, Update update)
        {
            Console.WriteLine($"Unknown update type: {update.Type}");
            return Task.CompletedTask;
        }
    }
}
