Public Class Reserves
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder

            Dim errors As Boolean = False

            If Page.IsPostBack Then

                Dim DS As DataSet = DB.ExecuteDS(CN, "spGetReservePool", Nothing)
                DS.Relations.Add(New DataRelation("Wallet", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("reserveID")))

                Dim R As DataRow = DS.Tables(0).Rows(0)
                html.AppendLine("<div class='trans_results'><div Class='grid_regular borderRadius shadow-normal'>")

                html.AppendLine("<div class='trans_resultsHead'>")
                html.Append("<div class='trans_resLine left'><span><span class='muted'>USDC</span>
                                                <table><tr><td class='left'>Used</td><td>" & FormatCurrency(R("reserveUsedUSDC")) & "</td></tr>
                                                        <tr><td class='left'>Funded</td><td>" & FormatCurrency(R("reserveReplenishUSDC")) & "<td></tr></table></div>
                             <div class='trans_resLine left'><span><span class='muted'>ETH</span>
                                                <table><tr><td class='left'>Used</td><td>" & FormatCurrency(R("reserveUsedETH")) & "</td></tr>
                                                        <tr><td class='left'>Funded</td><td>" & FormatCurrency(R("reserveReplenishETH")) & "<td></tr></table></div>                            
                             <div class='trans_resLine left'><span><span class='muted'>USDT</span>
                                                <table><tr><td class='left'>Used</td><td>" & FormatCurrency(R("reserveUsedUSDT")) & "</td></tr>
                                                        <tr><td class='left'>Funded</td><td>" & FormatCurrency(R("reserveReplenishUSDT")) & "<td></tr></table></div>                            
                             <div class='trans_resLine left'><span><span class='muted'>BTC</span>
                                                <table><tr><td class='left'>Used</td><td>" & FormatCurrency(R("reserveUsedBTC")) & "</td></tr>
                                                        <tr><td class='left'>Funded</td><td>" & FormatCurrency(R("reserveReplenishBTC")) & "<td></tr></table></div>                            
                            </div>")


                html.Append("<table class='cell-valignMiddle'><tr><th>Reserve</th><th>Coin</th><th>Wallet</th><th class='text-right'>Amount</th></tr>")
                For Each R In DS.Tables(1).Rows
                    If cboAsset.SelectedValue <> "" AndAlso cboAsset.SelectedValue <> R("coinCode").ToString.Trim Then
                        Continue For
                    ElseIf txtBalance.Text <> "" AndAlso Val(txtBalance.Text) > Val(R("balance").ToString) Then
                        Continue For
                    End If

                    html.Append("<tr>
                        <td>" & R.GetParentRow("Wallet").Item("name").ToString & "</td>
                        <td>" & R("coinCode").ToString.Trim & "</td>
                        <td>" & R("Address").ToString & "</td>
                        <td class='text-right'><a href='javascript:void(0)' onclick=""sendFunds(" & R("id") & ",'" & R("coinCode").trim & "'," & Val(R("balance").ToString) & ")"">" & Val(R("balance").ToString) & "</a></td>
                        </tr>
                    ")
                Next
                html.Append("</table>
                    </div></div>")

                html.Append("<div style='display:none'>
                <select name='cboWallets' ID='cboWallets'>")

                For Each A In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                    If A.IsTransferAllowed AndAlso (A.Type = eAccountType.IncomeWallet OrElse A.Type = eAccountType.StorageWallet) AndAlso A.IsBB = False Then
                        html.Append("<option value='" & A.ID & "' data-coin='" & A.CoinCode & "'>" & A.Name & "</option>")
                    End If
                Next
                html.Append("</select>
                    </div>")

                phList.Controls.Clear()
                phList.Controls.Add(New LiteralControl(html.ToString))
            End If


        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

End Class