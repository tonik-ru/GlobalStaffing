Public Class Transfer
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Page.IsPostBack = False Then
            cboSchedule.Items.Add(New ListItem("< none >", ""))
            For Each R As DataRow In SessionBasket.Schedules.Rows
                Dim name As String = SessionBasket.Profiles.Select("id = " & R("destinationProfileID"))(0).Item("name") & " - " & SessionBasket.Intervals.FirstOrDefault(Function(x) x.Key = R("interval")).Value
                cboSchedule.Items.Add(New ListItem(name, R("id")))
            Next

            cboProfile.Items.Add(New ListItem("< choose one >", ""))
            For Each R As DataRow In SessionBasket.Profiles.Rows
                cboProfile.Items.Add(New ListItem(R("name"), R("id")))
            Next

            cboCoin.Items.Add(New ListItem("< choose one >", ""))
            For Each type As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
                cboCoin.Items.Add(New ListItem(type.Value, type.Key))
            Next

            cboType.Items.Add(New ListItem("< choose one >", ""))
            For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionTypes.Where(Function(x) x.Key > 2).ToList
                cboType.Items.Add(New ListItem(type.Value, type.Key))
            Next

            ScreenControl()
        End If
    End Sub

    Private Sub ScreenControl()
        txtAmount.Enabled = (cboProfile.SelectedValue <> "" AndAlso cboSchedule.SelectedValue = "")
        txtWallet.Enabled = False
        cboCoin.Enabled = False
        cboType.Enabled = (cboProfile.SelectedValue <> "" AndAlso cboSchedule.SelectedValue = "")
    End Sub

    Private Sub cboProfile_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboProfile.SelectedIndexChanged
        cboSchedule.SelectedIndex = 0
        cboType.SelectedIndex = 0

        Dim rows As DataRow() = Nothing
        If cboProfile.SelectedValue <> "" Then
            rows = SessionBasket.Profiles.Select("id = " & cboProfile.SelectedValue)
        End If
        If rows?.Count > 0 Then
            Dim pRow As DataRow = rows(0)

            txtWallet.Text = pRow("destinationWallet").ToString

            For i As Integer = 0 To cboCoin.Items.Count - 1
                If cboCoin.Items(i).Value = pRow("toCoinCode") Then
                    cboCoin.SelectedIndex = i
                    Exit For
                End If
            Next

            txtAmount.Text = 0
        Else
            txtWallet.Text = ""
            cboCoin.SelectedIndex = 0
            txtAmount.Text = 0
        End If

        ScreenControl()
    End Sub

    Private Sub cboSchedule_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboSchedule.SelectedIndexChanged
        Dim rows As DataRow() = Nothing

        If cboSchedule.SelectedValue <> "" Then
            rows = SessionBasket.Schedules.Select("id = " & cboSchedule.SelectedValue)
        End If
        If rows?.Count > 0 Then
            Dim sRow As DataRow = rows(0)
            Dim pRow As DataRow = SessionBasket.Profiles.Select("id = " & sRow("destinationProfileID"))(0)

            For i As Integer = 0 To cboProfile.Items.Count - 1
                If cboProfile.Items(i).Value = sRow("destinationProfileID").ToString Then
                    cboProfile.SelectedIndex = i
                    Exit For
                End If
            Next

            txtWallet.Text = pRow("destinationWallet").ToString

            For i As Integer = 0 To cboCoin.Items.Count - 1
                If cboCoin.Items(i).Value = sRow("CoinCode") Then
                    cboCoin.SelectedIndex = i
                    Exit For
                End If
            Next

            txtAmount.Text = sRow("amount")

            For i As Integer = 0 To cboType.Items.Count - 1
                If cboType.Items(i).Value = sRow("type").ToString Then
                    cboType.SelectedIndex = i
                    Exit For
                End If
            Next

        Else
            cboProfile.SelectedIndex = 0
            txtWallet.Text = ""
            cboCoin.SelectedIndex = 0
            txtAmount.Text = 0
            cboType.SelectedIndex = 0

        End If

        ScreenControl()
    End Sub
End Class