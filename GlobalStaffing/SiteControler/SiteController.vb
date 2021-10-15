Imports System.Net.Http
Imports System.Web.Http

Public Class SiteController
    Inherits ApiController

    Public Function SafeFunction(func As Func(Of HttpResponseMessage)) As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, "Session Expired")
            End If

            Dim statusResponse As HttpResponseMessage = Nothing
            If siteCommon.CustomerStatusCheck(Request, False, statusResponse) = False Then
                Return statusResponse
            End If

            Return func()
        Catch ex As gsException
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        Catch ex As Exception When ex.Message.Contains("TES: ")
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        Catch ex As Exception
            Dim errID As Integer = LogError(ex.ToString)

            If HttpContext.Current.Request.IsLocal Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, "Unexpected error occured. Error reference Code - " & errID, ex)
            Else
                Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, "Unexpected error occured. Error reference Code - " & errID)
            End If
        End Try
    End Function

    Private Function LogError(Text As String) As Integer
        Dim Customer As String
        Dim customerID As Integer
        Dim User As String
        Dim userID As Integer
        Try
            customerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID
            Customer = SessionBasket.CurrentVisitor.ActiveCustomer.Name & " (" & SessionBasket.CurrentVisitor.ActiveCustomer.ID & ")"
        Catch ex As Exception
            Customer = "n/a"
        End Try
        Try
            userID = SessionBasket.CurrentVisitor.User.ID
            User = SessionBasket.CurrentVisitor.User.Username & " (" & SessionBasket.CurrentVisitor.User.ID & ")"
        Catch ex As Exception
            User = "n/a"
        End Try

        Dim errID As Integer = 0
        Try
            Dim CN As New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlClient.SqlParameter)
            If customerID > 0 Then params.Add(New SqlClient.SqlParameter("@customerID", customerID))
            If userID > 0 Then params.Add(New SqlClient.SqlParameter("@userID", userID))
            params.Add(New SqlClient.SqlParameter("@url", Web.HttpContext.Current.Request.Url.ToString))
            params.Add(New SqlClient.SqlParameter("@txt", Text))
            Dim DT = DB.ExecuteDT(CN, "spSaveErrorLog", params.ToArray)
            errID = DT.rows(0)("id")
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\controllerError.txt", Now & " user: " & User & " customer: " & Customer & " url: " & Web.HttpContext.Current.Request.Url.ToString & vbCrLf & ex.ToString & vbCrLf & "============" & vbCrLf)
            errID = 0
        End Try

        If errID = 0 Then
            IO.File.AppendAllText("c:\log\controllerError.txt", Now & " user: " & User & " customer: " & Customer & " url: " & Web.HttpContext.Current.Request.Url.ToString & vbCrLf & Text & vbCrLf & "============" & vbCrLf)
        End If

        Return errID
    End Function

#Region "Common"

    <HttpPost> <ActionName("availbalance")>
    Public Function AvailableBalance() As HttpResponseMessage
        Return SafeFunction(Function() siteCommon.AvailableBalance(Request))
    End Function

    <HttpPost> <ActionName("gasHeatmap")>
    Public Function GasHeatmap() As HttpResponseMessage
        Return SafeFunction(Function() siteCommon.GasHeatmap(Request))
    End Function

    <HttpGet> <ActionName("qrimg")>
    Public Function QRImg() As HttpResponseMessage
        Return SafeFunction(Function() siteCommon.QRImg(Request))
    End Function

    <HttpPost> <ActionName("checkProxy")>
    Public Function checkProxy() As HttpResponseMessage
        Return SafeFunction(Function() siteCommon.CheckProxy(Request))
    End Function
    <HttpPost> <ActionName("checkAppAPI")>
    Public Function CheckAppAPI() As HttpResponseMessage
        Return SafeFunction(Function() siteCommon.CheckAppAPI(Request))
    End Function


    <HttpPost> <ActionName("GetWallet")>
    Public Function GetWallet() As HttpResponseMessage
        Return SafeFunction(Function() siteCommon.GetWallet(Request))
    End Function

    <HttpPost> <ActionName("availableFee")>
    Public Function AvailableFees() As HttpResponseMessage
        Return SafeFunction(Function() siteCommon.AvailableFees(Request))
    End Function

    <HttpPost> <ActionName("getDictionary")>
    Public Function GetDictionary() As HttpResponseMessage
        Return SafeFunction(Function() siteCommon.GetDictionary(Request))
    End Function

    '<HttpPost> <ActionName("2fa")>
    'Public Function TwoFactorAuthonticate() As HttpResponseMessage
    '    Return SafeFunction(Function() siteCommon.TwoFactorAuthonticate(Request))
    'End Function
