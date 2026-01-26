Imports System.Net.Http
Imports System.Web.Http
Imports Fido2NetLib
Imports GlobalStaffing.Controller.Auth
Imports GlobalStaffing.Objects.Dto.Invest
Imports GlobalStaffing.Objects.Dto.Mpc

Public Class SiteController
    Inherits ApiController

    Public Function SafeFunction(func As Func(Of HttpResponseMessage)) As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.Unauthorized, "Session Expired")
            End If

            Dim statusResponse As HttpResponseMessage = Nothing
            If siteCommon.CustomerStatusCheck(Request, False, SessionBasket.CurrentVisitor.ActiveCustomer, statusResponse) = False Then
                Return statusResponse
            End If

            Return func()
        Catch ex As gsException
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        Catch ex As Exception When ex.Message.Contains("TES: ")
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        Catch ex As Exception
            Dim errID As Integer = LogError(ex.ToString)

            If SessionBasket.IsLocalAccess Then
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
            params.Add(New SqlClient.SqlParameter("@url", SessionBasket.RequestURL.ToString))
            params.Add(New SqlClient.SqlParameter("@txt", Text))
            Dim DT = DB.ExecuteDT(CN, "spSaveErrorLog", params.ToArray)
            errID = DT.Rows(0)("id")
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\controllerError.txt", Now & " user: " & User & " customer: " & Customer & " url: " & SessionBasket.RequestURL.ToString & vbCrLf & ex.ToString & vbCrLf & "============" & vbCrLf)
            errID = 0
        End Try

        If errID = 0 Then
            IO.File.AppendAllText("c:\log\controllerError.txt", Now & " user: " & User & " customer: " & Customer & " url: " & SessionBasket.RequestURL.ToString & vbCrLf & Text & vbCrLf & "============" & vbCrLf)
        End If

        Return errID
    End Function

