Public Class Deposits
    Inherits PageBase

    Public availableFunds As String

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Page.IsPostBack = False Then
                hTabActive.Value = "DepositC"

                cboHistoryStatus.Items.Add(New ListItem("<any>", "0"))
                cboHistoryStatus.Items.Add(New ListItem("Waiting Signature", "1"))
                cboHistoryStatus.Items.Add(New ListItem("Signed", "2"))
                cboHistoryStatus.Items.Add(New ListItem("Completed", "3"))


            End If

            availableFunds = FormatCurrency(SessionBasket.AvailableFunds)
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try
    End Sub

End Class