Imports System.Data.SqlClient
Imports System.Web.Script.Serialization

Public Class Transfer
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            'ajax logic
            Select Case Request.Params("action")
                Case "renderInvoice"
                    RenderInvoice()
                    Exit Sub
                Case "save"
                    Save()
                    Exit Sub
                Case "2fa"
                    Authonticate()
                    Exit Sub
                Case "initiate"
                    Initiate()
                    Exit Sub
            End Select


            If Page.IsPostBack = False Then
                cboProfile.Items.Add(New ListItem("< choose one >", ""))
                For Each R As DataRow In SessionBasket.Profiles.Rows
                    cboProfile.Items.Add(New ListItem(R("name") & " (" & SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("type")).Value & ")", R("id")))
                Next

                cboType.Items.Add(New ListItem("< choose one >", ""))
                For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionTypes.Where(Function(x) x.Key >= SessionBasket.publicTransactionTypeID).ToList
                    cboType.Items.Add(New ListItem(type.Value, type.Key))
                Next

                For Each Coin As KeyValuePair(Of String, String) In SessionBasket.CurrentVisitor.Customer.Coins
                    cboFromCoin.Items.Add(New ListItem(Coin.Key, Coin.Key))
                Next
                cboFromCoin.SelectedIndex = 0

                ScreenControl()

                SessionBasket.PendingTransfer = Nothing
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try

    End Sub

    Private Sub Authonticate()
        Dim authenticator As New Google.Authenticator.TwoFactorAuthenticator
        Dim IsValid As Boolean = authenticator.ValidateTwoFactorPIN(SessionBasket.CurrentVisitor.Customer.User.TwoFactorKeyID, Request.Params("txtCode"))
        Response.Clear()
        If Not IsValid Then
            Response.StatusCode = 410
            Response.Write("Invalid Code")
        End If
        Response.End()
    End Sub

    Private Sub ScreenControl()
        txtAmount.Enabled = cboProfile.SelectedValue <> ""
        cboType.Enabled = cboProfile.SelectedValue <> ""
        cboFromCoin.Enabled = cboProfile.SelectedValue <> ""
        txtCoin.Enabled = False
    End Sub

    Private Sub RenderInvoice()
        Dim T As NewTransfer = SessionBasket.PendingTransfer
        If T Is Nothing Then
            T = New NewTransfer(True)
        End If

        Dim InvoiceRaw As String = SessionBasket.InvoiceHTML(0)
        Dim ItemRaw As String = SessionBasket.InvoiceHTML(1)

        Dim output As String = ""
        For invCount As Integer = 1 To 3
            Dim invoice As Invoice = Nothing
            Dim html As String = ""
            Dim invName As String = ""

            Select Case invCount
                Case 1
                    invName = "Private Invoice"
                    invoice = T.PrivateInvoice
                Case 2 : invName = "Public Invoice"
                    invoice = T.PublicInvoice
                Case 3 : invName = "Internal Invoice"
                    invoice = T.InternalInvoice
                    If SessionBasket.CurrentVisitor.Customer.User.AllowInternalInvoices = False Then
                        Continue For
                    End If
            End Select
            html = InvoiceRaw

            html = html.Replace("~id~", invCount)
            html = html.Replace("~invoiceName~", invName)
            html = html.Replace("~memo~", invoice.Memo)
            html = html.Replace("~subTotal~", FormatCurrency(invoice.SubTotal))
            html = html.Replace("~exchange~", Val(hExchangeFee.Value))
            html = html.Replace("~network~", Val(hNetworkFee.Value))
            html = html.Replace("~discount~", invoice.Discount)
            html = html.Replace("~shipping~", invoice.Shipping)
            html = html.Replace("~tax~", invoice.Tax)
            html = html.Replace("~total~", FormatCurrency(invoice.Total))
            html = html.Replace("~networkControl~", If(invCount = 1, " disabled ", ""))
            html = html.Replace("~exchangeControl~", If(invCount = 1, " disabled ", ""))

            Dim fields As String = ""
            For itemCount As Integer = 1 To invoice.Items.Count
                Dim item As InvoiceItem = invoice.Items(itemCount - 1)
                Dim field As String = ItemRaw
                field = field.Replace("~id~", invCount & "." & itemCount)
                field = field.Replace("~itemName~", item.Item)
                field = field.Replace("~itemPrice~", If(item.Price > 0, item.Price, ""))
                field = field.Replace("~itemQty~", If(item.Qty > 0, item.Qty, ""))
                field = field.Replace("~itemNote~", item.Description)
                field = field.Replace("~itemTotal~", FormatCurrency(item.Price * item.Qty))

                fields &= field
            Next

            output &= html.Replace("~fields~", fields)
        Next

        Response.Clear()
        Response.Write(output)
        Response.End()
    End Sub

    Private Function Save() As Boolean
        Dim T As New NewTransfer(True)
        Dim errors As New List(Of DataItem)

        T.ProfileID = Val(Request.Params(FindKey("cboProfile")))
        T.FromCoinCode = Request.Params(FindKey("cboFromCoin"))
        T.TypeID = Val(Request.Params(FindKey("cboType")))
        T.Amount = Val(Request.Params(FindKey("txtAmount")))
        T.FrequencyID = Request.Params(FindKey("cboFrequency"))
        T.InvoiceNumber = Request.Params(FindKey("txtInvoce"))
        DateTime.TryParse(Request.Params(FindKey("txtDate")), T.InvoceDate)
        T.PO = Request.Params(FindKey("txtReference"))

        PopulateInvoice(1, T.PrivateInvoice)
        PopulateInvoice(2, T.PublicInvoice)
        PopulateInvoice(3, T.InternalInvoice)

        SessionBasket.PendingTransfer = T

        If T.TypeID = 0 Then errors.Add(New DataItem With {.ID = FindKey("cboType"), .Value = "Transfer Type is required"})
        If T.ProfileID = 0 Then errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = "Profile Type is required"})
        If T.PrivateInvoice.TotalNoFees = 0 Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice1.1"), .Value = "Private Invoice is required"})

        If errors.Count = 0 Then
            If T.Amount = 0 Then errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount is required"})
            If T.PrivateInvoice.Total >= SessionBasket.AvailableFunds Then errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Not enough funds"})
            If T.Amount <> T.PrivateInvoice.Total Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice1.1"), .Value = "Private Invoice Amount should equal Transfer Amount"})
        End If
        If errors.Count = 0 Then
            If T.PublicInvoice.Items.Count > 0 AndAlso T.PublicInvoice.Total <> T.PrivateInvoice.Total Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice2.1"), .Value = "Public Invoice total must equal Private Invoice total"})
            If T.InternalInvoice.Items.Count > 0 AndAlso T.InternalInvoice.Total <> T.PrivateInvoice.Total Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice3.1"), .Value = "Internal Invoice total must equal Private Invoice total"})
        End If
        If errors.Count = 0 Then
            Dim Profile As DataRow = SessionBasket.Profiles.Select("id = " & T.ProfileID)(0)
            If Profile("fiatLimit7day").ToString <> "" OrElse Profile("fiatLimit30day").ToString <> "" Then

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetProfileSpent", New SqlParameter() {New SqlParameter("@profileID", T.ProfileID)})
                If Profile("fiatLimit7day").ToString <> "" AndAlso Val(Profile("fiatLimit7day").ToString) >= DT.Rows(0).Item("7day") + T.Amount Then
                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount exceeds allowed limit for 7 days"})
                ElseIf Profile("fiatLimit30day").ToString <> "" AndAlso Val(Profile("fiatLimit30day").ToString) >= DT.Rows(0).Item("30day") + T.Amount Then
                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount exceeds allowed limit for 30 days"})
                End If
            End If
        End If

        If errors.Count = 0 Then
            Response.Clear()
            Response.End()
            Return True
        Else
            Response.Clear()
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 410
            Response.End()
            Return False
        End If
    End Function

    Private Sub PopulateInvoice(ID As Integer, Invoice As Invoice)

        Invoice.Memo = Request.Params(FindKey("txtMemo" & ID))
        Invoice.ExchangeFee = Request.Params(FindKey("txtExchange" & ID))
        Invoice.NetworkFee = Request.Params(FindKey("txtNetword" & ID))
        Invoice.Discount = Request.Params(FindKey("txtDiscount" & ID))
        Invoice.Shipping = Request.Params(FindKey("txtShipping" & ID))
        Invoice.Tax = Request.Params(FindKey("txtTax" & ID))

        Invoice.Items.Clear()
        For i As Integer = 1 To Request.Params(FindKey("hrows" & ID))
            Dim newItem As New InvoiceItem
            newItem.Item = Request.Params(FindKey("txtItemName" & ID & "." & i))

            If newItem.Item = "" Then
                Continue For
            End If

            newItem.Price = Request.Params(FindKey("txtItemPrice" & ID & "." & i))
            newItem.Qty = Request.Params(FindKey("txtItemQty" & ID & "." & i))
            newItem.Description = Request.Params(FindKey("txtItemNote" & ID & "." & i))

            Invoice.Items.Add(newItem)
        Next
    End Sub

    Private Function FindKey(ID As String) As String
        Return Request.Params.AllKeys.FirstOrDefault(Function(x) x.ToLower.EndsWith(ID.ToLower))
    End Function
    Private Sub cboProfile_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboProfile.SelectedIndexChanged
        cboType.SelectedIndex = 0

        Dim rows As DataRow() = Nothing
        If cboProfile.SelectedValue <> "" Then
            rows = SessionBasket.Profiles.Select("id = " & cboProfile.SelectedValue)
        End If
        If rows?.Count > 0 Then
            Dim pRow As DataRow = rows(0)

            txtCoin.Text = pRow("toCoinCode") & " - " & Microsoft.VisualBasic.Right(pRow("destinationWallet").ToString, 4)

            For i As Integer = 0 To cboType.Items.Count - 1
                If cboType.Items(i).Value = pRow("type").ToString Then
                    cboType.SelectedIndex = i
                    Exit For
                End If
            Next

            txtAmount.Text = 0

            Dim Profile As DataRow = SessionBasket.Profiles.Select("id = " & cboProfile.SelectedValue)(0)

            Select Case Profile("type")
                Case 1 'wallet to wallet
                    hExchangeFee.Value = SessionBasket.CurrentVisitor.Customer.ExchangeFee
                    hNetworkFee.Value = 0.25
                Case Else
                    hExchangeFee.Value = SessionBasket.CurrentVisitor.Customer.ExchangeFee
                    hNetworkFee.Value = 0.25
            End Select
        Else
            txtAmount.Text = 0
        End If

        ScreenControl()
    End Sub

    Private Function Initiate()
        Dim errors As New List(Of DataItem)
        Dim T As NewTransfer = SessionBasket.PendingTransfer

        If T Is Nothing Then
            errors.Add(New DataItem With {.ID = "", .Value = "Time expired.  Please try again"})
        End If

        If errors.Count = 0 Then
            Dim scheduleID As Integer = 0
            Dim DT As DataTable
            Dim params As List(Of SqlParameter)

            If T.FrequencyID > 0 Then
                'create schedule

                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", ID))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.Customer.User.ID))
                params.Add(New SqlParameter("@destinationProfileID", T.ProfileID))
                params.Add(New SqlParameter("@startDate", Today))
                params.Add(New SqlParameter("@interval", T.FrequencyID))
                params.Add(New SqlParameter("@coinCode", T.FromCoinCode))
                params.Add(New SqlParameter("@amount", T.Amount))

                DT = DB.ExecuteDT(CN, "spSaveSchedule", params.ToArray)
                scheduleID = DT.Rows(0).Item("id")
                SessionBasket.Schedules = Nothing
            End If

            Dim Profile As DataRow = SessionBasket.Profiles.Select("id = " & T.ProfileID)(0)

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.Customer.ID))
            params.Add(New SqlParameter("@type", T.TypeID))
            If scheduleID > 0 Then params.Add(New SqlParameter("@scheduleID", scheduleID))
            params.Add(New SqlParameter("@destinationProfileID", T.ProfileID))
            params.Add(New SqlParameter("@fromWallet", SessionBasket.CurrentVisitor.Customer.EntryWallet))
            params.Add(New SqlParameter("@toWallet", Profile("destinationWallet").ToString))
            params.Add(New SqlParameter("@fromCoinCode", T.FromCoinCode))
            params.Add(New SqlParameter("@toCoinCode", Profile("toCoinCode").ToString))
            params.Add(New SqlParameter("@fromAmountFiat", T.Amount))
            params.Add(New SqlParameter("@fromAmount", 0)) 'TODO: coin conversion
            params.Add(New SqlParameter("@confirmStatus", 0))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.Customer.User.ID))

            DT = DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
            Dim transactionID As Integer = DT.Rows(0).Item("id")

            T.PrivateInvoice.Save(CN, transactionID)
            If T.PublicInvoice.Items.Count > 0 Then T.PublicInvoice.Save(CN, transactionID)
            If T.InternalInvoice.Items.Count > 0 Then T.InternalInvoice.Save(CN, transactionID)

        End If

        If errors.Count = 0 Then
            Response.Clear()
            Response.End()
            Return True
        Else
            Response.Clear()
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 410
            Response.End()
            Return False
        End If
    End Function

    'Private Sub butSaveTransfer_Click(sender As Object, e As EventArgs)
    '    Try
    '        Dim Profile As DataRow = SessionBasket.Profiles.Select("id = " & cboProfile.SelectedValue)(0)




    '        Master.ShowInfo("Save Successful")
    '    Catch ex As Exception
    '        Master.ShowSystemError(ex.ToString)
    '    End Try
    'End Sub
End Class