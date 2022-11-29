using PaymentGatewayTester.Helpers;
using System;
using System.Windows.Forms;
using Newtonsoft.Json;
using PaymentGatewayClient;
using PaymentGatewayClient.Model;
using System.Linq;
using PaymentGatewayTester.Views;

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

                var createChargeResponse = await _apiClient.CreateCharge(new CreateChargeRequest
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
                _settings.SettleChargeTrackUrl = null;
                _settings.SettleChargeChargeId = createChargeResponse.ChargeId.ToString();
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

                var settleChargeResponse = await _apiClient.SettleCharge(new CreateSettleRequest
                {
                    ChargeId = chargeId
                });

                _settings.SettleChargeResponse = JsonConvert.SerializeObject(settleChargeResponse, Formatting.Indented);
                _settings.SettleChargeTrackUrl = settleChargeResponse.TrackUrl;
                if (!string.IsNullOrEmpty(settleChargeResponse.Authorization3dsUrl))
                    System.Diagnostics.Process.Start(settleChargeResponse.Authorization3dsUrl);
            }
            catch (Exception exc)
            {
                _settings.SettleChargeResponse = exc.ToString();
            }

            buttonSettleChargeSendRequest.Enabled = true;
            RefreshBindings();
        }

        #endregion

        #region Get Refund Details

        private async void buttonGetRefundDetailsSendRequest_Click(object sender, EventArgs e)
        {
            InitializeApiClient();
            buttonCreateRefundSendRequest.Enabled = false;

            try
            {
                //int.TryParse(_settings.GetRefundDetailsChargeId, out int chargeId);

                //var getRefundDetailsesponse = await _apiClient.GetRefundDetails(new CreateRefundRequest
                //{
                //    ChargeId = chargeId
                //});

                //_settings.GetRefundDetailsResponse = JsonConvert.SerializeObject(getRefundDetailsesponse, Formatting.Indented);
            }
            catch (Exception exc)
            {
                _settings.CreateRefundResponse = exc.ToString();
            }

            buttonCreateRefundSendRequest.Enabled = false;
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
                int.TryParse(_settings.CreateRefundChargeId, out int chargeId);

                var createRefundResponse = await _apiClient.CreateRefund(new CreateRefundRequest
                {
                    ChargeId = chargeId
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

        #region Save Invoice And Get Payment

        private async void buttonSaveInvoiceAndGetPaymentSendRequest_Click(object sender, EventArgs e)
        {
            InitializeApiClient();
            buttonSaveInvoiceAndGetPaymentSendRequest.Enabled = false;

            try
            {
                var invoiceDate = DateTime.Parse(_settings.SaveInvoiceAndGetPaymentInvoiceDate);
                var expirationDate = DateTime.Parse(_settings.SaveInvoiceAndGetPaymentExpirationDate);
                var dueDate = DateTime.Parse(_settings.SaveInvoiceAndGetPaymentDueDate);

                var saveInvoiceAndGetPaymentResponse = await _apiClient.SaveInvoiceAndGetPayment(new SaveInvoiceRequest
                {
                    FirstName = _settings.SaveInvoiceAndGetPaymentFirstName,
                    LastName = _settings.SaveInvoiceAndGetPaymentLastName,
                    Email = _settings.SaveInvoiceAndGetPaymentEmail,
                    Phone = _settings.SaveInvoiceAndGetPaymentPhone,
                    Street1 = _settings.SaveInvoiceAndGetPaymentStreet1,
                    Street2 = _settings.SaveInvoiceAndGetPaymentStreet2,
                    Country = _settings.SaveInvoiceAndGetPaymentCountry,
                    City = _settings.SaveInvoiceAndGetPaymentCity,
                    State = _settings.SaveInvoiceAndGetPaymentState,
                    PostalCode = _settings.SaveInvoiceAndGetPaymentPostalCode,
                    Card = new DebitCard
                    {
                        Number = _settings.SaveInvoiceAndGetPaymentCardNumber,
                        Month = _settings.SaveInvoiceAndGetPaymentCardMonth,
                        Year = _settings.SaveInvoiceAndGetPaymentCardYear,
                        Cvv = _settings.SaveInvoiceAndGetPaymentCardCvv
                    },
                    InvoiceDate = invoiceDate,
                    DueDate = dueDate,
                    ExpirationDate = expirationDate,
                    Items = _settings.SaveInvoiceAndGetPaymentItems.Select(i => new InvoiceItem
                    { Description = i.Description, Note = i.Note, Price = i.Price, Qty = i.Qty }
                    ).ToList()
                });

                _settings.SaveInvoiceAndGetPaymentResponse = JsonConvert.SerializeObject(saveInvoiceAndGetPaymentResponse, Formatting.Indented);
            }
            catch (Exception exc)
            {
                _settings.SaveInvoiceAndGetPaymentResponse = exc.ToString();
            }

            buttonSaveInvoiceAndGetPaymentSendRequest.Enabled = true;
            RefreshBindings();
        }

        #endregion

        #region Save Invoice Payment

        private async void buttonSaveInvoicePaymentSendRequest_Click(object sender, EventArgs e)
        {
            InitializeApiClient();
            buttonSaveInvoicePaymentSendRequest.Enabled = false;

            try
            {
                var saveInvoicePaymentResponse = await _apiClient.SaveInvoicePayment(new SaveInvoicePaymentRequest
                {
                    InvoiceId = _settings.SaveInvoicePaymentInvoiceId,
                    CoinCode = _settings.SaveInvoicePaymentCoinCode,
                    Network = _settings.SaveInvoicePaymentNetwork
                });

                _settings.SaveInvoicePaymentResponse = JsonConvert.SerializeObject(saveInvoicePaymentResponse, Formatting.Indented);
            }
            catch (Exception exc)
            {
                _settings.SaveInvoicePaymentResponse = exc.ToString();
            }

            buttonSaveInvoicePaymentSendRequest.Enabled = true;
            RefreshBindings();
        }

        private void buttonSaveInvoiceAndGetPaymentAddItem_Click(object sender, EventArgs e)
        {
            var newItem = Models.TestSettings.InvoiceItem;
            InvoiceItemForm form = new InvoiceItemForm(newItem);
            form.ShowDialog();
            if (form.DialogResult == System.Windows.Forms.DialogResult.OK)
            {
                _settings.SaveInvoiceAndGetPaymentItems.Add(newItem);
            }
    
            RefreshBindings();
        }

        private void buttonSaveInvoiceAndGetPaymentRemoveItem_Click(object sender, EventArgs e)
        {
            _settings.SaveInvoiceAndGetPaymentItems.Remove(_settings.SaveInvoiceAndGetPaymentSelectedItem);
            RefreshBindings();
        }

        private void listBoxSaveInvoiceAndGetPaymentItems_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (sender is ListBox lb)
            {
                if (_settings.SaveInvoiceAndGetPaymentSelectedItem == (Models.InvoiceItem)lb.SelectedItem) return;

                _settings.SaveInvoiceAndGetPaymentSelectedItem = (Models.InvoiceItem)lb.SelectedItem;
            }

            RefreshBindings();
        }


        #endregion

        private async void btnAuthCharge_Click(object sender, EventArgs e)
        {
            InitializeApiClient();
            btnAuthCharge.Enabled = false;

            try
            {
                //int.TryParse(_settings.auth, out int chargeId);

                var res = await _apiClient.AuthorizeCharge(new AuthorizeChargeRequest
                {
                    ChargeId = _settings.AuthChargeId,
                    Card2fa = _settings.AuthCard2fa,
                    Sms = _settings.AuthSms
                });

                _settings.AuthChargeResponse = JsonConvert.SerializeObject(res, Formatting.Indented);
            }
            catch (Exception exc)
            {
                _settings.AuthChargeResponse = exc.ToString();
            }

            btnAuthCharge.Enabled = true;
            RefreshBindings();
        }

        private void lnkTrackTransfer_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            System.Diagnostics.Process.Start(_settings.SettleChargeTrackUrl);
        }

        private async void btnGetOrderStatus_Click(object sender, EventArgs e)
        {
            InitializeApiClient();
            btnGetOrderStatus.Enabled = false;

            try
            {
                int.TryParse(_settings.SettleChargeChargeId, out int chargeId);

                var res = await _apiClient.GetChargeStatus(new GetChargeStatusRequest
                {
                    ChargeId = chargeId,
                });

                _settings.SettleChargeTrackUrl = res.TrackUrl;
                _settings.SettleChargeResponse = JsonConvert.SerializeObject(res, Formatting.Indented);
            }
            catch (Exception exc)
            {
                _settings.SettleChargeResponse = exc.ToString();
            }

            btnGetOrderStatus.Enabled = true;
            RefreshBindings();
        }
    }
}