#End Region

#Region "Billing"
    <HttpPost> <ActionName("billingEditFeeReplenish")>
    Public Function billingEditFeeReplenish() As HttpResponseMessage
        Return SafeFunction(Function() siteBilling.EditFeeReplenish(Request))
    End Function

    <HttpPost> <ActionName("billingSaveFeeReplenish")>
    Public Function billingSaveFeeReplenish() As HttpResponseMessage
        Return SafeFunction(Function() siteBilling.SaveFeeReplenish(Request))
    End Function

    <HttpPost> <ActionName("billingSaveFeeReplenishAmount")>
    Public Function billingSaveFeeReplenishAmount() As HttpResponseMessage
        Return SafeFunction(Function() siteBilling.SaveFeeReplenishAmount(Request))
    End Function

    <HttpPost> <ActionName("billingGetFeeDetails")>
    Public Function billingGetFeeDetails() As HttpResponseMessage
        Return SafeFunction(Function() siteBilling.GetFeeDetails(Request))
    End Function

#End Region

#Region "Wallets"

    <HttpPost> <ActionName("walletSort")>
    Public Function walletSort() As HttpResponseMessage
        Return SafeFunction(Function() siteWallets.walletSort(Request))
    End Function

    <HttpPost> <ActionName("walletForceBalanceRefresh")>
    Public Function walletForceBalanceRefresh() As HttpResponseMessage
        Return SafeFunction(Function() siteWallets.ForceBalanceRefresh(Request))
    End Function

    <HttpPost> <ActionName("walletPrepareFundCard")>
    Public Function walletPrepareFundCard() As HttpResponseMessage
        Return SafeFunction(Function() siteWallets.PrepareFundCard(Request))
    End Function

    <HttpPost> <ActionName("walletInitiateFundCard")>
    Public Function walletInitiateFundCard() As HttpResponseMessage
        Return SafeFunction(Function() siteWallets.InitiateFundCard(Request))
    End Function

    <HttpPost> <ActionName("walletCalcTransferAmount")>
    Public Function walletCalcTransferAmount() As HttpResponseMessage
        Return SafeFunction(Function() siteWallets.CalcTransferAmount(Request))
    End Function

    <HttpPost> <ActionName("walletPrepareTransfer")>
    Public Function walletPrepareTransfer() As HttpResponseMessage
        Return SafeFunction(Function() siteWallets.PrepareTransfer(Request))
    End Function

    <HttpPost> <ActionName("walletStartTransferValidate")>
    Public Function walletStartTransferValidate() As HttpResponseMessage
        Return SafeFunction(Function() siteWallets.StartTransferValidate(Request))
    End Function

    <HttpPost> <ActionName("walletStartTransfer")>
    Public Function walletStartTransfer() As HttpResponseMessage
        Return SafeFunction(Function() siteWallets.StartTransfer(Request))
    End Function


    <HttpPost> <ActionName("walletGetRecent")>
    Public Function walletGetRecent() As HttpResponseMessage
        Return SafeFunction(Function() siteWallets.GetRecent(Request))
    End Function
#End Region

#Region "Accounts"

    <HttpPost> <ActionName("accountsSearch")>
    Public Function accountsSearch() As HttpResponseMessage
        Return SafeFunction(Function() siteAccounts.Search(Request))
    End Function

    <HttpPost> <ActionName("accountsEdit")>
    Public Function accountsEdit() As HttpResponseMessage
        Return SafeFunction(Function() siteAccounts.Edit(Request))
    End Function

    <HttpPost> <ActionName("accountsSave")>
    Public Function accountsSave() As HttpResponseMessage
        Return SafeFunction(Function() siteAccounts.Save(Request))
    End Function

    <HttpPost> <ActionName("accountsRemove")>
    Public Function accountsRemove() As HttpResponseMessage
        Return SafeFunction(Function() siteAccounts.Remove(Request))
    End Function

    <HttpPost> <ActionName("accountsBankAccount")>
    Public Function accountsBankAccount() As HttpResponseMessage
        Return SafeFunction(Function() siteAccounts.BankAccount(Request))
    End Function

    <HttpPost> <ActionName("accountsWyreBank")>
    Public Function accountsWyreBank() As HttpResponseMessage
        Return SafeFunction(Function() siteAccounts.WyreBank(Request))
    End Function

    <HttpPost> <ActionName("accountsExport")>
    Public Function accountsExport() As HttpResponseMessage
        Return SafeFunction(Function() siteAccounts.Export(Request))
    End Function

    <HttpPost> <ActionName("accountsGetBitPayCode")>
    Public Function accountsGetBitPayCode() As HttpResponseMessage
        Return SafeFunction(Function() siteAccounts.GetBitPayCode(Request))
    End Function

    <HttpPost> <ActionName("accountsGetArchiveWallets")>
    Public Function accountsGetArchiveWallets() As HttpResponseMessage
        Return SafeFunction(Function() siteAccounts.GetArchiveWallets(Request))
    End Function

