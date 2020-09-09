Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

Public Class Exchanges
    Inherits PageBase

    Public replenishMain As String
    Public replenishInter As String

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder

            Select Case Request.Params("action")
                Case "edit"
                    Response.Clear()
            End Select
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If


            Dim client As New GlobalStaffingCrypto.ExchangeService.TokensExchangeServiceClient



            Dim reader = New AppSettingsReader()
            Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = "ETH").Value
            Dim C = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = "ETH", .Decimals = Val(coin.Value2), .ContractAddress = ""}
            Dim EntryWallet = reader.GetValue("EthReplenishmentFromAddress", GetType(String))
            Dim temp As Decimal = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(EntryWallet, C)).GetAwaiter.GetResult())
            Dim ethAmount As Decimal = temp / CDec(Math.Pow(10, C.Decimals))
            Dim usdAmount As Decimal = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(C.CoinCode, "USD", ethAmount)).GetAwaiter.GetResult())
            replenishMain = "<a href='https://etherscan.io/address/" & EntryWallet & "' target='_blank'>" & Math.Round(ethAmount, 4) & "</a><span style='padding-left:20px;'>" & FormatCurrency(usdAmount) & "</span>"

            EntryWallet = reader.GetValue("IntermediateReplenishmentFromAddress", GetType(String))
            temp = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(EntryWallet, C)).GetAwaiter.GetResult())
            ethAmount = temp / CDec(Math.Pow(10, C.Decimals))
            usdAmount = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(C.CoinCode, "USD", ethAmount)).GetAwaiter.GetResult())
            replenishInter = "<a href='https://etherscan.io/address/" & EntryWallet & "' target='_blank'>" & Math.Round(temp / CDec(Math.Pow(10, C.Decimals)), 4) & "</a><span style='padding-left:20px;'>" & FormatCurrency(usdAmount) & "</span>"

            Dim errors As Boolean = False

            If Page.IsPostBack Then
                If hWithdrawWallet.Value <> "" AndAlso hWithdrawAssets.Value <> "" Then
                    Dim dict As New Dictionary(Of String, ExchangeService.WithdrawFundsItem)

                    For Each idPair As String In Split(hWithdrawAssets.Value.Replace("txt-", ""), ",")
                        Dim apiKey As String = Split(idPair, "~")(0)
                        Dim asset As String = Split(idPair, "~")(1)
                        Dim coins As Integer = Request.Form("txt-" & idPair)
                        If coins < 10 Then
                            Master.ShowError("Minimum amount to withdraw is $10")
                            errors = True
                            Exit For
                        End If

                        Dim reqItem As New ExchangeService.WithdrawFundsItem

                        If dict.ContainsKey(apiKey) = False Then
                            reqItem = New ExchangeService.WithdrawFundsItem With {.ApiKey = apiKey, .ToAddress = hWithdrawWallet.Value}
                            dict.Add(apiKey, reqItem)
                        Else
                            reqItem = dict(apiKey)
                        End If

                        Dim list As New List(Of ExchangeService.WithdrawFundsAsset)
                        If reqItem.Assets IsNot Nothing Then
                            list.AddRange(reqItem.Assets)
                        End If
                        list.Add(New ExchangeService.WithdrawFundsAsset With {.Asset = asset, .Amount = coins})

                        reqItem.Assets = list.ToArray
                    Next

                    hWithdrawWallet.Value = ""
                    hWithdrawAssets.Value = ""

                    If errors = False Then
                        Dim req As New ExchangeService.WithdrawFundsRequest
                        req.Items = dict.Values.ToArray
                        client.WithdrawFunds(req)
                        Master.ShowInfo("Withdraw was initiated")
                    End If
                End If
            Else
                Dim state = client.GetServiceState
                If state = ExchangeService.ServiceState.Started Then
                    lblStatus.Text = "<span style='color:green'>" & state.ToString & "</span>"
                Else
                    lblStatus.Text = "<span style='color:red'>" & state.ToString & "</span>"
                End If
            End If


            Dim req2 As New ExchangeService.ListBalancesRequest
            req2.IncludeCarousel = True
            req2.IncludeRegular = True
            Dim accounts As ExchangeService.BalanceAccountInfo() = client.ListBinanceBalancesV2(req2).Accounts
            For Each A As ExchangeService.BalanceAccountInfo In accounts
                If A.Balances IsNot Nothing AndAlso A.Balances.FirstOrDefault(Function(x) x.BalanceUSD > 0) IsNot Nothing _
                    AndAlso (cboAsset.SelectedValue = "" OrElse A.Balances.FirstOrDefault(Function(x) x.Asset = cboAsset.SelectedValue AndAlso x.BalanceUSD > 0) IsNot Nothing) _
                    AndAlso (Val(txtBalance.Text) = 0 OrElse A.Balances.FirstOrDefault(Function(x) x.BalanceUSD >= Val(txtBalance.Text)) IsNot Nothing) Then
                    html.Append(BuildBox(A))
                End If
            Next

            phList.Controls.Add(New LiteralControl(html.ToString))

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub lnkStatus_Click(sender As Object, e As EventArgs) Handles lnkStatus.Click
        Dim client As New ExchangeService.TokensExchangeServiceClient
        Dim state = client.GetServiceState

        If state = ExchangeService.ServiceState.Started Then
            client.SetServiceState(ExchangeService.ServiceState.Paused)
            lblStatus.Text = "<span style='color:red'>" & ExchangeService.ServiceState.Paused.ToString & "</span>"

            SessionBasket.SystemState = Customer.eActiveStatus.Locked
        Else
            client.SetServiceState(ExchangeService.ServiceState.Started)
            lblStatus.Text = "<span style='color:green'>" & ExchangeService.ServiceState.Started.ToString & "</span>"

            SessionBasket.SystemState = Customer.eActiveStatus.Active
        End If

    End Sub

    Private Function BuildBox(A As ExchangeService.BalanceAccountInfo) As String
        Dim html As New StringBuilder

        html.Append("<div class='form_regular exchange fl cb borderRadius shadow-normal'>" &
                    "<div class='exchangeBoxTitleBar'>" &
                   "    <span class='h5'><strong>Exchange:</strong> " & A.ApiKey & "</span>" &
                   "    <span><strong>Email:</strong> " & A.Email & "</span>" &
                   "</div>" &
                   "<div class='exchangeBoxContent'>" &
                   "<table class='exchTbl' style='width:100%'")
        html.Append("<tr><th>Currency</th><th>Amount</th><th class='text-right'>Withdraw</th></tr>")
        For Each B As ExchangeService.BalanceInfo In A.Balances.Where(Function(x) x.BalanceUSD > 0)
            Dim chkID As String = A.ApiKey & "~" & B.Asset
            html.Append("   <tr>")
            html.Append("     <td>" & B.Asset & "</td>")
            html.Append("     <td><span>" & B.Balance & "<span> (" & FormatCurrency(B.BalanceUSD) & ")</span></span></td>")
            html.Append(If(B.BalanceUSD < 10, "<td></td>", "<td style='text-align:right;'><div class='exchangeWithdrawControl'><input class='exWnum form-control' data-cur='" & B.Asset & "' type='number' placeholder='Amount' onchange='exchangeWithdraw(this)' onkeyup='exchangeWithdraw(this)' id='txt-" & chkID & "' name='txt-" & chkID & "'/></div> </td>"))
            '<input type='checkbox' class='exWChk' id='chkWithdraw' name='chkWithdraw' value='" & chkID & "'/>
            html.Append("   </tr>")
        Next
        html.Append("</table>")
        html.Append("</div>")
        html.Append("</div>")

        Return html.ToString
    End Function

End Class