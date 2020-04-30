Public Class Cashflow
    Inherits GlobalStaffing.PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Not Page.IsPostBack Then
                hTabActive.Value = "Earning"
                txtFromDate.Text = New DateTime(Today.Year, Today.Month, 1)
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

End Class