#End Region

#Region "Deposits"
    <HttpPost> <ActionName("depositWyreDepositList")>
    Public Function depositWyreDepositList() As HttpResponseMessage
        Return SafeFunction(Function() siteDeposits.WyreDepositList(Request))
    End Function

    <HttpPost> <ActionName("deposiBuildWyreDepositBox")>
    Public Function deposiBuildWyreDepositBox() As HttpResponseMessage
        Return SafeFunction(Function() siteDeposits.BuildWyreDepositBox(Request))
    End Function

    <HttpPost> <ActionName("depositSaveWyreDeposit")>
    Public Function depositSaveWyreDeposit() As HttpResponseMessage
        Return SafeFunction(Function() siteDeposits.SaveWyreDeposit(Request))
    End Function

    <HttpPost> <ActionName("depositsSearch")>
    Public Function depositsSearch() As HttpResponseMessage
        Return SafeFunction(Function() siteDeposits.Search(Request))
    End Function

    <HttpPost> <ActionName("depositsRenderhtml")>
    Public Function depositsRenderhtml() As HttpResponseMessage
        Return SafeFunction(Function() siteDeposits.Renderhtml(Request))
    End Function
#End Region

#Region "DepositSchedule"
    <HttpPost> <ActionName("depositScheduleSearch")>
    Public Function depositScheduleSearch() As HttpResponseMessage
        Return SafeFunction(Function() siteDepositSchedule.Search(Request))
    End Function

    <HttpPost> <ActionName("depositScheduleEdit")>
    Public Function depositScheduleEdit() As HttpResponseMessage
        Return SafeFunction(Function() siteDepositSchedule.Edit(Request))
    End Function

    <HttpPost> <ActionName("depositScheduleSave")>
    Public Function depositScheduleSave() As HttpResponseMessage
        Return SafeFunction(Function() siteDepositSchedule.Save(Request, False))
    End Function

    <HttpPost> <ActionName("depositScheduleRemove")>
    Public Function depositScheduleRemove() As HttpResponseMessage
        Return SafeFunction(Function() siteDepositSchedule.Save(Request, True))
    End Function

    <HttpPost> <ActionName("depositScheduleActiveFlag")>
    Public Function depositScheduleActiveFlag() As HttpResponseMessage
        Return SafeFunction(Function() siteDepositSchedule.ActiveFlag(Request))
    End Function

    <HttpPost> <ActionName("depositScheduleSingleTransfer")>
    Public Function depositScheduleSingleTransfer() As HttpResponseMessage
        Return SafeFunction(Function() siteDepositSchedule.ScheduleSingleTransfer(Request))
    End Function


#End Region

