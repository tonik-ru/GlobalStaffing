Public Class Reserves
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder

            Dim errors As Boolean = False


            Dim accounts As ExchangeService.BalanceAccountInfo() = client.ListBinanceBalances.Accounts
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

End Class