#Region "Common"

    '<HttpPost> <ActionName("availbalance")>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function AvailableBalance() As HttpResponseMessage
    '    Return siteCommon.AvailableBalance(Request)
    'End Function

    <HttpPost> <ActionName("gasHeatmap")>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GasHeatmap() As HttpResponseMessage
        Return siteCommon.GasHeatmap(Request)
    End Function

    '<HttpGet> <ActionName("qrimg")>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function QRImg() As HttpResponseMessage
    '    Return siteCommon.QRImg(Request)
    'End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function checkProxy() As HttpResponseMessage
        Return siteCommon.CheckProxy(Request)
    End Function
    <HttpPost> <ActionName("checkAppAPI")>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function CheckAppAPI() As HttpResponseMessage
        Return siteCommon.CheckAppAPI(Request)
    End Function

    <HttpPost> <ActionName("availableFee")>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function AvailableFees() As HttpResponseMessage
        Return siteCommon.AvailableFees(Request)
    End Function

    <HttpPost> <ActionName("getDictionary")>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetDictionary() As HttpResponseMessage
        Return siteCommon.GetDictionary(Request)
    End Function



    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getCountries() As HttpResponseMessage
        Return restCommon.Countries(Request)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getStatesByCountry(<FromBody> req As StatesByCountryInput) As HttpResponseMessage
        Return restCommon.StatesByCountry(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getToken() As HttpResponseMessage
        Return restCommon.getToken(Request)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function refreshToken() As HttpResponseMessage
        Return restCommon.refreshToken(Request)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SetHandshakeValue(<FromBody> req As HandshakeValue) As HttpResponseMessage
        Return restCommon.SetHandshakeValue(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetHandshakeValue(<FromBody> req As HandshakeValue) As HttpResponseMessage
        Return restCommon.GetHandshakeValue(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function availableNetworks(<FromBody> req As AvailableNetworksInput) As HttpResponseMessage
        Return restCommon.AvailableNetworks(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getBankAccount(<FromBody> req As getBankAccountInput) As HttpResponseMessage
        Return restCommon.getBankAccount(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function sessionSettings(<FromBody> req As SessionSettingsInput) As HttpResponseMessage
        Return restCommon.sessionSettings(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getCaptchaKey() As HttpResponseMessage
        Return restCommon.getCaptchaKey(Request)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getWallet(<FromBody> req As GetWalletInput) As HttpResponseMessage
        Return restCommon.GetWallet(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getThemes() As HttpResponseMessage
        Return restCommon.Themes(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function WriteLog(<FromBody> req As WriteLogInput) As HttpResponseMessage
        Return restCommon.WriteLog(Request, req)
    End Function


    '<HttpPost> <ActionName("2fa")>
    'Public Function TwoFactorAuthonticate() As HttpResponseMessage
    '    Return SafeFunction(Function() siteCommon.TwoFactorAuthonticate(Request))
    'End Function
#End Region

#Region "Billing"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getTransactionFees(<FromBody> req As GetTransactionFeesInput) As HttpResponseMessage
        Return restBilling.GetTransactionFees(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getTransactionFeeDetails(<FromBody> id As Object) As HttpResponseMessage
        Return restBilling.GetTransactionFeeDetails(Request, Convert.ToInt32(id))
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveReplenishAmount(<FromBody> newAmount As Object) As HttpResponseMessage
        Return restBilling.SaveReplenishAmount(Request, Convert.ToDecimal(newAmount))
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function replenishFeeAccount(<FromBody> req As ReplenishFeeAccountInput) As HttpResponseMessage
        Return restBilling.ReplenishFeeAccount(Request, req)
    End Function




    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function billingEditFeeReplenish() As HttpResponseMessage
        Return siteBilling.EditFeeReplenish(Request)
    End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function billingSaveFeeReplenish() As HttpResponseMessage
    '    Return siteBilling.SaveFeeReplenish(Request)
    'End Function

    <HttpPost> <ActionName("billingSaveFeeReplenishAmount")>
    Public Function billingSaveFeeReplenishAmount() As HttpResponseMessage
        Return siteBilling.SaveFeeReplenishAmount(Request)
    End Function

    <HttpPost> <ActionName("billingGetFeeDetails")>
    Public Function billingGetFeeDetails() As HttpResponseMessage
        Return siteBilling.GetFeeDetails(Request)
    End Function

#End Region

#Region "Wallets"

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function walletSort() As HttpResponseMessage
    '    Return siteWallets.walletSort(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function walletForceBalanceRefresh() As HttpResponseMessage
    '    Return siteWallets.ForceBalanceRefresh(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function walletPrepareFundCard() As HttpResponseMessage
    '    Return siteWallets.PrepareFundCard(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function walletInitiateFundCard() As HttpResponseMessage
    '    Return siteWallets.InitiateFundCard(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function walletCalcTransferAmount() As HttpResponseMessage
    '    Return siteWallets.CalcTransferAmount(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function walletPrepareTransfer() As HttpResponseMessage
    '    Return siteWallets.PrepareTransfer(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function walletStartTransferValidate() As HttpResponseMessage
    '    Return siteWallets.StartTransferValidate(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function walletStartTransfer() As HttpResponseMessage
    '    Return siteWallets.StartTransfer(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function walletGetRecent() As HttpResponseMessage
    '    Return siteWallets.GetRecent(Request)
    'End Function
#End Region

#Region "Accounts"

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function accountsSearch() As HttpResponseMessage
    '    Return siteAccounts.Search(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function accountsEdit() As HttpResponseMessage
    '    Return siteAccounts.Edit(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function accountsSave() As HttpResponseMessage
    '    Return siteAccounts.Save(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function accountsRemove() As HttpResponseMessage
    '    Return siteAccounts.Remove(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function accountsBankAccount() As HttpResponseMessage
    '    Return siteAccounts.BankAccount(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function accountsWyreBank() As HttpResponseMessage
    '    Return siteAccounts.WyreBank(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function accountsExport() As HttpResponseMessage
    '    Return siteAccounts.Export(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function accountsGetBitPayCode() As HttpResponseMessage
    '    Return siteAccounts.GetBitPayCode(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function accountsGetArchiveWallets() As HttpResponseMessage
    '    Return siteAccounts.GetArchiveWallets(Request)
    'End Function



    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getAccounts(<FromBody> req As AccountsInput) As HttpResponseMessage
        Return restAccounts.getAccounts(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveAccount(<FromBody> req As SaveAccountInput) As HttpResponseMessage
        Return restAccounts.SaveAccount(Request, req, True)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveAccountBulk(<FromBody> req As SaveAccountBulkInput) As HttpResponseMessage
        Return restAccounts.SaveAccountBulk(Request, req)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getApps() As HttpResponseMessage
        Return restAccounts.getApps(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getTransferRule() As HttpResponseMessage
        Return restAccounts.getTransferRules(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveTransferRule(<FromBody> req As SaveTransferRuleInput) As HttpResponseMessage
        Return restAccounts.SaveTransferRule(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getPlaids(<FromBody> req As getPlaidsInput) As HttpResponseMessage
        Return restAccounts.getPlaids(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getProxies(<FromBody> req As GetProxiesInput) As HttpResponseMessage
        Return restAccounts.getProxies(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getDebitCards(<FromBody> req As getDebitCardsInput) As HttpResponseMessage
        Return restAccounts.getDebitCards(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveApp(<FromBody> req As SaveAppInput) As HttpResponseMessage
        Return restAccounts.SaveApp(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function wyreBankPaymentMethod(<FromBody> req As WyreBankPaymentMethodInput) As HttpResponseMessage
        Return restAccounts.WyreBankPaymentMethod(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function walletExport(<FromBody> req As WalletExportInput) As HttpResponseMessage
        Return restAccounts.WalletExport(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveAccountSortOrder(<FromBody> req As SaveAccountSortOrderInput) As HttpResponseMessage
        Return restAccounts.SaveAccountSortOrder(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function createWyreUser() As HttpResponseMessage
        Return restAccounts.CreateWyreUser(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getCoinBalances() As HttpResponseMessage
        Return restAccounts.getCoinBalances(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function dustAccounts(<FromBody> req As dustAccountsInput) As HttpResponseMessage
        Return restAccounts.dustAccounts(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getAppBalanceTimeline(<FromBody> req As getAppBalanceTimelineInput) As HttpResponseMessage
        Return restAccounts.getAppBalanceTimeline(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getTotalBalanceTimeline(<FromBody> req As getTotalBalanceTimelineInput) As HttpResponseMessage
        Return restAccounts.getTotalBalanceTimeline(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function createSpritzUser(<FromBody> req As CreateSpritzUserInput) As HttpResponseMessage
        Return restAccounts.CreateSpritzUser(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function RefreshSpritzUser(<FromBody> req As RefreshSpritzAccountInput) As HttpResponseMessage
        Return restAccounts.RefreshSpritzUser(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetGasBalance(<FromBody> req As GetGasBalanceInput) As HttpResponseMessage
        Return restAccounts.GetGasBalance(Request, req)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function requestSpritzUserKey(<FromBody> req As RequestSpritzUserKeyInput) As HttpResponseMessage
        Return restAccounts.RequestSpritzUserKey(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function mapAppNftDeposit(<FromBody> req As MapAppNftDepositInput) As HttpResponseMessage
        Return restAccounts.MapAppNftDeposit(Request, req)
    End Function

#End Region

#Region "Deposits"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getWyreDeposits(<FromBody> req As GetWyreDepositsInput) As HttpResponseMessage
        Return restDeposit.GetWyreDeposits(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveWyreDeposit(<FromBody> req As SaveWyreDepositInput) As HttpResponseMessage
        Return restDeposit.SaveWyreDeposit(Request, req)
    End Function


    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function depositWyreDepositList() As HttpResponseMessage
    '    Return siteDeposits.WyreDepositList(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function deposiBuildWyreDepositBox() As HttpResponseMessage
    '    Return siteDeposits.BuildWyreDepositBox(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function depositSaveWyreDeposit() As HttpResponseMessage
    '    Return siteDeposits.SaveWyreDeposit(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function depositsSearch() As HttpResponseMessage
    '    Return siteDeposits.Search(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function depositsRenderhtml() As HttpResponseMessage
    '    Return siteDeposits.Renderhtml(Request)
    'End Function
#End Region

#Region "DepositSchedule"
    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function depositScheduleSearch() As HttpResponseMessage
    '    Return siteDepositSchedule.Search(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function depositScheduleEdit() As HttpResponseMessage
    '    Return siteDepositSchedule.Edit(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function depositScheduleSave() As HttpResponseMessage
    '    Return siteDepositSchedule.Save(Request, False)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function depositScheduleRemove() As HttpResponseMessage
    '    Return siteDepositSchedule.Save(Request, True)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function depositScheduleActiveFlag() As HttpResponseMessage
    '    Return siteDepositSchedule.ActiveFlag(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function depositScheduleSingleTransfer() As HttpResponseMessage
    '    Return siteDepositSchedule.ScheduleSingleTransfer(Request)
    'End Function


#End Region

#Region "Gift Cards"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function giftCardGetCard() As HttpResponseMessage
        Return siteGiftCards.GetCard(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function giftCardGetFees() As HttpResponseMessage
        Return siteGiftCards.GetFees(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function giftCardInititate() As HttpResponseMessage
        Return siteGiftCards.Inititate(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function giftCardSearch() As HttpResponseMessage
        Return siteGiftCards.Search(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function giftCardMark() As HttpResponseMessage
        Return siteGiftCards.Mark(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function giftCarEdit() As HttpResponseMessage
        Return siteGiftCards.Edit(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function giftCarSave() As HttpResponseMessage
        Return siteGiftCards.Save(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function giftCardGetList() As HttpResponseMessage
        Return siteGiftCards.GetCards(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function giftCardGetFilters() As HttpResponseMessage
        Return siteGiftCards.GetFilters(Request)
    End Function
#End Region

#Region "Profiles"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function profilesEdit() As HttpResponseMessage
        Return siteProfiles.Edit(Request)
    End Function

    <HttpPost>
    Public Function profilesSave() As HttpResponseMessage
        Return siteProfiles.Save(Request, False)
    End Function

    <HttpPost>
    Public Function profilesRemove() As HttpResponseMessage
        Return siteProfiles.Save(Request, True)
    End Function

    '<HttpPost> <ActionName("profilesBankAccount")>
    'Public Function profilesBankAccount() As HttpResponseMessage
    '    Return SafeFunction(Function() siteProfiles.BankAccount(Request))
    'End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function profilesQBURL() As HttpResponseMessage
        Return siteProfiles.QbURL(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function profilesActiveFlag() As HttpResponseMessage
        Return siteProfiles.ActiveFlag(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function profilesAvailableNetwork() As HttpResponseMessage
        Return siteProfiles.AvailableNetwork(Request)
    End Function



    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getProfiles(<FromBody> SearchRequest As GetProfilesInput) As HttpResponseMessage
        Return restProfiles.getProfiles(Request, SearchRequest)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveProfile(<FromBody> req As saveProfileInput) As HttpResponseMessage
        Return restProfiles.saveProfile(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getProfileTypes() As HttpResponseMessage
        Return restProfiles.getProfileTypes(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getDestinationWalletOrigins() As HttpResponseMessage
        Return restProfiles.getDestinationWalletOrigins(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getWalletDetails(<FromBody> req As GetWalletDetailsInput) As HttpResponseMessage
        Return restProfiles.GetWalletDetails(Request, req)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getSpritzBillTypes() As HttpResponseMessage
        Return restProfiles.GetSpritzBillTypes(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getSpritzInstitutions(<FromBody> SearchRequest As FindInstitutionsInput) As HttpResponseMessage
        Return restProfiles.GetSpritzInstitutions(Request, SearchRequest)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getSpritzBillAccounts(<FromBody> SearchRequest As ListSpritzBillAccountsInput) As HttpResponseMessage
        Return restProfiles.GetSpritzBillAccounts(Request, SearchRequest)
    End Function


#End Region


#Region "Recipients"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function recipientsEdit() As HttpResponseMessage
        Return siteRecipients.Edit(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function recipientsSave() As HttpResponseMessage
        Return siteRecipients.Save(Request, False)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function recipientsRemove() As HttpResponseMessage
        Return siteRecipients.Save(Request, True)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function recipientsGetQBlookup() As HttpResponseMessage
        Return siteRecipients.GetQBLookup(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function recipientsGet(<FromBody> req As GetRecipientsInput) As HttpResponseMessage
        Return restRecipients.GetRecipients(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function recipientSave(<FromBody> Recipient As Address) As HttpResponseMessage
        Return restRecipients.SaveRecipient(Request, Recipient)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function recipientCustomerSearch(<FromBody> SearchRequest As CustomerSearchInput) As HttpResponseMessage
        Return restRecipients.CustomerSearch(Request, SearchRequest)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveRecipientCategory(<FromBody> cat As RecipientCategory) As HttpResponseMessage
        Return restRecipients.SaveRecipientCategory(Request, cat)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getRecipientCategories() As HttpResponseMessage
        Return restRecipients.GetRecipientCategories(Request)
    End Function
#End Region

#Region "Schedule"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function scheduleEdit() As HttpResponseMessage
        Return siteSchedule.Edit(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function scheduleSave() As HttpResponseMessage
        Return siteSchedule.Save(Request, False)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function scheduleRemove() As HttpResponseMessage
        Return siteSchedule.Remove(Request)
    End Function
#End Region

#Region "Transactions"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function transactionsSearch() As HttpResponseMessage
        Return siteTransactions.Search(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function transactionsRenderInvoice() As HttpResponseMessage
        Return siteTransactions.RenderInvoice(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function transactionsSavenote() As HttpResponseMessage
        Return siteTransactions.SaveNote(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function transactionsSaveInvoice() As HttpResponseMessage
        Return siteTransactions.SaveInvoice(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function transactionsInvoiceID() As HttpResponseMessage
        Return siteTransactions.InvoiceID(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function transactionsResetInvoiceID() As HttpResponseMessage
        Return siteTransactions.ResetInvoiceID(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function transactionsCancelInvoiceID() As HttpResponseMessage
        Return siteTransactions.CancelInvoiceID(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function transactionsMissingTransactions() As HttpResponseMessage
        Return siteTransactions.MissingTransactions(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function transactionsMapMissingTransactions() As HttpResponseMessage
        Return siteTransactions.MapMissingTransactions(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function transactionsTransferStatus() As HttpResponseMessage
        Return siteTransactions.TransferStatus(Request)
    End Function

    <HttpPost> <ActionName("transactionsTransactionState")>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function TransactionsTransactionState() As HttpResponseMessage
        Return siteTransactions.TransactionState(Request)
    End Function

    <HttpPost> <ActionName("transactionsSaveQBStatus")>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function TransactionsSaveQBStatus() As HttpResponseMessage
        Return siteTransactions.SaveQBStatus(Request)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function TransactionsGetInvoices(<FromBody> req As GetInvoicesInput) As HttpResponseMessage
        Return restTransactions.GetInvoices(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function TransactionsSaveInvoiceV2(<FromBody> req As transactionsSaveInvoiceV2Input) As HttpResponseMessage
        Return restTransactions.SaveInvoice(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function RequestInvoicePayment(<FromBody> req As RequestInvoicePaymentInput) As HttpResponseMessage
        Return restTransactions.RequestInvoicePayment(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveSelectedInvoicePayment(<FromBody> req As SaveSelectedInvoicePaymentInput) As HttpResponseMessage
        Return restTransactions.SaveSelectedInvoicePayment(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetTransactions(<FromBody> req As GetTransactionsInput) As HttpResponseMessage
        Return restTransactions.GetTransactions(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveTransaction(<FromBody> req As SaveTransactionInput) As HttpResponseMessage
        Return restTransactions.SaveTransaction(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveSchedule(<FromBody> req As TransactionViewSchedule) As HttpResponseMessage
        Return restTransactions.SaveSchedule(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetReciept(<FromBody> req As GetRecieptInput) As HttpResponseMessage
        Return restTransactions.GetReciept(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveReceipt(<FromBody> req As SaveRecieptInput) As HttpResponseMessage
        Return restTransactions.SaveReciept(Request, req.invoice, req.type, req.transacitonID)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function TaskTransferStatus(<FromBody> req As TaskTransferStatusInput) As HttpResponseMessage
        Return restTransactions.TaskTransferStatus(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveQBOStatus(<FromBody> req As SaveQBOStatusInput) As HttpResponseMessage
        Return restTransactions.SaveQBOStatus(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function AvailableExchangeProviders(<FromBody> req As AvailableExchangeProvidersInput) As HttpResponseMessage
        Return restTransactions.AvailableExchangeProviders(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function EstimateTransaction(<FromBody> req As EstimateTransactionInput) As HttpResponseMessage
        Return restTransactions.EstimateTransaction(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function CreateTransaction(<FromBody> req As CreateTransactionInput) As HttpResponseMessage
        Return restTransactions.CreateTransaction(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function findUnclaimedTransactionsForInvoice(<FromBody> req As FindUnclaimedTransactionsForInvoiceInput) As HttpResponseMessage
        Return restTransactions.FindUnclaimedTransactionsForInvoice(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function checkExchangeWhitelistWallet(<FromBody> req As CheckExchangeWhitelistWalletInput) As HttpResponseMessage
        Return restTransactions.CheckExchangeWhitelistWallet(Request, req)
    End Function


    <HttpGet> <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function mapTransactionToInvoice(Request As HttpRequestMessage, req As MapTransactionToInvoiceInput) As HttpResponseMessage
        Return restTransactions.MapTransactionToInvoice(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function convertAmount(<FromBody> req As ConvertAmountInput) As HttpResponseMessage
        Return restTransactions.ConvertAmount(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function createCredit(<FromBody> req As CreateCreditInput) As HttpResponseMessage
        Return restTransactions.CreateCredit(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getCustomersForCredit() As HttpResponseMessage
        Return restTransactions.GetCustomersForCredit(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function processTransactionApproval(<FromBody> req As ProcessTransactionApprovalInput) As HttpResponseMessage
        Return restTransactions.ProcessTransactionApproval(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function processTransactionSignature(<FromBody> req As ProcessTransactionSignatureInput) As HttpResponseMessage
        Return restTransactions.ProcessTransactionSignature(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function processTransactionRecovery(<FromBody> req As ProcessTransactionRecoveryInput) As HttpResponseMessage
        Return restTransactions.ProcessTransactionRecovery(Request, req)
    End Function


#End Region

#Region "Transfer"
    '<HttpGet>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function transferRenderInvoice() As HttpResponseMessage
    '    Return siteTransfer.RenderInvoice(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function transferRenderLastInvoice() As HttpResponseMessage
    '    Return siteTransfer.RenderLastInvoice(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function transferSave() As HttpResponseMessage
    '    Return siteTransfer.Save(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function transferInitiate() As HttpResponseMessage
    '    Return siteTransfer.Initiate(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function transferInitiateQuickPay() As HttpResponseMessage
    '    Return siteTransfer.InitiateQuickPay(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function transferTransferETA() As HttpResponseMessage
    '    Return siteTransfer.TransferETA(Request, True)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function transferEstimateTotal() As HttpResponseMessage
    '    Return siteTransfer.TransferETA(Request, False)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function transferPrepareQuickpay() As HttpResponseMessage
    '    Return siteTransfer.PrepareQuickpay(Request)
    'End Function

#End Region

#Region "NFT"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getNFTDocument(<FromBody> req As GetNFTDocumentInput) As HttpResponseMessage
        Return restNFT.GetNFTDocument(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFTDocument(<FromBody> req As SaveNFTDocumentInput) As HttpResponseMessage
        Return restNFT.SaveNFTDocument(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function mintNFT(<FromBody> req As MintNFTInput) As HttpResponseMessage
        Throw New Exception("not available through json")
        restNFT.MintNFT(req, 0)
        Return Nothing
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFT(<FromBody> req As SaveNFTInput) As HttpResponseMessage
        Dim output = restNFT.SaveNFT(req)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFTPoolPackage(<FromBody> req As PoolPackagesResult.package) As HttpResponseMessage
        Dim output = restNFT.SaveNFTPoolPackage(Request, req)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetNFTs(<FromBody> req As GetNFTsInput) As HttpResponseMessage
        If req.customerID = 0 Then
            Dim output = New GetNFTsResult
            output.nfts = SessionBasket.NFTs(req.includeAssset, req.id)

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
            Return res
        Else

            Throw New Exception("not available through json")
            restNFT.GetNFTs(req)
            Return Nothing
        End If
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function AddNFTAssets(<FromBody> req As AddNFTAssetsInput) As HttpResponseMessage
        Return restNFT.AddNFTAssets(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getNFTClients() As HttpResponseMessage
        Return restNFT.GetNFTClients(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFTClient(<FromBody> req As SaveNFTClientInput) As HttpResponseMessage
        Return restNFT.SaveNFTClient(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getNFTLocations(<FromBody> req As GetNFTLocationsInput) As HttpResponseMessage
        Return restNFT.GetNFTLocations(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFTLocation(<FromBody> req As List(Of AccountNFTLocation)) As HttpResponseMessage
        Return restNFT.SaveNFTLocations(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getNFTLocationHeatmap(<FromBody> req As GetNFTLocationHeatmapInput) As HttpResponseMessage
        Return restNFT.GetNFTLocationHeatmap(Request, req)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFTPaymentAccount(<FromBody> req As SaveNFTPaymentAccountInput) As HttpResponseMessage
        Return restNFT.SaveNFTPaymentAccount(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetNFTPerfornace(<FromBody> req As GetNFTPerfornaceInput) As HttpResponseMessage
        Return restNFT.GetNFTPerfornace(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getNFTStats(<FromBody> req As GetNFTStatsInput) As HttpResponseMessage
        Return restNFT.GetNFTStats(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getNFTStatsByGroup(<FromBody> req As GetNFTStatsByGroupInput) As HttpResponseMessage
        Return restNFT.GetNFTStatsByGroup(Request, req)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFTWithdrawAmount(<FromBody> req As SaveNFTWithdrawAmountInput) As HttpResponseMessage
        Return restNFT.SaveNFTWithdrawAmount(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getNFTAsset(<FromBody> req As GetNFTAssetInput) As HttpResponseMessage
        Return restNFT.GetNFTAsset(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetNFTAssetDetails(<FromBody> req As GetNFTAssetDetailsInput) As HttpResponseMessage
        Return restNFT.GetNFTAssetDetails(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFTAsset(<FromBody> req As SaveNFTAssetInput) As HttpResponseMessage
        Return restNFT.SaveNFTAsset(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFTAssetBulk(<FromBody> req As SaveNFTAssetBulkInput) As HttpResponseMessage
        Return restNFT.SaveNFTAssetBulk(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function exportNFTAssets(<FromBody> req As ExportNFTAssetsInput) As HttpResponseMessage
        Return restNFT.ExportNFTAssets(Request, req)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getNFTAssetTags(<FromBody> req As getNFTAssetTagsInput) As HttpResponseMessage
        Return restNFT.GetNFTAssetTags(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFTAssetTag(<FromBody> req As AccountNFTAssetTag) As HttpResponseMessage
        Return restNFT.SaveNFTAssetTag(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNFTAssetTagOrder(<FromBody> req As SaveNFTAssetTagOrderInput) As HttpResponseMessage
        Return restNFT.SaveNFTAssetTagOrder(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getCustomViews(<FromBody> req As GetCustomViewsInput) As HttpResponseMessage
        Return restNFT.GetCustomViews(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveCustomView(<FromBody> req As CustomView) As HttpResponseMessage
        Return restNFT.SaveCustomView(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getTableColumns(<FromBody> req As GetTableColumnsInput) As HttpResponseMessage
        Return restNFT.GetTableColumns(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function availableNftView(<FromBody> req As AvailableNftViewInput) As HttpResponseMessage
        Return restNFT.AvailableNftView(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function poolPackages(<FromBody> req As PoolPackagesInput) As HttpResponseMessage
        Return restNFT.PoolPackages(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function poolPayout(<FromBody> req As PoolPayoutInput) As HttpResponseMessage
        Return restNFT.PoolPayout(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getPoolPayoutOrigin(<FromBody> req As GetPoolPayoutOrigininput) As HttpResponseMessage
        Return restNFT.GetPoolPayoutOrigin(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function exportPoolPayout(<FromBody> req As ExportPoolPackageInput) As HttpResponseMessage
        Return restNFT.ExportPoolPayout(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function exportPoolPayoutChart(<FromBody> req As PoolPayoutInput) As HttpResponseMessage
        Return restNFT.ExportPoolPayoutChart(Request, req)
    End Function



    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function poolEarnings(<FromBody> req As PoolEarningsInput) As HttpResponseMessage
        Return restNFT.PoolEarnings(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function exportPoolEarnings(<FromBody> req As ExportPoolPackageInput) As HttpResponseMessage
        Return restNFT.ExportPoolEarnings(Request, req)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function blockchainStats(<FromBody> req As BlockchainStatsInput) As HttpResponseMessage
        Return restNFT.BlockchainStats(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function exportBlockchainStats(<FromBody> req As BlockchainStatsInput) As HttpResponseMessage
        Return restNFT.ExportBlockchainStats(Request, req)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function exportPoolPackage(<FromBody> req As ExportPoolPackageInput) As HttpResponseMessage
        Return restNFT.ExportPoolPackage(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function nftInvoiceFilters(<FromBody> req As NftInvoiceFiltersInput) As HttpResponseMessage
        Return restNFT.NftInvoiceFilters(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function nftInvoices(<FromBody> req As NftInvoicesInput) As HttpResponseMessage
        Return restNFT.NftInvoices(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getNftInvoiceRules() As HttpResponseMessage
        Return restNFT.GetNftInvoiceRules(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNftInvoiceRules(<FromBody> req As SaveNftInvoiceRuleInput) As HttpResponseMessage
        Return restNFT.SaveNftInvoiceRules(Request, req)
    End Function

#End Region

#Region "MPC"
    <HttpGet>
    Public Function test() As String
        Return $"success {Date.Now}"
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function mpcStartWalletCreation(<FromBody> req As CreateWalletRequestDto) As HttpResponseMessage
        Return RestMPC.StartWalletCreation(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function mpcGetTransactionSigningDetails(<FromBody> req As GetTransactionSigningDetailsRequestDto) As HttpResponseMessage
        Return RestMPC.GetTransactionSigningDetails(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function mpcStartTransactionSigning(<FromBody> req As SignTransactionRequestDto) As HttpResponseMessage
        Return RestMPC.StartTransactionSigning(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function mpcFinishTransactionSigning(<FromBody> req As FinishTransactionSigningRequestDto) As HttpResponseMessage
        Return RestMPC.FinishTransactionSigning(Request, req)
    End Function

    <HttpPost>
    Public Function mpcTestGetTransactionSigningDetails(<FromBody> req As GetTransactionSigningDetailsRequestDto) As HttpResponseMessage
        Return RestMPC.TestGetTransactionSigningDetails(Request, req)
    End Function

    <HttpPost>
    Public Function mpcTestStartTransactionSigning(<FromBody> req As SignTransactionRequestDto) As HttpResponseMessage
        Return RestMPC.TestStartTransactionSigning(Request, req)
    End Function

    <HttpPost>
    Public Function mpcTestFinishTransactionSigning(<FromBody> req As FinishTransactionSigningRequestDto) As HttpResponseMessage
        Return RestMPC.TestFinishTransactionSigning(Request, req)
    End Function

    <HttpPost>
    Public Function mpcTestGetTransactionSigningDetailsV2(<FromBody> req As TestGetTransactionSigningDetailsV2RequestDto) As HttpResponseMessage
        Return RestMPC.TestGetTransactionSigningDetailsV2(Request, req)
    End Function

    <HttpPost>
    Public Function mpcTestStartTransactionSigningV2(<FromBody> req As SignTransactionRequestDto) As HttpResponseMessage
        Return RestMPC.TestStartTransactionSigningV2(Request, req)
    End Function

    <HttpPost>
    Public Function mpcTestFinishTransactionSigningV2(<FromBody> req As FinishTransactionSigningRequestDto) As HttpResponseMessage
        Return RestMPC.TestFinishTransactionSigningV2(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function mpcKeyValidationGetMessage(<FromBody> req As KeyValidationGetMessageRequestDto) As HttpResponseMessage
        Return RestMPC.KeyValidationGetMessage(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function mpcKeyValidationStartSigning(<FromBody> req As SignTransactionRequestDto) As HttpResponseMessage
        Return RestMPC.KeyValidationStartSigning(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function mpcKeyValidationFinishSigning(<FromBody> req As FinishTransactionSigningRequestDto) As HttpResponseMessage
        Return RestMPC.KeyValidationFinishSigning(Request, req)
    End Function

#End Region

#Region "MPCDealerFproxy"
    <HttpPost>
    Public Function mpcSignup(<FromBody> req As PartySignupRequestDto) As HttpResponseMessage
        Return RestMPC.Signup(Request, req)
    End Function

    <HttpPost>
    Public Function mpcBroadcast(<FromBody> req As SendBroadcastRequestDto) As HttpResponseMessage
        Return RestMPC.Broadcast(Request, req)
    End Function

    <HttpPost>
    Public Function mpcPollForBroadcasts(<FromBody> req As PollForBroadcastsRequestDto) As HttpResponseMessage
        Return RestMPC.PollForBroadcasts(Request, req)
    End Function

    <HttpPost>
    Public Function mpcSendP2P(<FromBody> req As SendP2PRequestDto) As HttpResponseMessage
        Return RestMPC.SendP2P(Request, req)
    End Function

    <HttpPost>
    Public Function mpcPollForP2P(<FromBody> req As PollForP2PRequestDto) As HttpResponseMessage
        Return RestMPC.PollForP2P(Request, req)
    End Function
#End Region

#Region "Reports"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getReports(<FromBody> req As GetReportsInput) As HttpResponseMessage
        Return restReports.GetReports(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function runReport(<FromBody> req As RunReportInput) As HttpResponseMessage
        Return restReports.RunReport(Request, req)
    End Function

#End Region

#Region "Invest"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getInvestOffers(<FromBody> req As GetInvestOffersInput) As HttpResponseMessage
        Return RestInvest.GetInvestOffers(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetInvestPositions() As HttpResponseMessage
        Return RestInvest.GetInvestPositions(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetInvestTimeline(<FromBody> req As GetInvestTimelineInput) As HttpResponseMessage
        Return RestInvest.GetInvestTimeline(Request, req)
    End Function
#End Region


#Region "Users"
    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersLogin(<FromBody> req As LoginInput) As HttpResponseMessage
        Return restUsers.Login(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getCredentials() As HttpResponseMessage
        Return restUsers.GetCredentials(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function UpdateCredentials(<FromBody> req As UpdateCredentialsInput) As HttpResponseMessage
        Return restUsers.UpdateCredentials(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function makeCredentialOptions(request As HttpRequestMessage, input As MakeCredentialOptionsInput) As HttpResponseMessage
        Return restUsers.MakeCredentialOptions(request, input)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function makeCredential(request As HttpRequestMessage, input As MakeCredentialInput) As HttpResponseMessage
        Return restUsers.MakeCredential(request, input)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function assertionOptions(request As HttpRequestMessage) As HttpResponseMessage
        Return restUsers.AssertionOptions(request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function makeAssertion(request As HttpRequestMessage, input As AuthenticatorAssertionRawResponse) As HttpResponseMessage
        Return restUsers.MakeAssertion(request, input)
    End Function



    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersTempInfo(<FromBody> req As String) As HttpResponseMessage
        Dim CN As New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Try
            SessionBasket.CurrentVisitor.GetUserInfoFromString(CN, 1, req)
            Return Request.CreateResponse(Net.HttpStatusCode.OK)
        Catch ex As Exception
            Dim res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(New DataItem() With {.ID = "critical", .Value = ex.Message}), Encoding.UTF8, "application/json")
            Return res
        End Try
    End Function


    <Controller.Auth.UserAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getUniqueID() As HttpResponseMessage
        Return restUsers.GetUniqueID(Request)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersLogoff(<FromBody> req As LogoffInput) As HttpResponseMessage
        Return restUsers.Logoff(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersRegister(<FromBody> req As RegisterInput) As HttpResponseMessage
        Return restUsers.Register(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersCloseCustomer(<FromBody> req As CloseCustomerRequest) As HttpResponseMessage
        Return restUsers.CloseCustomer(Request, req)
    End Function


    <HttpPost>
    <Controller.Auth.OpenAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersGetKYC() As HttpResponseMessage
        Return restUsers.GetKYC(Request)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveCustomerPin(<FromBody> req As SaveCustomerPinInput) As HttpResponseMessage
        Return restUsers.SaveCustomerPin(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveCustomerGroup(<FromBody> req As SaveCustomerGroupInput) As HttpResponseMessage
        Return restUsers.SaveCustomerGroup(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveCustomerTier(<FromBody> req As SaveCustomerTierInput) As HttpResponseMessage
        Return restUsers.SaveCustomerTier(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveCustomerStatus(<FromBody> req As SaveCustomerStatusInput) As HttpResponseMessage
        Return restUsers.SaveCustomerStatus(Request, req)
    End Function


    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetMonitorRules(<FromBody> req As GetMonitorRulesInput) As HttpResponseMessage
        Return restUsers.GetMonitorRules(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetMonitorAlerts(<FromBody> req As GetMonitorAlertsInput) As HttpResponseMessage
        Return restUsers.GetMonitorAlerts(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetKYCRejectReasons() As HttpResponseMessage
        Return restUsers.GetKYCRejectReasons(Request)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetKYCs(<FromBody> req As GetKYCsInput) As HttpResponseMessage
        Return restUsers.GetKYCs(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveKycStaus(<FromBody> req As SaveKycStausInput) As HttpResponseMessage
        Return restUsers.SaveKycStaus(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveKYC(<FromBody> req As kycViewFull) As HttpResponseMessage
        Return restUsers.SaveKYC(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveKYCdoc() As HttpResponseMessage
        Return restUsers.SaveKYCdoc(Request)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveKYCRule(<FromBody> req As SaveKYCRuleInput) As HttpResponseMessage
        Return restUsers.SaveKYCRule(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetCustomers(<FromBody> req As GetCustomersInput) As HttpResponseMessage
        Return restUsers.GetCustomers(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveCustomers(<FromBody> req As SaveCustomersInput) As HttpResponseMessage
        Return restUsers.SaveCustomers(Request, req)
    End Function






    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function changePassword(<FromBody> req As ChangePasswordInput) As HttpResponseMessage
        Return restUsers.ChangePassword(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function resetPin(<FromBody> req As ResetPinInput) As HttpResponseMessage
        Return restUsers.ResetPin(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveEmailSecurityCode(<FromBody> req As SaveEmailSecurityCodeInput) As HttpResponseMessage
        Return restUsers.SaveEmailSecurityCode(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function reset2fa(<FromBody> req As reset2faInput) As HttpResponseMessage
        Return restUsers.Reset2fa(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function resetQuestions(<FromBody> req As ResetQuestionsInput) As HttpResponseMessage
        Return restUsers.ResetQuestions(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getUsers(<FromBody> req As GetUsersInput) As HttpResponseMessage
        Return restUsers.GetUsers(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveUser(<FromBody> req As SaveUserInput) As HttpResponseMessage
        Return restUsers.SaveUser(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveCustomerMaster(<FromBody> userID As Object) As HttpResponseMessage
        Return restUsers.SaveCustomerMaster(Request, Common.ConvertInteger(userID))
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function sendInvite(<FromBody> inviteID As Object) As HttpResponseMessage
        Return restUsers.SendInvite(Request, Common.ConvertInteger(inviteID))
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getUserProfiles(<FromBody> userid As Object) As HttpResponseMessage
        Return restUsers.GetUserProfiles(Request, Common.ConvertInteger(userid))
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveUserProfiles(<FromBody> req As SaveUserProfilesInput) As HttpResponseMessage
        Return restUsers.SaveUserProfiles(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function createNewCustomer(<FromBody> req As CreateNewCustomerInput) As HttpResponseMessage
        Return restUsers.CreateNewCustomer(Request, req.Name, req.ServiceFee, req.TaxFee, req.ExchangeFee, req.Tag, req.company, req.address1, req.address2, req.city, req.state, req.zip, req.country, req.phone, req.mining)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function GetCustomersByEmail(<FromBody> emailAddress As String) As HttpResponseMessage
        Throw New Exception("not available through json")
        restUsers.GetCustomersByEmail(emailAddress)
        Return Nothing
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function verifyIdentity(<FromBody> req As VerifyIdentityInput) As HttpResponseMessage
        Return restUsers.VerifyIdentity(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function verifyPhoneEmail(<FromBody> req As VerifyPhoneEmailInput) As HttpResponseMessage
        Return restUsers.VerifyPhoneEmail(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveAnnouncement(<FromBody> req As SaveAnnouncementInput) As HttpResponseMessage
        Return restUsers.SaveAnnouncement(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getAnnouncement() As HttpResponseMessage
        Return restUsers.GetAnnouncement(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function unblockUser(<FromBody> req As UnblockUserInput) As HttpResponseMessage
        Return restUsers.UnblockUser(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function backofficeGetUsers(<FromBody> req As BackofficeGetUsersInput) As HttpResponseMessage
        Return restUsers.BackofficeGetUsers(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function backofficeGetUserDetails(<FromBody> req As BackofficeGetUserDetailsInput) As HttpResponseMessage
        Return restUsers.BackofficeGetUserDetails(Request, req)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getTransactionApprovals() As HttpResponseMessage
        Return restUsers.GetTransactionApprovals(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveTransactionApproval(<FromBody> req As SaveTransactionApprovalInput) As HttpResponseMessage
        Return restUsers.SaveTransactionApproval(Request, req)

    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersEdit() As HttpResponseMessage
        Return siteUsers.Edit(Request)
    End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function usersSave() As HttpResponseMessage
    '    Return siteUsers.Save(Request)
    'End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersPassword() As HttpResponseMessage
        Return siteUsers.Password(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersResetPin() As HttpResponseMessage
        Return siteUsers.ResetPin(Request)
    End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function usersReset2fa() As HttpResponseMessage
    '    Return siteUsers.Reset2fa(Request)
    'End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersSaveNotifications() As HttpResponseMessage
        Return siteUsers.SaveNotifications(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersSaveConfirmPayment() As HttpResponseMessage
        Return siteUsers.SaveConfirmPayment(Request)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersRemopve() As HttpResponseMessage
        Return siteUsers.Remove(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersChangeMaster() As HttpResponseMessage
        Return siteUsers.ChangeMaster(Request)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersChangeGroup() As HttpResponseMessage
        Return siteUsers.ChangeGroup(Request)
    End Function

    <HttpPost>
    <Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersPinCustomer() As HttpResponseMessage
        Return siteUsers.PinCustomer(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersAvailableCompanies() As HttpResponseMessage
        Return siteUsers.AvailableCompanies(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersInvalidateDevice() As HttpResponseMessage
        Return siteUsers.InvalidateDevice(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersUnblock() As HttpResponseMessage
        Return siteUsers.Unblock(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersEditUserProfiles() As HttpResponseMessage
        Return siteUsers.EditUserProfiles(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersSaveUserProfiles() As HttpResponseMessage
        Return siteUsers.SaveUserProfiles(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function userSaveDevice() As HttpResponseMessage
        Return siteUsers.SaveDevice(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersSendInvite() As HttpResponseMessage
        Return siteUsers.SendInvite(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersUserLookup() As HttpResponseMessage
        Return siteUsers.UserLookup(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersTransactionApprovalRules() As HttpResponseMessage
        Return siteUsers.TransactionApprovalRules(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersSaveCustomerApprovalRule() As HttpResponseMessage
        Return siteUsers.SaveCustomerApprovalRule(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersTransactionApproval() As HttpResponseMessage
        Return siteUsers.TransactionApproval(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersSaveTransactionApproval() As HttpResponseMessage
        Return siteUsers.SaveTransactionApproval(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersGenerateMerchantAPI() As HttpResponseMessage
        Return siteUsers.GenerateMerchantAPI(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersPrepareMerchantCard() As HttpResponseMessage
        Return siteUsers.PrepareMerchantCard(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function usersSaveMerchantCard() As HttpResponseMessage
        Return siteUsers.SaveMerchantCard(Request)
    End Function
#End Region

#Region "Settings"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function settingsGetLookupData() As HttpResponseMessage
        Return restSettings.GetLookupData(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getSettingsData() As HttpResponseMessage
        Return restSettings.GetSettingsData(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getEventLog(<FromBody> req As getEventLogInput) As HttpResponseMessage
        Return restSettings.GetEventLog(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getDevices() As HttpResponseMessage
        Return restSettings.GetDevices(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveDevices(<FromBody> req As SaveDevicesInput) As HttpResponseMessage
        Return restSettings.SaveDevices(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getNotifications() As HttpResponseMessage
        Return restSettings.GetNotifications(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveNotifications(<FromBody> req As SaveNotificationsInput) As HttpResponseMessage
        Return restSettings.SaveNotifications(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getApprovalRules() As HttpResponseMessage
        Return restSettings.GetApprovalRules(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveApprovalRules(<FromBody> req As ApprovalRule) As HttpResponseMessage
        Return restSettings.SaveApprovalRules(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveCustomer(<FromBody> req As SaveCustomerInput) As HttpResponseMessage
        Return restSettings.SaveCustomer(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function resetQbCache() As HttpResponseMessage
        Return restSettings.ResetQbCache(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getQBUrl() As HttpResponseMessage
        Return restSettings.GetQBUrl(Request)
    End Function


    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function delinkQB() As HttpResponseMessage
        Return restSettings.DelinkQB(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function newQBcategory(<FromBody> req As NewQBcategoryInput) As HttpResponseMessage
        Return restSettings.NewQBcategory(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function generateMerchantAPI(<FromBody> req As GenerateMerchantAPIInput) As HttpResponseMessage
        Return restSettings.GenerateMerchantAPI(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getMerchantSettings() As HttpResponseMessage
        Return restSettings.GetMerchantSettings(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveMerchantSettings(<FromBody> req As MerchantSettings) As HttpResponseMessage
        Return restSettings.SaveMerchantSettings(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function SaveAccountingInvoiceToAccountID(<FromBody> req As SaveAccountingInvoiceToAccountIDInput) As HttpResponseMessage
        Return restSettings.SaveAccountingInvoiceToAccountID(Request, req)
    End Function



#End Region



#Region "KYC"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycSearch() As HttpResponseMessage
        Return siteKyc.Search(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycSaveKYCStatus() As HttpResponseMessage
        Return siteKyc.SaveKYCStatus(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycUpload() As HttpResponseMessage
        Return siteKyc.ProcessUploads(Request)
    End Function

    <HttpPost> <ActionName("kycVerify")>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycVerifyStart() As HttpResponseMessage
        Return siteKyc.VerifyStart(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycValidate() As HttpResponseMessage
        Return siteKyc.VerifyValidate(Request)
    End Function

    '<HttpPost>
    '<Controller.Auth.UserAuthAttribute> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function kycCountryStates() As HttpResponseMessage
    '    Return siteKyc.CountryStates(Request)
    'End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycDetails() As HttpResponseMessage
        Return siteKyc.Details(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycMonitorAlerts() As HttpResponseMessage
        Return siteKyc.GetMonitorAlerts(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycBuildRequestTierBox() As HttpResponseMessage
        Return siteKyc.BuildRequestTierBox(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycRequestTierSave() As HttpResponseMessage
        Return siteKyc.RequestTierSave(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycDocMark() As HttpResponseMessage
        Return siteKyc.DocumentSave(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycStatusChange() As HttpResponseMessage
        Return siteKyc.StatusChange(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycTierChange() As HttpResponseMessage
        Return siteKyc.TierChange(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function kycRuleSave() As HttpResponseMessage
        Return siteKyc.RuleSave(Request)
    End Function

#End Region


#Region "Cashflow"
    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function cashflowSearch() As HttpResponseMessage
    '    Return siteCashflow.Search(Request)
    'End Function

    '<HttpPost>
    '<Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    'Public Function cashflowSearchSuggest() As HttpResponseMessage
    '    Return siteCashflow.SearchSuggest(Request)
    'End Function
#End Region


#Region "Proxy"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function proxySearch() As HttpResponseMessage
        Return siteProxy.Search(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function proxySaveItem() As HttpResponseMessage
        Return siteProxy.SaveItem(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function proxyCheckProxy() As HttpResponseMessage
        Return siteProxy.CheckProxy(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function proxyRemove() As HttpResponseMessage
        Return siteProxy.Remove(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function proxyCreateZone() As HttpResponseMessage
        Return siteProxy.CreateZone(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function proxyCreateProxy() As HttpResponseMessage
        Return siteProxy.CreateProxy(Request)
    End Function

#End Region

#Region "Reserves"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function reserveSendFunds() As HttpResponseMessage
        Return siteReserves.SendFunds(Request)
    End Function
#End Region

#Region "Tickets"
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getTickets(<FromBody> req As GetTicketsInput) As HttpResponseMessage
        Return restTickets.GetTickets(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getTicketBoards() As HttpResponseMessage
        Return restTickets.GetTicketBoards(Request)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function addTicket(<FromBody> req As Ticket) As HttpResponseMessage
        Return restTickets.AddTicket(Request, req)
    End Function

    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function getAsanaProjectData() As HttpResponseMessage
        Return restTickets.GetAsanaProjectData(Request)
    End Function
    <HttpPost>
    <Controller.Auth.SessionAuth> <Controller.Auth.bbaAuthorizeAttrubute>
    Public Function saveAsanaTask(<FromBody> req As SaveAsanaTaskInput) As HttpResponseMessage
        Return restTickets.SaveAsanaTask(Request, req)
    End Function



#End Region
End Class