#Region "Gift Cards"
    <HttpPost> <ActionName("giftCardGetCard")>
    Public Function giftCardGetCard() As HttpResponseMessage
        Return SafeFunction(Function() siteGiftCards.GetCard(Request))
    End Function

    <HttpPost> <ActionName("giftCardGetFees")>
    Public Function giftCardGetFees() As HttpResponseMessage
        Return SafeFunction(Function() siteGiftCards.GetFees(Request))
    End Function

    <HttpPost> <ActionName("giftCardInititate")>
    Public Function giftCardInititate() As HttpResponseMessage
        Return SafeFunction(Function() siteGiftCards.Inititate(Request))
    End Function

    <HttpPost> <ActionName("giftCardSearch")>
    Public Function giftCardSearch() As HttpResponseMessage
        Return SafeFunction(Function() siteGiftCards.Search(Request))
    End Function

    <HttpPost> <ActionName("giftCardMark")>
    Public Function giftCardMark() As HttpResponseMessage
        Return SafeFunction(Function() siteGiftCards.Mark(Request))
    End Function

    <HttpPost> <ActionName("giftCarEdit")>
    Public Function giftCarEdit() As HttpResponseMessage
        Return SafeFunction(Function() siteGiftCards.Edit(Request))
    End Function

    <HttpPost> <ActionName("giftCarSave")>
    Public Function giftCarSave() As HttpResponseMessage
        Return SafeFunction(Function() siteGiftCards.Save(Request))
    End Function

    <HttpPost> <ActionName("giftCardGetList")>
    Public Function giftCardGetList() As HttpResponseMessage
        Return SafeFunction(Function() siteGiftCards.GetCards(Request))
    End Function
    <HttpPost> <ActionName("giftCardGetFilters")>
    Public Function giftCardGetFilters() As HttpResponseMessage
        Return SafeFunction(Function() siteGiftCards.GetFilters(Request))
    End Function
#End Region

#Region "Profiles"
    <HttpPost> <ActionName("profilesEdit")>
    Public Function profilesEdit() As HttpResponseMessage
        Return SafeFunction(Function() siteProfiles.Edit(Request))
    End Function

    <HttpPost> <ActionName("profilesSave")>
    Public Function profilesSave() As HttpResponseMessage
        Return SafeFunction(Function() siteProfiles.Save(Request, False))
    End Function

    <HttpPost> <ActionName("profilesRemove")>
    Public Function profilesRemove() As HttpResponseMessage
        Return SafeFunction(Function() siteProfiles.Save(Request, True))
    End Function

    '<HttpPost> <ActionName("profilesBankAccount")>
    'Public Function profilesBankAccount() As HttpResponseMessage
    '    Return SafeFunction(Function() siteProfiles.BankAccount(Request))
    'End Function

    <HttpPost> <ActionName("profilesQBURL")>
    Public Function profilesQBURL() As HttpResponseMessage
        Return SafeFunction(Function() siteProfiles.QbURL(Request))
    End Function

    <HttpPost> <ActionName("profilesActiveFlag")>
    Public Function profilesActiveFlag() As HttpResponseMessage
        Return SafeFunction(Function() siteProfiles.ActiveFlag(Request))
    End Function

    <HttpPost> <ActionName("profilesAvailableNetwork")>
    Public Function profilesAvailableNetwork() As HttpResponseMessage
        Return SafeFunction(Function() siteProfiles.AvailableNetwork(Request))
    End Function
#End Region


#Region "Recipients"
    <HttpPost> <ActionName("recipientsEdit")>
    Public Function recipientsEdit() As HttpResponseMessage
        Return SafeFunction(Function() siteRecipients.Edit(Request))
    End Function

    <HttpPost> <ActionName("recipientsSave")>
    Public Function recipientsSave() As HttpResponseMessage
        Return SafeFunction(Function() siteRecipients.Save(Request, False))
    End Function

    <HttpPost> <ActionName("recipientsRemove")>
    Public Function recipientsRemove() As HttpResponseMessage
        Return SafeFunction(Function() siteRecipients.Save(Request, True))
    End Function

    <HttpPost> <ActionName("recipientsGetQBlookup")>
    Public Function recipientsGetQBlookup() As HttpResponseMessage
        Return SafeFunction(Function() siteRecipients.GetQBLookup(Request))
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth>
    Public Function recipientsGet(<FromBody> req As GetRecipientsInput) As HttpResponseMessage
        Return restRecipients.GetRecipients(Request, req)
    End Function

    <HttpPost> <ActionName("recipientSave")>
    <Controller.Auth.SessionAuth>
    Public Function recipientSave(<FromBody> Recipient As Address) As HttpResponseMessage
        Return restRecipients.SaveRecipient(Request, Recipient)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth>
    Public Function recipientCustomerSearch(<FromBody> SearchRequest As CustomerSearchInput) As HttpResponseMessage
        Return restRecipients.CustomerSearch(Request, SearchRequest)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth>
    Public Function recipientStatesByCountry(<FromBody> req As StatesByCountryInput) As HttpResponseMessage
        Return restRecipients.StatesByCountry(Request, req)
    End Function

#End Region

