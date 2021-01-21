using PaymentGatewayTester.Helpers;
using System;
using System.Windows.Forms;
using Newtonsoft.Json;
using PaymentGatewayTester.Models;

namespace PaymentGatewayTester
{
    public partial class Form1 : Form
    {
        private const string SettingFileName = "PaymentGatewayTesterSett.xml";
        private readonly Settings _settings;
        private ApiClient _apiClient;

        public Form1()
        {
            InitializeComponent();

            _settings = FileHelper.LoadSettings(SettingFileName);
            RefreshBindings();
        }

        protected void RefreshBindings()
        {
            bsSettings.DataSource = _settings;
            bsSettings.ResetBindings(false);
        }

        private void buttonSaveSettings_Click(object sender, EventArgs e)
        {
            FileHelper.SaveSettings(SettingFileName, _settings);
        }

        public void InitializeApiClient()
        {
            _apiClient = new ApiClient(_settings.GatewayUrl, _settings.GatewayApiKey, _settings.GatewaySecret);
        }

        #region Create Charge

        private async void buttonCreateChargeSendRequest_Click(object sender, EventArgs e)
        {
            InitializeApiClient();
            buttonCreateChargeSendRequest.Enabled = false;
            try
            {
                double.TryParse(_settings.CreateChargeAmount, out double amount);

                var createChargeResponse = await _apiClient.CreateCharge(new ChargeRequest
                {
                    FirstName = _settings.CreateChargeFirstName,
                    LastName = _settings.CreateChargeLastName,
                    Amount = amount,
                    Email = _settings.CreateChargeEmail,
                    Phone = _settings.CreateChargePhone,
                    Street1 = _settings.CreateChargeStreet1,
                    Street2 = _settings.CreateChargeStreet2,
                    Country = _settings.CreateChargeCountry,
                    City = _settings.CreateChargeCity,
                    State = _settings.CreateChargeState,
                    PostalCode = _settings.CreateChargePostalCode,
                    Card = new DebitCard
                    {
                        Number = _settings.CreateChargeCardNumber,
                        Month = _settings.CreateChargeCardMonth,
                        Year = _settings.CreateChargeCardYear,
                        Cvv = _settings.CreateChargeCardCvv
                    }
                });

                _settings.CreateChargeResponse = JsonConvert.SerializeObject(createChargeResponse, Formatting.Indented);
            }
            catch (Exception exc)
            {
                _settings.CreateChargeResponse = exc.ToString();
            }

            buttonCreateChargeSendRequest.Enabled = true;
            RefreshBindings();
        }

        #endregion

        #region Settle Charge

        private async void buttonSettleChargeSendRequest_Click(object sender, EventArgs e)
        {
            InitializeApiClient();
            buttonSettleChargeSendRequest.Enabled = false;

            try
            {
                int.TryParse(_settings.SettleChargeChargeId, out int chargeId);

                var settleChargeResponse = await _apiClient.SettleCharge(new SettleRequest
                {
                    ChargeId = chargeId
                });

                _settings.SettleChargeResponse = JsonConvert.SerializeObject(settleChargeResponse, Formatting.Indented);
            }
            catch (Exception exc)
            {
                _settings.SettleChargeResponse = exc.ToString();
            }

            buttonSettleChargeSendRequest.Enabled = true;
            RefreshBindings();
        }

        #endregion

        #region Create Refund

        private async void buttonCreateRefundSendRequest_Click(object sender, EventArgs e)
        {
            InitializeApiClient();
            buttonCreateRefundSendRequest.Enabled = false;

            try
            {
                int.TryParse(_settings.SettleChargeChargeId, out int chargeId);
                double.TryParse(_settings.CreateChargeAmount, out double amount);

                var createRefundResponse = await _apiClient.CreateRefund(new CreateRefundRequest
                {
                    ChargeId = chargeId,
                    Amount = amount
                });

                _settings.CreateRefundResponse = JsonConvert.SerializeObject(createRefundResponse, Formatting.Indented);
            }
            catch (Exception exc)
            {
                _settings.CreateRefundResponse = exc.ToString();
            }

            buttonCreateRefundSendRequest.Enabled = false;
            RefreshBindings();
        }

        #endregion

        #region Get Data

        private async void buttonGetDataSendRequest_Click(object sender, EventArgs e)
        {
            InitializeApiClient();
            buttonGetDataSendRequest.Enabled = false;

            try
            {
                var getDataResponse = await _apiClient.GetDataRequest(new GetDataRequest()
                {
                    ClientId = _settings.GetDataClientId
                });

                _settings.GetDataResponse = JsonConvert.SerializeObject(getDataResponse, Formatting.Indented);
            }
            catch (Exception exc)
            {
                _settings.GetDataResponse = exc.ToString();
            }

            buttonGetDataSendRequest.Enabled = true;
            RefreshBindings();
        }

        #endregion

        #region Set Data

        private async void buttonSetDataSendRequest_Click(object sender, EventArgs e)
        {
            InitializeApiClient();
            buttonSetDataSendRequest.Enabled = false;

            try
            {
                var setDataResponse = await _apiClient.SetDataRequest(new SetDataRequest
                {
                    FirstName = _settings.SetDataFirstName,
                    LastName = _settings.SetDataLastName,
                    Email = _settings.SetDataEmail,
                    Phone = _settings.SetDataPhone,
                    Street1 = _settings.SetDataStreet1,
                    Street2 = _settings.SetDataStreet2,
                    Country = _settings.SetDataCountry,
                    City = _settings.SetDataCity,
                    State = _settings.SetDataState,
                    PostalCode = _settings.SetDataPostalCode,
                    Card = new DebitCard
                    {
                        Number = _settings.SetDataCardNumber,
                        Month = _settings.SetDataCardMonth,
                        Year = _settings.SetDataCardYear,
                        Cvv = _settings.SetDataCardCvv
                    }
                });

                _settings.SetDataResponse = JsonConvert.SerializeObject(setDataResponse, Formatting.Indented);
            }
            catch (Exception exc)
            {
                _settings.SetDataResponse = exc.ToString();
            }

            buttonSetDataSendRequest.Enabled = true;
            RefreshBindings();
        }

        #endregion

    }
}
