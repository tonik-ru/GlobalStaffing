using System;
using System.Collections.Generic;
using GSCrypto = GlobalStaffingCrypto;

namespace PaymentGateway.Helpers
{
    public class DefaultData
    {
        public static List<GSCrypto.ExchangeService.InvoiceCurrency> GetDefaultInvoiceCurrencyCoins() {
            var coins = new List<GSCrypto.ExchangeService.InvoiceCurrency>();
            coins.Add(new GSCrypto.ExchangeService.InvoiceCurrency
            {
                Asset = new GSCrypto.ExchangeService.AssetInfo
                {
                    Asset = GSCrypto.ExchangeService.Asset.BTC,
                    ContractAddress = ""
                },
                AmountSuffixDigits = 3,
                ExtraChargePercent = 2,
                ExpireDate = DateTime.Now.AddHours(2)
            });
            coins.Add(new GSCrypto.ExchangeService.InvoiceCurrency
            {
                Asset = new GSCrypto.ExchangeService.AssetInfo
                {
                    Asset = GSCrypto.ExchangeService.Asset.USDC,
                    ContractAddress = ""
                },
                AmountSuffixDigits = 3,
                ExtraChargePercent = 0.1,
                ExpireDate = DateTime.Now.AddMinutes(45)
            });
            coins.Add(new GSCrypto.ExchangeService.InvoiceCurrency
            {
                Asset = new GSCrypto.ExchangeService.AssetInfo
                {
                    Asset = GSCrypto.ExchangeService.Asset.ETH,
                    ContractAddress = ""
                },
                AmountSuffixDigits = 3,
                ExtraChargePercent = 2,
                ExpireDate = DateTime.Now.AddMinutes(45)
            });
            coins.Add(new GSCrypto.ExchangeService.InvoiceCurrency
            {
                Asset = new GSCrypto.ExchangeService.AssetInfo
                {
                    Asset = GSCrypto.ExchangeService.Asset.USDT,
                    ContractAddress = ""
                },
                AmountSuffixDigits = 3,
                ExtraChargePercent = 0.1,
                ExpireDate = DateTime.Now.AddMinutes(45)
            });

            return coins;
        }
    }
}