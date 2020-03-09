Imports System.Net.Http
Imports System.Web.Http

Public Class SiteController
    Inherits ApiController

#Region "Common"

    <HttpPost> <ActionName("availbalance")>
    Public Function AvailableBalance() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteCommon.AvailableBalance(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpGet> <ActionName("qrimg")>
    Public Function QRImg() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteCommon.QRImg(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("checkProxy")>
    Public Function checkProxy() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteCommon.checkProxy(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("GetWallet")>
    Public Function GetWallet() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteCommon.GetWallet(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("availableFee")>
    Public Function AvailableFees() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteCommon.AvailableFees(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("2fa")>
    Public Function TwoFactorAuthonticate() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteCommon.TwoFactorAuthonticate(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function
#End Region


#Region "Wallets"

    <HttpPost> <ActionName("walletSort")>
    Public Function walletSort() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteWallets.walletSort(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("walletEditFeeReplenish")>
    Public Function walletEditFeeReplenish() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteWallets.EditFeeReplenish(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("walletSaveFeeReplenish")>
    Public Function walletSaveFeeReplenish() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteWallets.SaveFeeReplenish(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("walletForceBalanceRefresh")>
    Public Function walletForceBalanceRefresh() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteWallets.ForceBalanceRefresh(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("walletPrepareFundCard")>
    Public Function walletPrepareFundCard() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteWallets.prepareFundCard(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("walletInitiateFundCard")>
    Public Function walletInitiateFundCard() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteWallets.initiateFundCard(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("walletCalcTransferAmount")>
    Public Function walletCalcTransferAmount() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteWallets.CalcTransferAmount(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("walletPrepareTransfer")>
    Public Function walletPrepareTransfer() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteWallets.prepareTransfer(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function


    <HttpPost> <ActionName("walletStartTransferValidate")>
    Public Function walletStartTransferValidate() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteWallets.StartTransferValidate(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("walletStartTransfer")>
    Public Function walletStartTransfer() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteWallets.StartTransfer(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function
#End Region

#Region "Accounts"

    <HttpPost> <ActionName("accountsSearch")>
    Public Function accountsSearch() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteAccounts.Search(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("accountsEdit")>
    Public Function accountsEdit() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteAccounts.Edit(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("accountsSave")>
    Public Function accountsSave() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteAccounts.Save(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("accountsRemove")>
    Public Function accountsRemove() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteAccounts.Remove(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("accountsBankAccount")>
    Public Function accountsBankAccount() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteAccounts.BankAccount(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("accountsWyreBank")>
    Public Function accountsWyreBank() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteAccounts.WyreBank(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("accountsExport")>
    Public Function accountsExport() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteAccounts.Export(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("accountsGetBitPayCode")>
    Public Function accountsGetBitPayCode() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteAccounts.getBitPayCode(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function
#End Region

#Region "Deposits"
    <HttpPost> <ActionName("depositsSearch")>
    Public Function depositsSearch() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteDeposits.Search(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("depositsRenderhtml")>
    Public Function depositsRenderhtml() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteDeposits.Renderhtml(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function
#End Region

#Region "DepositSchedule"
    <HttpPost> <ActionName("depositScheduleSearch")>
    Public Function depositScheduleSearch() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteDepositSchedule.Search(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("depositScheduleEdit")>
    Public Function depositScheduleEdit() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteDepositSchedule.Edit(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("depositScheduleSave")>
    Public Function depositScheduleSave() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteDepositSchedule.Save(Request, False)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("depositScheduleRemove")>
    Public Function depositScheduleRemove() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteDepositSchedule.Save(Request, True)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("depositScheduleActiveFlag")>
    Public Function depositScheduleActiveFlag() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteDepositSchedule.ActiveFlag(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function
#End Region

#Region "Gift Cards"
    <HttpPost> <ActionName("giftCardGetCard")>
    Public Function giftCardGetCard() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteGiftCards.getCard(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("giftCardGetFees")>
    Public Function giftCardGetFees() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteGiftCards.GetFees(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("giftCardInititate")>
    Public Function giftCardInititate() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteGiftCards.Inititate(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("giftCardSearch")>
    Public Function giftCardSearch() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteGiftCards.Search(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("giftCardMark")>
    Public Function giftCardMark() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteGiftCards.Mark(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("giftCarEdit")>
    Public Function giftCarEdit() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteGiftCards.Edit(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("giftCarSave")>
    Public Function giftCarSave() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteGiftCards.Save(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function
#End Region

#Region "Profiles"
    <HttpPost> <ActionName("profilesEdit")>
    Public Function profilesEdit() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteProfiles.Edit(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("profilesSave")>
    Public Function profilesSave() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteProfiles.Save(Request, False)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("profilesRemove")>
    Public Function profilesRemove() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteProfiles.Save(Request, True)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("profilesBankAccount")>
    Public Function profilesBankAccount() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteProfiles.BankAccount(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("profilesQBURL")>
    Public Function profilesQBURL() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteProfiles.QbURL(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("profilesActiveFlag")>
    Public Function profilesActiveFlag() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteProfiles.ActiveFlag(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

#End Region


#Region "Recipients"
    <HttpPost> <ActionName("recipientsEdit")>
    Public Function recipientsEdit() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteRecipients.Edit(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("recipientsSave")>
    Public Function recipientsSave() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteRecipients.Save(Request, False)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("recipientsRemove")>
    Public Function recipientsRemove() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteRecipients.Save(Request, True)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("recipientsGetQBlookup")>
    Public Function recipientsGetQBlookup() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteRecipients.GetQBlookup(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function
#End Region

#Region "Schedule"
    <HttpPost> <ActionName("scheduleEdit")>
    Public Function scheduleEdit() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteSchedule.Edit(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("scheduleSave")>
    Public Function scheduleSave() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteSchedule.Save(Request, False)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("scheduleRemove")>
    Public Function scheduleRemove() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteSchedule.Remove(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function
#End Region

#Region "Transactions"
    <HttpPost> <ActionName("transactionsSearch")>
    Public Function transactionsSearch() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransactions.search(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transactionsRenderInvoice")>
    Public Function transactionsRenderInvoice() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransactions.renderInvoice(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transactionsSavenote")>
    Public Function transactionsSavenote() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransactions.SaveNote(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transactionsSaveInvoice")>
    Public Function transactionsSaveInvoice() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransactions.SaveInvoice(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transactionsInvoiceID")>
    Public Function transactionsInvoiceID() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransactions.InvoiceID(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transactionsResetInvoiceID")>
    Public Function transactionsResetInvoiceID() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransactions.ResetInvoiceID(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transactionsCancelInvoiceID")>
    Public Function transactionsCancelInvoiceID() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransactions.CancelInvoiceID(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transactionsMissingTransactions")>
    Public Function transactionsMissingTransactions() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransactions.MissingTransactions(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transactionsMapMissingTransactions")>
    Public Function transactionsMapMissingTransactions() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransactions.MapMissingTransactions(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transactionsTransferStatus")>
    Public Function transactionsTransferStatus() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransactions.TransferStatus(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function
#End Region

#Region "Transfer"
    <HttpPost> <ActionName("transferRenderInvoice")>
    Public Function transferRenderInvoice() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransfer.RenderInvoice(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transferRenderLastInvoice")>
    Public Function transferRenderLastInvoice() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransfer.RenderLastInvoice(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transferSave")>
    Public Function transferSave() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransfer.Save(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transferInitiate")>
    Public Function transferInitiate() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransfer.Initiate(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transferInitiateQuickPay")>
    Public Function transferInitiateQuickPay() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransfer.InitiateQuickPay(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transferTransferETA")>
    Public Function transferTransferETA() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransfer.TransferETA(Request, True)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transferEstimateTotal")>
    Public Function transferEstimateTotal() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransfer.TransferETA(Request, False)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("transferPrepareQuickpay")>
    Public Function transferPrepareQuickpay() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteTransfer.PrepareQuickpay(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

#End Region


#Region "Users"
    <HttpPost> <ActionName("usersEdit")>
    Public Function usersEdit() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteUsers.Edit(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("usersSave")>
    Public Function usersSave() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteUsers.Save(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("usersPassword")>
    Public Function usersPassword() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteUsers.Password(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("usersReset2fa")>
    Public Function usersReset2fa() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteUsers.Reset2fa(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("usersRemopve")>
    Public Function usersRemopve() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteUsers.Remove(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function

    <HttpPost> <ActionName("usersChangeMaster")>
    Public Function usersChangeMaster() As HttpResponseMessage
        Try
            If Web.HttpContext.Current Is Nothing Then
                Return Request.CreateErrorResponse(Net.HttpStatusCode.NotFound, "Bad Request")
            ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Return siteUsers.ChangeMaster(Request)

        Catch ex As Exception
            Return Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex.Message)
        End Try
    End Function
#End Region

End Class