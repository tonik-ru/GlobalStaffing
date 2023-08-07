Option Strict On
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto

<WorkingPeriod(60)>
Public Class CreditHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim DS As DataSet

            DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetBbCredit", {New SqlParameter("@confirmStatus", eTransactionStatus.bbBurn)}).ConfigureAwait(False)
            If DS.Tables(0).Rows.Count > 0 Then
                For Each R As DataRow In DS.Tables(0).Select("", "id")
                    Dim T As New TransactionCredit(R)
                    Await ProcessStep9(T).ConfigureAwait(False)
                Next
            End If

            DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetBbCredit", {New SqlParameter("@confirmStatus", eTransactionStatus.SentToDestination)}).ConfigureAwait(False)
            If DS.Tables(0).Rows.Count > 0 Then
                For Each R As DataRow In DS.Tables(0).Select("", "id")
                    Dim T As New TransactionCredit(R)
                    Await ProcessStep8(T).ConfigureAwait(False)
                Next
            End If

            DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetBbCredit", {New SqlParameter("@confirmStatus", eTransactionStatus.Processing)}).ConfigureAwait(False)
            If DS.Tables(0).Rows.Count > 0 Then
                For Each R As DataRow In DS.Tables(0).Select("", "id")
                    Dim T As New TransactionCredit(R)
                    Await ProcessStep4(T).ConfigureAwait(False)
                Next
            End If

            DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetBbCredit", {New SqlParameter("@confirmStatus", eTransactionStatus.Pending)}).ConfigureAwait(False)
            If DS.Tables(0).Rows.Count > 0 Then
                For Each R As DataRow In DS.Tables(0).Select("", "id")
                    Dim T As New TransactionCredit(R)
                    Dim Coin = CoinList.FindCoin(R("coinCode").ToString, "BB")
                    Await ProcessStep1(T, Coin).ConfigureAwait(False)
                Next
            End If



        Catch ex As Exception
            Logger.Log("CreditHandler.RunAsync", ex)
        End Try
    End Function

    Private Function GetRequestID(T As TransactionCredit) As String
        Return "BBc" & T.id.ToString
    End Function

    Private Async Function ProcessStep1(T As TransactionCredit, Coin As CryptoCoin) As Task(Of Boolean)
        Dim pList As New List(Of SqlParameter)

        If T.taskID = 0 Then
            ' Mint coins
            ' Checking for an entry in bbCoinBook with the same request ID
            Dim requestID = GetRequestID(T)
            Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByRequestID(eBBOpCode.Mint, requestID)
            If existingBBCoinBook IsNot Nothing Then
                Return False
            End If
            'Dim taskID = Await GlobalStaffingCrypto.Crypto.MintCoin(Coin, T.mintWallet, T.amount, "BBc" & T.id.ToString()).ConfigureAwait(False)
            'pList.Add(New SqlParameter("@id", -1L))
            'pList.Add(New SqlParameter("@customerID", T.customerID))
            'pList.Add(New SqlParameter("@coinCode", T.coinCode))
            'pList.Add(New SqlParameter("@address", T.mintWallet))
            'pList.Add(New SqlParameter("@amount", T.amount))
            'pList.Add(New SqlParameter("@taskID", taskID))
            'pList.Add(New SqlParameter("@txID", DBNull.Value))
            'pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            'pList.Add(New SqlParameter("@parentTransactionID", DBNull.Value))

            'Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
            T.bbCoinBookID = Await BBCoinProcessor.RequestMintCoin(requestID, T.customerID, T.coinCode, T.mintWallet, T.amount)
            'T.bbCoinBookID = GlobalStaffing.Common.ConvertInteger(DT.Rows(0).Item("id"))
            'T.taskID = taskID
        End If


        pList.Clear()
        pList.Add(New SqlParameter("@id", T.id))
        pList.Add(New SqlParameter("@customerID", T.customerID))
        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
        pList.Add(New SqlParameter("@bbCoinBookID", T.bbCoinBookID))

        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBbCredit", pList.ToArray).ConfigureAwait(False)

        Return True
    End Function

    Private Async Function ProcessStep4(T As TransactionCredit) As Task(Of Boolean)
        Dim pList As New List(Of SqlParameter)

        'Dim result = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(T.taskID).ConfigureAwait(False)
        'If result.IsFinished AndAlso result.IsSuccessful Then
        '    pList.Clear()
        '    pList.Add(New SqlParameter("@id", T.bbCoinBookID))
        '    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
        '    pList.Add(New SqlParameter("@opTxId", result.TxId))
        '    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
        'ElseIf result.IsFinished AndAlso Not result.IsSuccessful Then
        '    pList.Clear()
        '    pList.Add(New SqlParameter("@id", T.bbCoinBookID))
        '    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
        '    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
        'End If
        Dim existingBBCoinBook As BBCoinBook
        If T.bbCoinBookID > 0 Then
            existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByID(T.bbCoinBookID)
        Else
            existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByRequestID(eBBOpCode.Mint, GetRequestID(T))
        End If

        'If result.IsFinished Then

        'If result.IsSuccessful Then
        If BBCoinProcessor.IsSuccessful(existingBBCoinBook) Then
            Await GetProfileAsync(T.toCustomerID, "Credits " & T.fromCustomerName, T.coinCode, "BB", T.mintWallet, T.mintWallet).ConfigureAwait(False)

            Dim Profile = Await GetProfileAsync(T.customerID, "Credits " & T.toCustomerName, T.coinCode, "BB", T.toWallet, T.toWallet).ConfigureAwait(False)

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", T.customerID))
            params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.VendorAutoPay))
            params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
            params.Add(New SqlParameter("@fromWallet", T.mintWallet.ToLower))
            params.Add(New SqlParameter("@fromWalletBB", DBNull.Value))
            params.Add(New SqlParameter("@toWallet", T.toWallet.ToLower))
            params.Add(New SqlParameter("@toWalletBB", DBNull.Value))
            params.Add(New SqlParameter("@fromCoinCode", T.coinCode))
            params.Add(New SqlParameter("@toCoinCode", T.coinCode))
            params.Add(New SqlParameter("@fromAmountFiat", T.amount))
            params.Add(New SqlParameter("@fromAmount", T.amount))
            params.Add(New SqlParameter("@toAmountFiat", T.amount))
            params.Add(New SqlParameter("@toAmount", T.amount))
            params.Add(New SqlParameter("@fromAmountFixed", 1))
            params.Add(New SqlParameter("@fromNetwork", "BB"))
            params.Add(New SqlParameter("@network", "BB"))
            params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))

            params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", DBNull.Value))
            params.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Immediate))

            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", params.ToArray).ConfigureAwait(False)
            Dim transactionID As Integer = CInt(dt.Rows(0).Item("id"))


            pList.Clear()
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", T.customerID))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.SentToDestination))
            pList.Add(New SqlParameter("@toTransactionID", transactionID))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBbCredit", pList.ToArray).ConfigureAwait(False)
        Else
            pList.Clear()
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", T.customerID))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBbCredit", pList.ToArray).ConfigureAwait(False)
        End If

        'End If

        Return True
    End Function

    Private Async Function ProcessStep8(T As TransactionCredit) As Task(Of Boolean)
        If T.toConfirmStatus = eTransactionStatus.Complete Then
            Dim pList As New List(Of SqlParameter)

            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", T.customerID))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBbCredit", pList.ToArray).ConfigureAwait(False)
        ElseIf T.toConfirmStatus = eTransactionStatus.Cancelled Then
            Dim burn As Boolean = False
            Dim Coin = CoinList.FindCoin(T.coinCode, "BB")
            If T.toTxID <> "" Then
                Dim Status As eTransactionStatus = CType(Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(Coin, T.toTxID), Nothing, Coin, 0).ConfigureAwait(False), eTransactionStatus)
                If Status <> eTransactionStatus.Complete AndAlso Status <> eTransactionStatus.Processing Then
                    burn = True
                End If
            Else
                burn = True
            End If

            Dim pList As New List(Of SqlParameter)
            If burn Then
                Dim requestID = "BBc" & T.id.ToString()
                Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByRequestID(eBBOpCode.Burn, requestID)
                If existingBBCoinBook Is Nothing Then
                    Await BBCoinProcessor.RequestBurnCoin(requestID, T.customerID, Coin.CoinCode, HandlerBase.bbWalletAddress, T.amount, T.toTxID, T.toTransactionID)
                    Return False
                End If
                If Not existingBBCoinBook.TaskID.HasValue OrElse existingBBCoinBook.TaskID = 0 Then
                    Return False
                End If
                'Dim taskID = Await GlobalStaffingCrypto.Crypto.BurnCoin(Coin, HandlerBase.bbWalletAddress, T.amount, "BBc" & T.id.ToString()).ConfigureAwait(False)

                'pList.Add(New SqlParameter("@id", -1L))
                'pList.Add(New SqlParameter("@customerID", T.customerID))
                'pList.Add(New SqlParameter("@opCode", eBBOpCode.Burn))
                'pList.Add(New SqlParameter("@coinCode", Coin.CoinCode))
                'pList.Add(New SqlParameter("@address", HandlerBase.bbWalletAddress))
                'pList.Add(New SqlParameter("@amount", T.amount))
                'pList.Add(New SqlParameter("@taskID", taskID))
                'pList.Add(New SqlParameter("@txID", T.toTxID))
                'pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                'pList.Add(New SqlParameter("@parentTransactionID", T.toTransactionID))

                'Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                'T.bbCoinBookRefundId = GlobalStaffing.Common.ConvertInteger(DT.Rows(0).Item("id"))
                T.bbCoinBookRefundId = existingBBCoinBook.Id

                pList.Clear()
                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", T.customerID))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.bbBurn))
                pList.Add(New SqlParameter("@bbCoinBookRefundId", T.bbCoinBookRefundId))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBbCredit", pList.ToArray).ConfigureAwait(False)
            Else

                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", T.customerID))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBbCredit", pList.ToArray).ConfigureAwait(False)
            End If
        End If

        Return True
    End Function

    Private Async Function ProcessStep9(T As TransactionCredit) As Task(Of Boolean)
        'Dim pList As New List(Of SqlParameter)
        'pList.Add(New SqlParameter("@ID", T.bbCoinBookRefundId))
        'Dim dtBook = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pList.ToArray).ConfigureAwait(False)
        'If dtBook.Rows.Count > 0 Then
        '    Dim task = CInt(dtBook.Rows(0)("taskID"))
        '    Dim result = Await GlobalStaffingCrypto.Crypto.GetBurnTokensTaskResult(task).ConfigureAwait(False)
        '    If result.IsFinished AndAlso result.IsSuccessful Then
        '        pList.Clear()
        '        pList.Add(New SqlParameter("@id", dtBook.Rows(0)("id")))
        '        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
        '        pList.Add(New SqlParameter("@opTxId", result.TxId))
        '        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
        '    ElseIf result.IsFinished AndAlso Not result.IsSuccessful Then
        '        pList.Clear()
        '        pList.Add(New SqlParameter("@id", dtBook.Rows(0)("id")))
        '        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
        '        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
        '    End If
        '    If result.IsFinished Then
        '        pList.Clear()
        '        pList.Add(New SqlParameter("@id", T.id))
        '        pList.Add(New SqlParameter("@customerID", T.customerID))
        '        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
        '        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBbCredit", pList.ToArray).ConfigureAwait(False)
        '    End If
        'End If
        Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByID(T.bbCoinBookRefundId)
        If BBCoinProcessor.IsFinished(existingBBCoinBook) Then
            Dim pl = ParametersList.Create("id", T.id) _
                .Add("customerID", T.customerID) _
                .Add("confirmStatus", eTransactionStatus.Cancelled)
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBbCredit", pl.ToArray).ConfigureAwait(False)
        End If
        Return True
    End Function

    Private Async Function GetProfileAsync(CustomerID As Integer, Name As String, coinCode As String, network As String, destinationWallet As String, incomingWallet As String) As Task(Of DestinationProfile)
        Dim DT As DataTable = (Await SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)).Tables(0)
        Dim rows As DataRow() = DT.Select("name = '" & Name & "'")

        If rows.Count > 0 Then
            Return New DestinationProfile(rows(0))
        Else
            Dim privateAddressID As Integer = 0
            Dim params As List(Of SqlParameter)

            rows = SessionBasket.Addresses(CustomerID).Select("type=1 and name = '" & Name & "'")
            If rows.Count > 0 Then
                privateAddressID = GlobalStaffing.Common.ConvertInteger(rows(0)("id"))
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", CustomerID))
                params.Add(New SqlParameter("@name", Name))
                params.Add(New SqlParameter("@company", Name))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 1))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", DBNull.Value))

                DT = Await DB.ExecuteDTAsync(CN, "spSaveAddress", params.ToArray).ConfigureAwait(False)
                privateAddressID = GlobalStaffing.Common.ConvertInteger(DT.Rows(0).Item("id"))

                SessionBasket.Addresses(CustomerID) = Nothing
            End If

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", CustomerID))
            params.Add(New SqlParameter("@createBy", DBNull.Value))
            params.Add(New SqlParameter("@name", Name))
            params.Add(New SqlParameter("@description", ""))
            params.Add(New SqlParameter("@AddressID", privateAddressID))
            params.Add(New SqlParameter("@Type", eDestinationProfileType.Wallet))
            params.Add(New SqlParameter("@destinationWallet", destinationWallet))
            If incomingWallet <> "" Then params.Add(New SqlParameter("@incomingWallet", destinationWallet))
            params.Add(New SqlParameter("@toCoinCode", coinCode))
            params.Add(New SqlParameter("@preferredNetwork", network))
            params.Add(New SqlParameter("@AnonymousType", 0))
            params.Add(New SqlParameter("@versionStamp", DBNull.Value))

            DT = Await DB.ExecuteDTAsync(CN, "spSaveProfile", params.ToArray).ConfigureAwait(False)
            Dim ID As Integer = GlobalStaffing.Common.ConvertInteger(DT.Rows(0).Item("id"))

            SessionBasket.ResetProfilesForCustomer(CustomerID)
            rows = (Await SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)).Tables(0).Select("id=" & ID)
            Return New DestinationProfile(rows(0))
        End If
    End Function

End Class
