Imports System.Data.SqlClient
Imports System.Text.RegularExpressions
Imports GlobalStaffing
Imports SCE.ViaBtc.Common.Models
Imports SCE.ViaBtc.Common.Models.ViaBtc
Imports SCE.ViaBtc.Common.Services

Public Class ViaBtc

    Private _accountDetails As List(Of ViaBtcBBASubAccountDetails)

    Private Async Function Button1_ClickAsync(sender As Object, e As EventArgs) As Task Handles Button1.Click
        Try
            Dim cn = New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
            'BuildTestData()
            'Return
            Dim viaBtcToken = "0b076f3e45bb9ab4e6581beb4c7953b0"
            Dim sql = "spgetnft"
            Dim ds = Await DB.ExecuteDSAsyncV2(cn, sql).ConfigureAwait(False)
            _accountDetails = ds.Tables(0).Select().Select(Function(x) New ViaBtcBBASubAccountDetails With
                                                                   {.NftId = x.Field(Of Integer)("Id"),
                                                                   .NftWallet = x.Field(Of String)("bankID"),
                                                                   .NftPendingBalance = x.Field(Of Decimal?)("pendingBalance"),
                                                                   .NftWithdrawalSetting = If(x.Field(Of String)("harvestData") IsNot Nothing,
                                                                                Regex.Match(x.Field(Of String)("harvestData"), "<minimalPaymentAmount>(.+?)<\/minimalPaymentAmount>")?.Groups(1).Value,
                                                                                Nothing)
                                                                   }).ToList()

            Dim viaBtcClient = New ViaBtcClient(viaBtcToken)
            Dim users = GetViaBtcUsers(viaBtcClient)

            For i = 1 To users.Count
                Dim user = users(i - 1)

                lblStatus.Text = $"{i} of {users.Count } - {user.account }"
                Application.DoEvents()
                Dim onlyNumbers = New String(user.account.Where(Function(c) Char.IsDigit(c)).ToArray())

                Dim account = _accountDetails.Find(Function(x) x.NftId.ToString() = onlyNumbers)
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

                '_accountDetails.Add(account)
            Next
            lblStatus.Text = ""

            DataGridView1.DataSource = GetResultsTable(_accountDetails)
            DataGridView1.AutoResizeColumns()
        Catch ex As Exception
            MessageBox.Show(ex.ToString())
        End Try

    End Function

    Private Sub BuildTestData()
        _accountDetails = New List(Of ViaBtcBBASubAccountDetails)

        _accountDetails.Add(New ViaBtcBBASubAccountDetails With {.NftId = 1, .NftWallet = "0x78D6c2363629e0fd8C9c53c32bD441B54E15666"})
        _accountDetails.Add(New ViaBtcBBASubAccountDetails With {.NftId = 7, .NftWallet = "1LZCNPTQsgFjfdwCUyAo2AQHqf8Uv25sFt", .BtcWithdrawalWallet = "13MULuveo1BY3KH6q82J3DztZ4NESikKpC", .NftWithdrawalSetting = "0.01", .BtcWithdrawalSetting = "0.01", .LastWithdrawalDate = Now, .NftPendingBalance = 0.01361134})
        _accountDetails.Add(New ViaBtcBBASubAccountDetails With {.NftId = 11, .NftWallet = "13MULuveo1BY3KH6q82J3DztZ4NESikKpC", .BtcWithdrawalWallet = "13MULuveo1BY3KH6q82J3DztZ4NESikKpC", .NftWithdrawalSetting = "0.01", .BtcWithdrawalSetting = "0.01", .LastWithdrawalDate = Now.AddDays(-2), .NftPendingBalance = 0.03154845
        })
        _accountDetails.Add(New ViaBtcBBASubAccountDetails With {.NftId = 12, .NftWallet = "1a4SE9nRbwjgoj5ifQHBkN5W46pwkRGyF", .BtcWithdrawalWallet = "1a4SE9nRbwjgoj5ifQHBkN5W46pwkRGyF", .NftWithdrawalSetting = "0.001", .BtcWithdrawalSetting = "0.01", .LastWithdrawalDate = Now, .NftPendingBalance = 0.0140668})
        _accountDetails.Add(New ViaBtcBBASubAccountDetails With {.NftId = 15, .NftWallet = "0x78D6c2363629e0fd8C9c53c32bD51669B54E15555"})

        DataGridView1.DataSource = GetResultsTable(_accountDetails)
        DataGridView1.AutoResizeColumns()
    End Sub

    Private Sub ButtonWalltesMissmatch_Click(sender As Object, e As EventArgs) Handles ButtonWalltesMissmatch.Click
        If _accountDetails Is Nothing OrElse Not _accountDetails.Any() Then Return

        DataGridView1.DataSource = GetResultsTable(_accountDetails.Where(Function(x) x.BtcWithdrawalWallet <> x.NftWallet).ToList())
        DataGridView1.AutoResizeColumns()
    End Sub

    Private Sub ButtonBalanceMoreThanSettings_Click(sender As Object, e As EventArgs) Handles ButtonBalanceMoreThanSettings.Click
        If _accountDetails Is Nothing OrElse Not _accountDetails.Any() Then Return

        DataGridView1.DataSource = GetResultsTable(_accountDetails.Where(Function(x) (x.NftPendingBalance Is Nothing AndAlso x.BtcWithdrawalSetting IsNot Nothing) OrElse
                                                                             (x.NftPendingBalance IsNot Nothing AndAlso Decimal.Parse(x.NftPendingBalance) > Decimal.Parse(x.BtcWithdrawalSetting) AndAlso (Now - x.LastWithdrawalDate).TotalHours > 48)
                                                                         ).ToList())
        DataGridView1.AutoResizeColumns()
    End Sub

    Private Sub ButtonWithdrawSettingsMismatch_Click(sender As Object, e As EventArgs) Handles ButtonWithdrawSettingsMismatch.Click
        If _accountDetails Is Nothing OrElse Not _accountDetails.Any() Then Return

        DataGridView1.DataSource = GetResultsTable(_accountDetails.Where(Function(x) x.NftWithdrawalSetting <> x.BtcWithdrawalSetting).ToList())
        DataGridView1.AutoResizeColumns()
    End Sub

    Private Sub ButtonOriginalData_Click(sender As Object, e As EventArgs) Handles ButtonOriginalData.Click
        If _accountDetails Is Nothing OrElse Not _accountDetails.Any() Then Return

        DataGridView1.DataSource = GetResultsTable(_accountDetails)
        DataGridView1.AutoResizeColumns()
    End Sub

    Private Function GetResultsTable(accounts As List(Of ViaBtcBBASubAccountDetails)) As DataTable
        Dim table = New DataTable()
        table.Columns.Add("NftId")
        table.Columns.Add("ViaBtcId")
        table.Columns.Add("ViaBtcAccountName")
        table.Columns.Add("NftBalance")
        table.Columns.Add("NftWithdrawalSetting")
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
            dr("NftWithdrawalSetting") = account.NftWithdrawalSetting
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