#Region "Schedule"
    <HttpPost> <ActionName("scheduleEdit")>
    Public Function scheduleEdit() As HttpResponseMessage
        Return SafeFunction(Function() siteSchedule.Edit(Request))
    End Function

    <HttpPost> <ActionName("scheduleSave")>
    Public Function scheduleSave() As HttpResponseMessage
        Return SafeFunction(Function() siteSchedule.Save(Request, False))
    End Function

    <HttpPost> <ActionName("scheduleRemove")>
    Public Function scheduleRemove() As HttpResponseMessage
        Return SafeFunction(Function() siteSchedule.Remove(Request))
    End Function
#End Region

#Region "Transactions"
    <HttpPost> <ActionName("transactionsSearch")>
    Public Function transactionsSearch() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.Search(Request))
    End Function

    <HttpPost> <ActionName("transactionsRenderInvoice")>
    Public Function transactionsRenderInvoice() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.RenderInvoice(Request))
    End Function

    <HttpPost> <ActionName("transactionsSavenote")>
    Public Function transactionsSavenote() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.SaveNote(Request))
    End Function

    <HttpPost> <ActionName("transactionsSaveInvoice")>
    Public Function transactionsSaveInvoice() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.SaveInvoice(Request))
    End Function

    <HttpPost> <ActionName("transactionsInvoiceID")>
    Public Function transactionsInvoiceID() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.InvoiceID(Request))
    End Function

    <HttpPost> <ActionName("transactionsResetInvoiceID")>
    Public Function transactionsResetInvoiceID() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.ResetInvoiceID(Request))
    End Function

    <HttpPost> <ActionName("transactionsCancelInvoiceID")>
    Public Function transactionsCancelInvoiceID() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.CancelInvoiceID(Request))
    End Function

    <HttpPost> <ActionName("transactionsMissingTransactions")>
    Public Function transactionsMissingTransactions() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.MissingTransactions(Request))
    End Function

    <HttpPost> <ActionName("transactionsMapMissingTransactions")>
    Public Function transactionsMapMissingTransactions() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.MapMissingTransactions(Request))
    End Function

    <HttpPost> <ActionName("transactionsTransferStatus")>
    Public Function transactionsTransferStatus() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.TransferStatus(Request))
    End Function

    <HttpPost> <ActionName("transactionsTransactionState")>
    Public Function TransactionsTransactionState() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.TransactionState(Request))
    End Function

    <HttpPost> <ActionName("transactionsSaveQBStatus")>
    Public Function TransactionsSaveQBStatus() As HttpResponseMessage
        Return SafeFunction(Function() siteTransactions.SaveQBStatus(Request))
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuthAttribute>
    Public Function TransactionsGetInvoices(<FromBody> req As GetInvoicesInput) As HttpResponseMessage
        Return restTransactions.GetInvoices(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth>
    Public Function TransactionsSaveInvoiceV2(<FromBody> Invoice As InvoiceV2) As HttpResponseMessage
        Return restTransactions.SaveInvoice(Request, Invoice)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuthAttribute>
    Public Function RequestInvoicePayment(<FromBody> req As RequestInvoicePaymentInput) As HttpResponseMessage
        Return restTransactions.RequestInvoicePayment(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuthAttribute>
    Public Function SaveSelectedInvoicePayment(<FromBody> req As SaveSelectedInvoicePaymentInput) As HttpResponseMessage
        Return restTransactions.SaveSelectedInvoicePayment(Request, req)
    End Function

#End Region

#Region "Transfer"
    <HttpGet> <ActionName("transferRenderInvoice")>
    Public Function transferRenderInvoice() As HttpResponseMessage
        Return SafeFunction(Function() siteTransfer.RenderInvoice(Request))
    End Function

    <HttpPost> <ActionName("transferRenderLastInvoice")>
    Public Function transferRenderLastInvoice() As HttpResponseMessage
        Return SafeFunction(Function() siteTransfer.RenderLastInvoice(Request))
    End Function

    <HttpPost> <ActionName("transferSave")>
    Public Function transferSave() As HttpResponseMessage
        Return SafeFunction(Function() siteTransfer.Save(Request))
    End Function

    <HttpPost> <ActionName("transferInitiate")>
    Public Function transferInitiate() As HttpResponseMessage
        Return SafeFunction(Function() siteTransfer.Initiate(Request))
    End Function

    <HttpPost> <ActionName("transferInitiateQuickPay")>
    Public Function transferInitiateQuickPay() As HttpResponseMessage
        Return SafeFunction(Function() siteTransfer.InitiateQuickPay(Request))
    End Function

    <HttpPost> <ActionName("transferTransferETA")>
    Public Function transferTransferETA() As HttpResponseMessage
        Return SafeFunction(Function() siteTransfer.TransferETA(Request, True))
    End Function

    <HttpPost> <ActionName("transferEstimateTotal")>
    Public Function transferEstimateTotal() As HttpResponseMessage
        Return SafeFunction(Function() siteTransfer.TransferETA(Request, False))
    End Function

    <HttpPost> <ActionName("transferPrepareQuickpay")>
    Public Function transferPrepareQuickpay() As HttpResponseMessage
        Return SafeFunction(Function() siteTransfer.PrepareQuickpay(Request))
    End Function

#End Region


#Region "Users"
    <HttpPost> <ActionName("usersEdit")>
    Public Function usersEdit() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.Edit(Request))
    End Function

    <HttpPost> <ActionName("usersSave")>
    Public Function usersSave() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.Save(Request))
    End Function

    <HttpPost> <ActionName("usersPassword")>
    Public Function usersPassword() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.Password(Request))
    End Function

    <HttpPost> <ActionName("usersResetPin")>
    Public Function usersResetPin() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.ResetPin(Request))
    End Function

    <HttpPost> <ActionName("usersReset2fa")>
    Public Function usersReset2fa() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.Reset2fa(Request))
    End Function

    <HttpPost> <ActionName("usersSaveNotifications")>
    Public Function usersSaveNotifications() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.SaveNotifications(Request))
    End Function

    <HttpPost> <ActionName("usersSaveConfirmPayment")>
    Public Function usersSaveConfirmPayment() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.SaveConfirmPayment(Request))
    End Function


    <HttpPost> <ActionName("usersRemopve")>
    Public Function usersRemopve() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.Remove(Request))
    End Function

    <HttpPost> <ActionName("usersChangeMaster")>
    Public Function usersChangeMaster() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.ChangeMaster(Request))
    End Function

    <HttpPost> <ActionName("usersChangeGroup")>
    Public Function usersChangeGroup() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.ChangeGroup(Request))
    End Function

    <HttpPost> <ActionName("usersPinCustomer")>
    Public Function usersPinCustomer() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.PinCustomer(Request))
    End Function

    <HttpPost> <ActionName("usersAvailableCompanies")>
    Public Function usersAvailableCompanies() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.AvailableCompanies(Request))
    End Function

    <HttpPost> <ActionName("usersInvalidateDevice")>
    Public Function usersInvalidateDevice() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.InvalidateDevice(Request))
    End Function

    <HttpPost> <ActionName("usersUnblock")>
    Public Function usersUnblock() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.Unblock(Request))
    End Function

    <HttpPost> <ActionName("usersEditUserProfiles")>
    Public Function usersEditUserProfiles() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.EditUserProfiles(Request))
    End Function

    <HttpPost> <ActionName("usersSaveUserProfiles")>
    Public Function usersSaveUserProfiles() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.SaveUserProfiles(Request))
    End Function

    <HttpPost> <ActionName("userSaveDevice")>
    Public Function userSaveDevice() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.SaveDevice(Request))
    End Function

    <HttpPost> <ActionName("usersSendInvite")>
    Public Function usersSendInvite() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.SendInvite(Request))
    End Function

    <HttpPost> <ActionName("usersUserLookup")>
    Public Function usersUserLookup() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.UserLookup(Request))
    End Function

    <HttpPost> <ActionName("usersTransactionApprovalRules")>
    Public Function usersTransactionApprovalRules() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.TransactionApprovalRules(Request))
    End Function

    <HttpPost> <ActionName("usersSaveCustomerApprovalRule")>
    Public Function usersSaveCustomerApprovalRule() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.SaveCustomerApprovalRule(Request))
    End Function

    <HttpPost> <ActionName("usersTransactionApproval")>
    Public Function usersTransactionApproval() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.TransactionApproval(Request))
    End Function
    <HttpPost> <ActionName("usersSaveTransactionApproval")>
    Public Function usersSaveTransactionApproval() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.SaveTransactionApproval(Request))
    End Function

    <HttpPost> <ActionName("usersGenerateMerchantAPI")>
    Public Function usersGenerateMerchantAPI() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.GenerateMerchantAPI(Request))
    End Function

    <HttpPost> <ActionName("usersPrepareMerchantCard")>
    Public Function usersPrepareMerchantCard() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.PrepareMerchantCard(Request))
    End Function

    <HttpPost> <ActionName("usersSaveMerchantCard")>
    Public Function usersSaveMerchantCard() As HttpResponseMessage
        Return SafeFunction(Function() siteUsers.SaveMerchantCard(Request))
    End Function
