Imports System.Data.SqlClient
Imports VaultClient

Public Class Settings
    Inherits PageBase

    Public HasPublicInvoice As Boolean
    Public CustomerID As Integer

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

            HasPublicInvoice = SessionBasket.CurrentVisitor?.ActiveCustomer?.HasPublicInvoice
            CustomerID = SessionBasket.CurrentVisitor?.ActiveCustomer?.ID

            If SessionBasket.CurrentVisitor.User?.SuperUser Then
                divCustomer.Visible = True
                lnkCustomer.Visible = True
            Else
                divCustomer.Visible = False
                lnkCustomer.Visible = False
            End If

            If SessionBasket.CurrentVisitor.User?.SuperUser OrElse SessionBasket.CurrentVisitor.ActiveCustomer?.Permission.AllowUsers Then
                divSecurity.Visible = True
                lnkSecurity.Visible = True
            Else
                divSecurity.Visible = False
                lnkSecurity.Visible = False
            End If

            If Page.IsPostBack = False Then
                BuildCustomer()
            Else
                Select Case hAction.Value
                    Case "customer"
                        SaveCustomer()
                    Case "qbURL"
                        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", C.ID))

                        If hActionValue.Value = 1 AndAlso txtCompanyPublic.Text.Replace(" ", "") <> "" Then
                            Dim X As New QbOnline.QbMain
                            Dim URL As String = X.GetLoginLinkUri(txtCompanyPublic.Text.Replace(" ", ""), "")
                            hRedirect.Value = URL

                            params.Add(New SqlParameter("@accountingCompanyPublic", txtCompanyPublic.Text.Replace(" ", "")))
                            params.Add(New SqlParameter("@accountingProxyPrivate", txtProxyPrivate.Text.Replace(" ", "")))
                            params.Add(New SqlParameter("@accountingProxyPublic", txtProxyPublic.Text.Replace(" ", "")))

                            params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
                            Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

                            C.TimeStamp = DT.Rows(0).Item("timeStamp")

                            SessionBasket.Visitor.IsDirty = True
                            SessionBasket.Visitor = SessionBasket.Visitor
                        ElseIf hActionValue.Value = 2 AndAlso txtCompanyPrivate.Text.Replace(" ", "") <> "" Then
                            Dim X As New QbOnline.QbMain
                            Dim URL As String = X.GetLoginLinkUri(txtCompanyPrivate.Text.Replace(" ", ""), "")
                            hRedirect.Value = URL

                            params.Add(New SqlParameter("@accountingCompanyPrivate", txtCompanyPrivate.Text.Replace(" ", "")))
                            params.Add(New SqlParameter("@accountingProxyPrivate", txtProxyPrivate.Text.Replace(" ", "")))
                            params.Add(New SqlParameter("@accountingProxyPublic", txtProxyPublic.Text.Replace(" ", "")))

                            params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
                            Dim dt As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

                            C.TimeStamp = DT.Rows(0).Item("timeStamp")

                            SessionBasket.Visitor.IsDirty = True
                            SessionBasket.Visitor = SessionBasket.Visitor
                        Else
                            Master.ShowError("Company is required")
                        End If
                    Case "qbReset"
                        SessionBasket.ResetQbCache()
                        Master.ShowInfo("Cache was cleared")
                    Case "newIncomeCategory"
                        Dim comp As String = ""
                        Dim token As String = ""
                        Dim proxy As String = ""
                        Select Case hActionValue.Value
                            Case "1"
                                token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
                                comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
                                proxy = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate
                            Case "2"
                                token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
                                comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
                                proxy = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic
                        End Select

                        Dim client As New QbOnline.QbMain
                        Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token, proxy)

                        Try
                            client.CreateCategory(qbClient, QbOnline.QbMain.eAccountType.Income, hActionValue2.Value, QbOnline.QbMain.eAccountClassification.Revenue)
                            SessionBasket.ResetQbCache()
                            Master.ShowInfo("Income Category saved")
                        Catch ex As Exception
                            Master.ShowError(ex.ToString)
                        End Try
                End Select

                hAction.Value = ""
                hActionValue.Value = ""
                hActionValue2.Value = ""
            End If

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub


    Private Sub PopulateQBO()
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        txtCompanyPublic.Text = C.AccountingCompanyPublic
        txtProxyPublic.Text = C.AccountingProxyPublic
        txtCompanyPrivate.Text = C.AccountingCompanyPrivate
        txtProxyPrivate.Text = C.AccountingProxyPrivate

        If C.AccountingTokenPublic <> "" Then
            txtCompanyPublic.ReadOnly = True
        End If
        If C.AccountingTokenPrivate <> "" Then
            txtCompanyPrivate.ReadOnly = True
        End If
        txtBillToHTML.Text = C.BillToHTML.Replace("<br/>", vbCrLf)

    End Sub
    Private Sub BuildCustomer()
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        txtWallet.Text = C.EntryWallet.Address
        txtPrivateKey.Text = ""
        If C.EntryWallet.PrivateKeyID <> "" Then
            txtPrivateKey.Attributes("placeholder") = "<hidden>"
        End If
        txtTempWallet.Text = C.TempWallet
        txtTempWalletPrivateKey.Text = ""
        If C.TempWalletPrivateKeyID <> "" Then
            txtTempWalletPrivateKey.Attributes("placeholder") = "<hidden>"
        End If
        txtRefundWallet.Text = C.RefundWallet
        txtRefundWalletPrivateKey.Text = ""
        If C.RefundWalletPrivateKeyID <> "" Then
            txtRefundWalletPrivateKey.Attributes("placeholder") = "<hidden>"
        End If
        txtServiceWallet.Text = C.ServiceWallet
        txtServiceFee.Text = C.ServiceFee
        txtTaxFee.Text = C.TaxFee
        txtExchangeFee.Text = C.ExchangeFee
        txtSignerEmail.Text = C.SignerEmail
        txtSignerName.Text = C.SignerName
        txtAPIkey.Text = C.APIKey
        If C.SecretKeyID <> "" Then
            txtSecret.Attributes("placeholder") = "<hidden>"
        End If
        txtProxy.Text = C.Proxy

        txtExchangeAPIKey.Text = C.exchangeApiKey
        If C.exchangeSecretKeyID <> "" Then
            txtExchangeSecret.Attributes("placeholder") = "<hidden>"
        End If
        txtExchangeProxy.Text = C.ExchangeProxy
        chkOutgoinAgreement.Checked = C.OutgoingAgreements


        txtEmail.Text = C.emailAddress
        txtEmailSecretCode.Text = C.emailSecurityCode
        txtMobile.Text = C.phoneMobile

        PopulateQBO()
    End Sub

    Private Sub SaveCustomer()
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer


        Dim keyID As String = ""
        If txtPrivateKey.Text <> "" Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            If String.IsNullOrEmpty(C.EntryWallet.PrivateKeyID) = False Then
                vault.RemoveData(New StorageKey(C.EntryWallet.PrivateKeyID))
            End If

            Dim temp As IStorageKey = vault.AddString(txtPrivateKey.Text)
            keyID = temp.EncodedKey
        End If

        Dim tempKeyID As String = ""
        If txtTempWalletPrivateKey.Text <> "" Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            If String.IsNullOrEmpty(C.TempWalletPrivateKeyID) = False Then
                vault.RemoveData(New StorageKey(C.TempWalletPrivateKeyID))
            End If

            Dim temp As IStorageKey = vault.AddString(txtTempWalletPrivateKey.Text)
            tempKeyID = temp.EncodedKey
        End If

        Dim refundKeyID As String = ""
        If txtRefundWalletPrivateKey.Text <> "" Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            If String.IsNullOrEmpty(C.RefundWalletPrivateKeyID) = False Then
                vault.RemoveData(New StorageKey(C.RefundWalletPrivateKeyID))
            End If

            Dim temp As IStorageKey = vault.AddString(txtRefundWalletPrivateKey.Text)
            refundKeyID = temp.EncodedKey
        End If

        Dim apiSecretKeyID As String = ""
        If txtSecret.Text <> "" Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            If String.IsNullOrEmpty(C.SecretKeyID) = False Then
                vault.RemoveData(New StorageKey(C.SecretKeyID))
            End If
            Dim temp As IStorageKey = vault.AddString(txtSecret.Text)
            apiSecretKeyID = temp.EncodedKey
        End If

        Dim exchangeSecretKeyID As String = ""
        If txtExchangeSecret.Text <> "" Then
            Dim vault As New DataManager(Nothing) With {
                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            If String.IsNullOrEmpty(C.ExchangeSecretKeyID) = False Then
                vault.RemoveData(New StorageKey(C.ExchangeSecretKeyID))
            End If
            Dim temp As IStorageKey = vault.AddString(txtExchangeSecret.Text)
            exchangeSecretKeyID = temp.EncodedKey
        End If

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", C.ID))
        params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
        params.Add(New SqlParameter("@entryWallet", txtWallet.Text.Trim))  'TODO: validate wallet type
        params.Add(New SqlParameter("@tempWallet", txtTempWallet.Text.Trim))  'TODO: validate wallet type
        params.Add(New SqlParameter("@refundWallet", txtRefundWallet.Text.Trim))  'TODO: validate wallet type
        If keyID <> "" Then
            params.Add(New SqlParameter("@privateKeyID", keyID))
            C.EntryWallet.PrivateKeyID = keyID
        End If
        If tempKeyID <> "" Then
            params.Add(New SqlParameter("@tempWalletPrivateKeyID", tempKeyID))
            C.TempWalletPrivateKeyID = tempKeyID
        End If
        If refundKeyID <> "" Then
            params.Add(New SqlParameter("@refundWalletPrivateKeyID", refundKeyID))
            C.RefundWalletPrivateKeyID = refundKeyID
        End If
        params.Add(New SqlParameter("@serviceWallet", txtServiceWallet.Text.Trim))  'TODO: validate wallet type
        params.Add(New SqlParameter("@serviceFee", Val(txtServiceFee.Text)))
        params.Add(New SqlParameter("@taxFee", Val(txtTaxFee.Text)))
        params.Add(New SqlParameter("@exchangeFee", Val(txtExchangeFee.Text)))
        params.Add(New SqlParameter("@billToHTML", txtBillToHTML.Text.Trim.Replace(vbCr, "").Replace(vbLf, "<br/>")))
        params.Add(New SqlParameter("@signerName", txtSignerName.Text.Trim))
        params.Add(New SqlParameter("@signerEmail", txtSignerEmail.Text.Trim))
        params.Add(New SqlParameter("@accountingCompanyPublic", txtCompanyPublic.Text.Replace(" ", "")))
        params.Add(New SqlParameter("@accountingCompanyPrivate", txtCompanyPrivate.Text.Replace(" ", "")))
        params.Add(New SqlParameter("@accountingProxyPrivate", txtProxyPrivate.Text.Replace(" ", "")))
        params.Add(New SqlParameter("@accountingProxyPublic", txtProxyPublic.Text.Replace(" ", "")))
        params.Add(New SqlParameter("@emailSecurityCode", txtEmailSecretCode.Text.Trim))
        params.Add(New SqlParameter("@emailAddress", txtEmail.Text.Trim))
        params.Add(New SqlParameter("@phoneMobile", txtMobile.Text.Trim))

        params.Add(New SqlParameter("@apiKey", txtAPIkey.Text))
        params.Add(New SqlParameter("@proxy", txtProxy.Text))
        If apiSecretKeyID <> "" Then
            params.Add(New SqlParameter("@secretKeyID", apiSecretKeyID))
            C.SecretKeyID = apiSecretKeyID
        End If
        params.Add(New SqlParameter("@exchangeApiKey", txtExchangeAPIKey.Text))
        params.Add(New SqlParameter("@exchangeProxy", txtExchangeProxy.Text))
        If exchangeSecretKeyID <> "" Then
            params.Add(New SqlParameter("@exchangeSecretKeyID", exchangeSecretKeyID))
            C.ExchangeSecretKeyID = exchangeSecretKeyID
        End If
        If chkOutgoinAgreement.Checked Then
            params.Add(New SqlParameter("@outgoingAgreements", 1))
        Else
            params.Add(New SqlParameter("@outgoingAgreements", 0))
        End If

        C.EntryWallet.Address = txtWallet.Text
        C.TempWallet = txtTempWallet.Text
        C.RefundWallet = txtRefundWallet.Text
        C.ServiceWallet = txtServiceWallet.Text
        C.ServiceFee = Val(txtServiceFee.Text)
        C.TaxFee = Val(txtTaxFee.Text)
        C.ExchangeFee = Val(txtExchangeFee.Text)
        C.BillToHTML = txtBillToHTML.Text.Replace(vbCr, "").Replace(vbLf, "<br/>")
        C.SignerName = txtSignerName.Text
        C.SignerEmail = txtSignerEmail.Text
        C.Proxy = txtProxy.Text
        C.ExchangeApiKey = txtExchangeAPIKey.Text
        C.ExchangeProxy = txtExchangeProxy.Text
        C.OutgoingAgreements = chkOutgoinAgreement.Checked

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
        C.TimeStamp = DT.Rows(0).Item("timeStamp")

        CType(Page.Master, SiteMaster).ShowInfo("Save Successful")

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor
    End Sub
End Class