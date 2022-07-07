Imports System.Data.SqlClient
Imports GlobalStaffing
Imports SCE.ViaBtc.Common.Models
Imports SCE.ViaBtc.Common.Models.ViaBtc
Imports SCE.ViaBtc.Common.Services

Public Class ViaBtc
    Private Async Function Button1_ClickAsync(sender As Object, e As EventArgs) As Task Handles Button1.Click
        Try
            Dim cn = New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim viaBtcToken = "token"
            Dim sql = "spgetnft"
            Dim ds = Await DB.ExecuteDSAsyncV2(cn, sql)
            Dim accountsDetails = ds.Tables(0).Select().Select(Function(x) New ViaBtcBBASubAccountDetails With
                                                                   {.NftId = x.Field(Of Integer)("Id"), .NftWallet = x.Field(Of String)("bankID"), .NftPendingBalance = x.Field(Of Decimal?)("pendingBalance")}).ToList()

            Dim viaBtcClient = New ViaBtcClient(viaBtcToken)
            Dim users = GetViaBtcUsers(viaBtcClient)

            For Each user As AccountInfo In users
                Dim onlyNumbers = New String(user.account.Where(Function(c) Char.IsDigit(c)).ToArray())

                Dim account = accountsDetails.Find(Function(x) x.NftId.ToString() = onlyNumbers)
                If account Is Nothing Then
                    Continue For
                End If
                Dim setUserIdResp = viaBtcClient.SetUserId(New SetUserIdRequest() With {.id = user.id}).GetAwaiter().GetResult()
                account.ViaBtcId = user.id
                account.AccountName = user.account

                'Dim ballance = viaBtcClient.GetAccountBalance().GetAwaiter().GetResult()
                Dim withdrawalSettings = viaBtcClient.GetAccountWithdrawalSettings().GetAwaiter().GetResult()
                If withdrawalSettings IsNot Nothing Then
                    Dim btcSett = withdrawalSettings.data.FirstOrDefault(Function(x) x.coin = "BTC")
                    If btcSett IsNot Nothing Then
                        account.BtcWithdrawalSetting = btcSett.minimal_payment
                        account.BtcWithdrawalWallet = btcSett.address
                    End If
                End If
                Dim history = GetLastViaBtcAccountWithdrawal(viaBtcClient)
                If history IsNot Nothing Then
                    account.LastWithdrawalDate = New DateTime(1970, 1, 1, 0, 0, 0, 0).AddSeconds(history.time)
                    account.LastWithdrawalAmount = history.amount
                End If

                accountsDetails.Add(account)
            Next

            DataGridView1.DataSource = GetResultsTable(accountsDetails)
            DataGridView1.AutoResizeColumns()
        Catch ex As Exception
            MessageBox.Show(ex.ToString())
        End Try

    End Function

    Private Function GetResultsTable(accounts As List(Of ViaBtcBBASubAccountDetails)) As DataTable
        Dim table = New DataTable()
        table.Columns.Add("NftId")
        table.Columns.Add("ViaBtcId")
        table.Columns.Add("ViaBtcAccountName")
        table.Columns.Add("NftBalance")
        table.Columns.Add("NftWallet")
        table.Columns.Add("ViaBtcWithdrawalSetting")
        table.Columns.Add("ViaBtcWithdrawalWallet")
        table.Columns.Add("ViaBtcLastWithdrawalDate")
        table.Columns.Add("ViaBtcLastWithdrawalAmount")
        For Each account As ViaBtcBBASubAccountDetails In accounts
            Dim dr = table.NewRow()
            dr("NftId") = account.NftId
            dr("ViaBtcId") = account.ViaBtcId
            dr("ViaBtcAccountName") = account.AccountName
            dr("NftBalance") = account.NftPendingBalance
            dr("NftWallet") = account.NftWallet
            dr("ViaBtcWithdrawalSetting") = account.BtcWithdrawalSetting
            dr("ViaBtcWithdrawalWallet") = account.BtcWithdrawalWallet
            dr("ViaBtcLastWithdrawalDate") = account.LastWithdrawalDate
            dr("ViaBtcLastWithdrawalAmount") = account.LastWithdrawalAmount
            table.Rows.Add(dr)
        Next

        Return table
    End Function

    Private Function GetViaBtcUsers(viaBtcClient As ViaBtcClient) As List(Of AccountInfo)
        Dim page = 1
        Dim users = New List(Of AccountInfo)
        While True
            Dim pageUsers = viaBtcClient.GetAccountUsers(page).GetAwaiter().GetResult()
            If pageUsers.data Is Nothing Then
                Exit While
            End If

            users.AddRange(pageUsers.data.data)
            If Not pageUsers.data.has_next Then
                Exit While
            End If

            page = page + 1
        End While

        Return users
    End Function

    Private Function GetLastViaBtcAccountWithdrawal(viaBtcClient As ViaBtcClient) As AccountWithdrawalHistory
        Dim page = 1
        Dim history = New AccountWithdrawalHistory
        Dim pageHistory = viaBtcClient.GetAccountWithdrawalHistory(page).GetAwaiter().GetResult()
        If pageHistory.data Is Nothing OrElse Not pageHistory.data.data.Any() Then
            Return Nothing
        End If

        history = pageHistory.data.data.FirstOrDefault()

        Return history
    End Function
End Class