#End Region


#Region "KYC"
    <HttpPost> <ActionName("kycSearch")>
    Public Function kycSearch() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.Search(Request))
    End Function
    <HttpPost> <ActionName("kycSaveKYCStatus")>
    Public Function kycSaveKYCStatus() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.SaveKYCStatus(Request))
    End Function
    <HttpPost> <ActionName("kycUpload")>
    Public Function kycUpload() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.ProcessUploads(Request))
    End Function
    <HttpPost> <ActionName("kycVerify")>
    Public Function kycVerifyStart() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.VerifyStart(Request))
    End Function
    <HttpPost> <ActionName("kycValidate")>
    Public Function kycValidate() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.VerifyValidate(Request))
    End Function
    <HttpPost> <ActionName("kycCountryStates")>
    Public Function kycCountryStates() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.CountryStates(Request))
    End Function
    <HttpPost> <ActionName("kycDetails")>
    Public Function kycDetails() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.Details(Request))
    End Function
    <HttpPost> <ActionName("kycMonitorAlerts")>
    Public Function kycMonitorAlerts() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.GetMonitorAlerts(Request))
    End Function
    <HttpPost> <ActionName("kycBuildRequestTierBox")>
    Public Function kycBuildRequestTierBox() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.BuildRequestTierBox(Request))
    End Function
    <HttpPost> <ActionName("kycRequestTierSave")>
    Public Function kycRequestTierSave() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.RequestTierSave(Request))
    End Function
    <HttpPost> <ActionName("kycDocMark")>
    Public Function kycDocMark() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.DocumentSave(Request))
    End Function
    <HttpPost> <ActionName("kycStatusChange")>
    Public Function kycStatusChange() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.StatusChange(Request))
    End Function
    <HttpPost> <ActionName("kycTierChange")>
    Public Function kycTierChange() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.TierChange(Request))
    End Function
    <HttpPost> <ActionName("kycRuleSave")>
    Public Function kycRuleSave() As HttpResponseMessage
        Return SafeFunction(Function() siteKyc.RuleSave(Request))
    End Function

