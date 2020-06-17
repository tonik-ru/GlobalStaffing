Imports System.Data.SqlClient
Imports VaultClient

Public Class NewCustomer
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

            If Page.IsPostBack Then
                If txtName.Text.Trim = "" Then
                    Master.ShowError("Name required")
                    Exit Sub
                End If

                Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


                Dim customerID As Integer
                Dim privateAddressID As Integer
                Dim publicAddressID As Integer
                Dim userID As Integer = SessionBasket.CurrentVisitor.User.ID
                Dim appID As Integer

                Dim entryWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync("usdc").GetAwaiter.GetResult
                Dim refundWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync("usdc").GetAwaiter.GetResult
                Dim investWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync("usdc").GetAwaiter.GetResult

                Dim serviceWallet As String = If(txtServiceWallet.Text.Trim = "", "0xDdE504d0d6111c445199aA25e044691cfB6a720e", "")
                Dim feeServiceWallet As String = "0xe0a4c097a3c82bab66e90aad29559245f84fd36e"

                Dim exchangeSecretKeyID As String = ""
                If txtExchangeSecret.Text <> "" Then
                    Dim temp As IStorageKey = vault.AddString(txtExchangeSecret.Text)
                    exchangeSecretKeyID = temp.EncodedKey
                End If

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@versionStamp", 0))
                params.Add(New SqlParameter("@name", txtName.Text))
                params.Add(New SqlParameter("@activeStatus", 1))
                params.Add(New SqlParameter("@tierID", 1))
                params.Add(New SqlParameter("@themeID", SessionBasket.CurrentTheme("").ID))
                params.Add(New SqlParameter("@entryWallet", entryWallet.Address))
                params.Add(New SqlParameter("@privateKeyID", entryWallet.EncodedKey))
                params.Add(New SqlParameter("@serviceWallet", serviceWallet))
                params.Add(New SqlParameter("@feeserviceWallet", feeServiceWallet))
                params.Add(New SqlParameter("@serviceFee", Val(txtServiceFee.Text)))
                params.Add(New SqlParameter("@taxFee", Val(txtTaxFee.Text)))
                params.Add(New SqlParameter("@exchangeFee", Val(txtExchangeFee.Text)))
                params.Add(New SqlParameter("@fiatCode", "USD"))
                params.Add(New SqlParameter("@startDate", Today))
                params.Add(New SqlParameter("@refundWallet", refundWallet.Address))
                params.Add(New SqlParameter("@refundWalletPrivateKeyID", refundWallet.EncodedKey))
                params.Add(New SqlParameter("@exchangeApiKey", txtExchangeAPIKey.Text))
                'params.Add(New SqlParameter("@exchangeProxy", txtExchangeProxy.Text))
                params.Add(New SqlParameter("@exchangeSecretKeyID", exchangeSecretKeyID))
                params.Add(New SqlParameter("@updateBy", userID))

                params.Add(New SqlParameter("@feeReplenishMin", 0))
                params.Add(New SqlParameter("@feeReplenishAmount", 20))
                params.Add(New SqlParameter("@feeExchange", 100))
                params.Add(New SqlParameter("@feeExchangeMin", 3))
                params.Add(New SqlParameter("@feeExchangeMax", 0))
                params.Add(New SqlParameter("@feeExchangeType", 2))
                params.Add(New SqlParameter("@feeWallet", 0.5))
                params.Add(New SqlParameter("@feeWalletMax", 0))
                params.Add(New SqlParameter("@feeWalletMin", 0))
                params.Add(New SqlParameter("@feeWalletType", 4))
                params.Add(New SqlParameter("@feeAnonymous", 100))
                params.Add(New SqlParameter("@feeAnonymousMin", 3))
                params.Add(New SqlParameter("@feeAnonymousMax", 0))
                params.Add(New SqlParameter("@feeAnonymousType", 2))
                params.Add(New SqlParameter("@feeCard", 2))
                params.Add(New SqlParameter("@feeCardType", 0.5))
                params.Add(New SqlParameter("@feeWithdrawCB", 1))
                params.Add(New SqlParameter("@feeWithdrawCBType", 4))
                params.Add(New SqlParameter("@feeWithdrawCBMax", 0))
                params.Add(New SqlParameter("@feeWithdrawCBMin", 0))
                params.Add(New SqlParameter("@feeWithdrawSWusdc", 0.3))
                params.Add(New SqlParameter("@feeWithdrawSWusdcType", 3))
                params.Add(New SqlParameter("@feeWithdrawSWusdcMax", 30))
                params.Add(New SqlParameter("@feeWithdrawSWusdcMin", 2))
                params.Add(New SqlParameter("@feeWithdrawSWoth", 1))
                params.Add(New SqlParameter("@feeWithdrawSWothType", 3))
                params.Add(New SqlParameter("@feeWithdrawSWothMax", 0))
                params.Add(New SqlParameter("@feeWithdrawSWothMin", 2))


                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
                customerID = DT.Rows(0).Item("id")

                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", customerID))
                params.Add(New SqlParameter("@company", "Income"))
                params.Add(New SqlParameter("@name", "Income"))
                params.Add(New SqlParameter("@createBy", userID))
                params.Add(New SqlParameter("@type", 1))
                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                privateAddressID = DT.Rows(0).Item("id")

                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", customerID))
                params.Add(New SqlParameter("@company", "Income"))
                params.Add(New SqlParameter("@name", "Income"))
                params.Add(New SqlParameter("@createBy", userID))
                params.Add(New SqlParameter("@type", 2))
                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                publicAddressID = DT.Rows(0).Item("id")


                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@versionStamp", 0))
                params.Add(New SqlParameter("@customerID", customerID))
                params.Add(New SqlParameter("@addressID", privateAddressID))
                params.Add(New SqlParameter("@publicAddressID", publicAddressID))
                params.Add(New SqlParameter("@type", 1))
                params.Add(New SqlParameter("@name", "Income"))
                params.Add(New SqlParameter("@destinationWallet", entryWallet.Address))
                params.Add(New SqlParameter("@createBy", userID))
                params.Add(New SqlParameter("@toCoinCode", "USDC"))
                params.Add(New SqlParameter("@fiatLimit7day", 0))
                params.Add(New SqlParameter("@fiatLimit30day", 0))
                params.Add(New SqlParameter("@locked", 1))
                params.Add(New SqlParameter("@incomingTransfer", 1))
                params.Add(New SqlParameter("@anonymousType", 0))
                DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)


                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", customerID))
                params.Add(New SqlParameter("@groupID", DBNull.Value))
                params.Add(New SqlParameter("@name", "Savings Wallet " & Right(investWallet.Address, 5)))
                params.Add(New SqlParameter("@updateBy", userID))
                params.Add(New SqlParameter("@SecretKeyID", investWallet.EncodedKey))
                params.Add(New SqlParameter("@BankID", investWallet.address))
                params.Add(New SqlParameter("@locked", 1))
                DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
                appID = DT.Rows(0).Item("id")

                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", customerID))
                params.Add(New SqlParameter("@typeID", 3))
                params.Add(New SqlParameter("@updateBy", userID))
                params.Add(New SqlParameter("@name", "Savings"))
                params.Add(New SqlParameter("@investAPR", 4.5))
                params.Add(New SqlParameter("@appID", appID))
                DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)


                Master.ShowInfo("Customer was created successfully" &
                                "<br/><br/>Entry Wallet: " & entryWallet.Address & "<br/>Entry Wallet Private Key: " & entryWallet.Wallet.privateKey &
                                "<br/><br/>Refund Wallet: " & refundWallet.Address & "<br/>Refund Wallet Private Key: " & refundWallet.Wallet.privateKey &
                                "<br/><br/>Invest Wallet: " & investWallet.Address & "<br/>Invest Wallet Private Key: " & investWallet.Wallet.privateKey)

                PopulateDefaults()
            Else
                PopulateDefaults()
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub PopulateDefaults()
        txtName.Text = ""
        txtServiceFee.Text = 0
        txtExchangeFee.Text = 0
        txtTaxFee.Text = 0
        txtServiceWallet.Text = ""
        txtExchangeAPIKey.Text = ""
        txtExchangeProxy.Text = ""
        txtExchangeSecret.Text = ""
    End Sub
End Class