#End Region


#Region "Cashflow"
    <HttpPost> <ActionName("cashflowSearch")>
    Public Function cashflowSearch() As HttpResponseMessage
        Return SafeFunction(Function() siteCashflow.Search(Request))
    End Function

    <HttpPost> <ActionName("cashflowSearchSuggest")>
    Public Function cashflowSearchSuggest() As HttpResponseMessage
        Return SafeFunction(Function() siteCashflow.SearchSuggest(Request))
    End Function
#End Region


#Region "Proxy"
    <HttpPost> <ActionName("proxySearch")>
    Public Function proxySearch() As HttpResponseMessage
        Return SafeFunction(Function() siteProxy.Search(Request))
    End Function

    <HttpPost> <ActionName("proxySaveItem")>
    Public Function proxySaveItem() As HttpResponseMessage
        Return SafeFunction(Function() siteProxy.SaveItem(Request))
    End Function

    <HttpPost> <ActionName("proxyCheckProxy")>
    Public Function proxyCheckProxy() As HttpResponseMessage
        Return SafeFunction(Function() siteProxy.CheckProxy(Request))
    End Function

    <HttpPost> <ActionName("proxyRemove")>
    Public Function proxyRemove() As HttpResponseMessage
        Return SafeFunction(Function() siteProxy.Remove(Request))
    End Function

    <HttpPost> <ActionName("proxyCreateZone")>
    Public Function proxyCreateZone() As HttpResponseMessage
        Return SafeFunction(Function() siteProxy.CreateZone(Request))
    End Function

    <HttpPost> <ActionName("proxyCreateProxy")>
    Public Function proxyCreateProxy() As HttpResponseMessage
        Return SafeFunction(Function() siteProxy.CreateProxy(Request))
    End Function

#End Region

#Region "Reserves"
    <HttpPost> <ActionName("reserveSendFunds")>
    Public Function reserveSendFunds() As HttpResponseMessage
        Return SafeFunction(Function() siteReserves.SendFunds(Request))
    End Function
#End Region

End Class