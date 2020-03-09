Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports GlobalStaffingCrypto

Public Class Transfer
    Inherits PageBase

    Public screenMode As String
    Public securityType As String
    Public recentTitle As String
    Public allTitle As String
    Public selPrfileID As String = ""

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            'ajax logic
            Select Case Request.Params("action")
                Case "renderInvoice"
                    Response.Clear()
                    RenderInvoice()
                    Response.End()
                Case "renderLastInvoice"
                    Dim invoice As New Invoice
                    invoice.Load(CN, 0, Request.Params("profileID"))
                    Response.Clear()
                    Response.Write(invoice.RenderHTML(eInvoiceType.Private, Request.Params(FindKey("hReplenishAmount"))))
                    Response.End()
                Case "save"
                    Save()
                    Response.End()
                Case "initiate"
                    InitiatePayment()
                    Response.End()
                Case "initiateQuickPay"
                    InitiateQuickPay()
                    Response.End()
                Case "transferETA"
                    Response.Clear()
                    Response.Write(EstimateTotal(True))
                    Response.End()
                Case "prepareQuickpay"
                    Response.Clear()
                    Response.Write(BuildQuickPayPopup(Request.Params("id")))
                    Response.End()
                Case "estimateTotal"
                    Response.Clear()
                    Response.Write(EstimateTotal(False))
                    Response.End()
            End Select
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

            If Page.IsPostBack = False Then

                cboProfile.Items.Add(New ListItem("< choose one >", ""))

                Dim rows As DataRow() = Nothing
                If screenMode = "bill" Then
                    rows = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and isnull(withdrawExchangeID,0) in (0)", "name")
                ElseIf screenMode = "wire" Then
                    rows = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and isnull(withdrawExchangeID,0) in (5)", "name")
                ElseIf screenMode = "withdraw" Then
                    rows = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and isnull(withdrawExchangeID,0) not in (0,5)", "name")
                End If

                For Each R As DataRow In rows
                    Dim desc As String = Left(R("description").ToString, 25)
                    If desc = "" Then
                        desc = SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("type")).Value
                    End If

                    cboProfile.Items.Add(New ListItem(R("name"), R("id")))
                    If Request.Params("pid") <> "" AndAlso R("id").ToString = Request.Params("pid") Then
                        cboProfile.SelectedIndex = cboProfile.Items.Count - 1
                        cboProfile_SelectedIndexChanged(sender, e)
                    End If

                Next

                For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionTypes.Where(Function(x) SessionBasket.publicTransactionTypeIDs.Contains(x.Key)).ToList
                    cboType.Items.Add(New ListItem(type.Value, type.Key))
                Next
                cboType.SelectedIndex = 0

                For Each Coin As KeyValuePair(Of String, DataItem) In SessionBasket.CurrentVisitor.ActiveCustomer.Coins
                    cboFromCoin.Items.Add(New ListItem(Coin.Key, Coin.Key))
                    If Coin.Key = "USDC" Then
                        cboFromCoin.SelectedIndex = cboFromCoin.Items.Count - 1
                    End If
                Next

                maxTotalAmountLbl.Visible = False
                divInvoiceID.Visible = False

                ScreenControl()

                SessionBasket.PendingTransfer = Nothing
            End If

            If cboProfile.SelectedIndex > 0 Then
                selPrfileID = cboProfile.SelectedValue
                'profileDDCustomLabel.InnerHtml = cboProfile.SelectedItem.Text
            Else
                'profileDDCustomLabel.InnerHtml = "Choose a Payee"
            End If

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

    Private Sub ScreenControl()
        txtAmount.Enabled = True
        cboType.Enabled = cboProfile.SelectedValue <> ""
        cboFromCoin.Enabled = cboProfile.SelectedValue <> ""
        cboSpeed.Enabled = cboProfile.SelectedValue <> ""
    End Sub

    Private Function BuildQuickPayPopup(ID As Integer) As String
        Dim errors As String = ""
        Dim html As New StringBuilder

        Dim ProfileRow As DataRow = SessionBasket.Profiles.Select("id = " & ID)(0)
        Dim profile As DestinationProfile = New DestinationProfile(ProfileRow)

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If

        Dim name As String = profile.Name.ToString.Replace("[", "").Replace("(", "").Replace("'", "").Replace("-", "")
        Dim Initials As String = ""
        If name.Split(" ").Length > 1 Then
            Initials &= Left(Split(name, " ")(0), 1)
            Initials &= Left(Split(name, " ")(1), 1)
        Else
            Initials &= Left(Split(name, " ")(0), 1)
            Initials &= Split(name, " ")(0).Substring(1, 1)
        End If

        Dim desc As String = Left(ProfileRow("description").ToString, 25)
        If desc = "" Then
            desc = SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = ProfileRow("type")).Value
        End If

        Dim dd As String = ""
        For Each Coin As KeyValuePair(Of String, DataItem) In SessionBasket.CurrentVisitor.ActiveCustomer.Coins.Where(Function(x) x.Key = "USDC" OrElse x.Key = ProfileRow("toCoinCode"))
            dd &= "<a href='#' class='gs_cm_item' value='" & Coin.Key & "' onclick='estimateTotal()'>" & Coin.Key & "</a>"
        Next
        dd = "<div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboCurrency' data-open-pos='right middle' data-selectclose>
                <span>" & ProfileRow("toCoinCode") & "</span>
                <div class='gs_cmw animated fadeIn animated-fast'>
                    <span class='gs_cm_title'>Select an Asset</span>" & dd & "
                </div>
              </div>"

        html.Append("     
            <div id='gcCardInfo' class='gcCardInfo payeeBox' data-name='" & name & "'>
                <div>
                    <div class='payee_circle'>
                        <span>" & Initials & "</span>
                        <div></div>
                    </div>

                    <span Class='h3'>" & name & "</span>
                    <span class='h5'>
                        <span class='gcAvAmounts'><span>" & desc & "</span></span>
                    </span>
                    <table class='lpiWrp AlignCenter'>
                    <tr>
                        <td>Last Paid Date: <span class='lblLastPaidDate lpiamt'>" & If(ProfileRow("lastTransaction").ToString <> "", CDate(ProfileRow("lastTransaction")).ToShortDateString, "n/a") & "</span></td>
                        <td>Anonymous: <span class='lpiamt'>" & If(Common.ConvertBoolean(ProfileRow("useIntermediate")), "Yes", "No") & "</span></td>
                    </tr>
                    <tr>
                        <td>Last Paid Amount: <span class='lpiamt'>" & If(ProfileRow("lastTransaction").ToString <> "", FormatCurrency(ProfileRow("lastAmount")), "n/a") & "</span></td>
                    </tr>
                    </table>
                </div>
            </div>

            <div class='gc-popenter'>
                " & If(ProfileRow("destinationWallet").ToString = "", "<input type='text' id='txtToAddress' name='txtToAddress' placeholder='Destination Address' class='form-control fancy req' style='max-width:270px; width:100%; margin-bottom:15px; font-weight:400;'/>", "") & "
                <div class='mod_input_w_dd fancy'>
                    " & dd & "
                    <input type ='number' name='txtAmount' id='txtAmount' class='form-control req' placeholder='Enter amount' onkeyup='estimateTotal(this)'>
                </div>
            </div>

            <div Class='gc-additional'>
                <input type='hidden' name='cboCurrency' id='cboCurrency' value='" & ProfileRow("toCoinCode") & "'/>
                <input type='hidden' name='hProfileID' id='hProfileID' value='" & ID & "'/>
                <input type='hidden' name='hFee' id='hFee' value='0'/>
                <input type='hidden' id='hFeeReplenish' name='hFeeReplenish' value='0' />
                <input type='hidden' name='hTransactionAmount' id='hTransactionAmount' value='0'/>
            </div>

            <div class='dt w100 cb'>
                <span class='feeTerm'>*Processing fee will apply.</span>
                <span class='feeTermEst'></span>
            </div>
            
            <Button type='button' id='initiateTransferBtn' Class='btn AlignCenter btn-primary btn-glow big gcCardCreate' data-validateBefore='frmEditQP' data-2Fa='2fa' data-validate='frmEditQP' data-2Farun='initiateQuickPay(~token~)' onclick='show2fa(this, true);'>Pay</button>")
        '<Button type ='button' id='initiateTransferBtn' Class='btn AlignCenter btn-primary btn-glow big gcCardCreate' data-validateBefore='frmEditQP' data-2Fa='2fa' data-validate='frmEditQP' data-2Farun='initiateQuickPay(~token~)' onclick='show2fa(this);'>Pay</button>")


        Return "<form name='frmEditQP' id='frmEditQP'>" & html.ToString & "</form>"

    End Function

    Private Function EstimateTotal(IncludeETA As Boolean)
        Dim inputWallet As Account = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet
        Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = inputWallet.CoinCode).Value
        Dim inputCoin = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = inputWallet.CoinCode, .Decimals = Val(coin.Value2), .ContractAddress = coin.Value3}

        coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = Request.Params("cboCurrency")).Value
        Dim outputCoin = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = Request.Params("cboCurrency"), .Decimals = Val(coin.Value2), .ContractAddress = coin.Value3}

        Dim usdcAmount As Decimal
        If Request.Params("cboCurrency") = "USDC" Then
            usdcAmount = Request.Params("txtAmount")
        Else
            usdcAmount = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(Request.Params("cboCurrency"), "USDC", Request.Params("txtAmount"))).GetAwaiter.GetResult())
        End If

        Dim fees As Decimal = SessionBasket.GetTransferFee(
                                        SessionBasket.CurrentVisitor.ActiveCustomer,
                                        inputWallet,
                                        Nothing,
                                        Request.Params("hProfileID"),
                                        inputCoin,
                                        Request.Params("txtAmount"),
                                        outputCoin,
                                        outputCoin,
                                        usdcAmount,
                                        True)


        Dim output As New Dictionary(Of String, String)

        output.Add("amount", usdcAmount)
        output.Add("fees", fees)
        output.Add("total", usdcAmount + fees)

        If IncludeETA Then
            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim res As String = client.GetEstimatedFinishDate(usdcAmount, 1)
            Dim dt As DateTime
            If DateTime.TryParse(res, dt) Then
                Dim span As New TimeSpan(dt.Ticks)
                span = span.Subtract(New TimeSpan(Now.Ticks))

                Response.Clear()
                If span.TotalDays >= 1 Then
                    output.Add("eta", Math.Floor(span.TotalDays) & " days " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " hours")
                ElseIf span.TotalHours >= 1 Then
                    output.Add("eta", Math.Floor(span.TotalHours) & " hours " & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " minutes")
                Else
                    output.Add("eta", Math.Floor(span.TotalMinutes) & " minutes")
                End If
            Else
                output.Add("eta", "NOT VALID")
            End If
        Else
            output.Add("eta", "")
        End If

        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Return js.Serialize(output)
    End Function

    Private Sub RenderInvoice()
        Dim T As NewTransfer = SessionBasket.PendingTransfer
        If T Is Nothing Then
            T = New NewTransfer(True)
        End If

        Dim InvoiceRaw As String = SessionBasket.InvoiceHTML(0)
        Dim ItemRaw As String = SessionBasket.InvoiceHTML(1)

        Dim output As String = ""

        Dim pRow As DataRow = Nothing
        If Request.Params("id") <> "" Then
            Dim rows As DataRow() = Nothing
            rows = SessionBasket.Profiles.Select("id = " & Request.Params("id"))
            pRow = rows(0)
        End If


        Dim ct As Integer
        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice = False Then
            ct = 1
        ElseIf Common.ConvertBoolean(pRow.Item("useIntermediate")) AndAlso pRow("toCoinCode").ToString <> "BTC" AndAlso pRow("accountingCompanySale").ToString <> "" Then
            ct = 3
        Else
            ct = 2
        End If
        For invCount As Integer = 1 To ct
            Dim invoice As Invoice = Nothing
            Dim html As String = ""
            Dim invName As String = ""

            Select Case invCount
                Case eInvoiceType.Private
                    If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice = False Then
                        invName = "Invoice"
                    Else
                        invName = "Private Invoice"
                    End If
                    invoice = T.PrivateInvoice
                Case eInvoiceType.Public
                    invName = "Public Invoice"
                    invoice = T.PublicInvoice
                Case eInvoiceType.Sale
                    invName = "Sale Invoice"
                    invoice = T.SaleInvoice
                Case eInvoiceType.Internal
                    invName = "Internal Invoice"
                    invoice = T.InternalInvoice
                    If SessionBasket.CurrentVisitor.ActiveCustomer.Permission.AllowInternalInvoices = False Then
                        Continue For
                    End If
            End Select
            invoice.ExchangeFee = 0 'Val(hExchangeFee.Value)
            invoice.NetworkFee = 0 'Val(hNetworkFee.Value)

            output &= invoice.RenderHTML(invCount, Request.Params(FindKey("hReplenishAmount")))
        Next

        Response.Clear()
        Response.Write(output)
    End Sub

    Private Function Save() As Boolean
        Dim T As New NewTransfer(True)
        Dim errors As New List(Of DataItem)
        T.DestinationWallet = Request.Params(FindKey("hWalletAddress")) 'Profile("destinationWallet").ToString

        T.ProfileID = Val(Request.Params(FindKey("cboProfile")))
        T.FromCoinCode = Request.Params(FindKey("cboFromCoin"))
        T.TypeID = Val(Request.Params(FindKey("cboType")))
        T.Amount = Val(Request.Params(FindKey("txtAmount")))
        T.Speed = Val(Request.Params(FindKey("cboSpeed")))
        T.FrequencyID = Request.Params(FindKey("cboFrequency"))
        T.InvoiceNumber = Request.Params(FindKey("txtInvoce"))
        DateTime.TryParse(Request.Params(FindKey("txtDate")), T.InvoceDate)
        DateTime.TryParse(Request.Params(FindKey("cboPayDate")) & " " & Request.Params(FindKey("cboPayTime")), T.ExecuteDate)
        T.PO = Request.Params(FindKey("txtReference"))
        T.ReplenishAmount = Val(Request.Params(FindKey("hReplenishAmount")))
        T.WithdrawInvoiceID = Request.Params(Request.Params(FindKey("txtBankInvoiceID")))


        If T.ProfileID <= 0 Then
            errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = "Profile Is required Is required"})
        Else
            Dim Profile As DataRow = SessionBasket.Profiles.Select("id = " & T.ProfileID)(0)
            'If Profile("type") <> 1 AndAlso SessionBasket.Visitor.ActiveCustomer.ExchangeApiKey = "" AndAlso Common.ConvertBoolean(Profile("useIntermediate")) = False Then
            '    errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = "Exchange API key Is required or special transfer must be activated"})
            'End If

            If T.DestinationWallet <> "123" AndAlso Profile("type") <> 4 AndAlso Common.isValidCoinAddress(Profile("toCoinCode"), T.DestinationWallet) = False Then
                errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Destination Wallet is not valid"})
            End If

            If errors.Count = 0 Then
                PopulateInvoice(1, T)
                If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                    PopulateInvoice(2, T)
                    PopulateInvoice(3, T)
                End If

                SessionBasket.PendingTransfer = T

                If T.TypeID = 0 Then errors.Add(New DataItem With {.ID = FindKey("cboType"), .Value = "Transfer Type Is required"})
                If T.ProfileID = 0 Then errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = "Profile Type Is required"})
                If T.PrivateInvoice.TotalNoFees = 0 Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice1.1"), .Value = "Private Invoice Is required"})
            End If

            If errors.Count = 0 Then
                If T.Amount = 0 Then
                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount Is required"})
                ElseIf T.Amount < 11 Then
                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount must be equal Or greater than 10"})
                End If
            End If
            If errors.Count = 0 Then
                If T.PrivateInvoice.Total >= SessionBasket.AvailableFunds Then errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Not enough funds"})
                If T.Amount <> T.PrivateInvoice.Total Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice1.1"), .Value = $"Private Invoice Amount ({T.PrivateInvoice.Total}) should equal Transfer Amount ({T.Amount})"})
            End If
            If errors.Count = 0 AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                If T.PublicInvoice.Items.Count > 0 AndAlso T.PublicInvoice.Total <> T.PrivateInvoice.Total Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice2.1"), .Value = "Public Invoice total must equal Private Invoice total"})
                If T.SaleInvoice.Items.Count > 0 AndAlso T.SaleInvoice.Total <> T.PrivateInvoice.Total Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice3.1"), .Value = "Sale Invoice total must equal Private Invoice total"})
            End If
            If errors.Count = 0 Then

                If Val(Profile("fiatLimit7day").ToString) > 0 OrElse Val(Profile("fiatLimit30day").ToString) > 0 Then

                    Dim DT As DataTable = DB.ExecuteDT(CN, "spGetProfileSpent", New SqlParameter() {New SqlParameter("@profileID", T.ProfileID)})
                    If Val(Profile("fiatLimit7day").ToString) > 0 AndAlso Val(Profile("fiatLimit7day").ToString) < DT.Rows(0).Item("7Day") + T.Amount Then
                        errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount exceeds allowed limit For 7 days"})
                    ElseIf Val(Profile("fiatLimit30day").ToString) AndAlso Val(Profile("fiatLimit30day").ToString) < DT.Rows(0).Item("30Day") + T.Amount Then
                        errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount exceeds allowed limit For 30 days"})
                    End If
                End If

                If errors.Count = 0 Then
                    If Val(Profile("type").ToString) = 4 Then 'binance / bitpay
                        If T.DestinationWallet.StartsWith("card:") Then
                            Dim Card As BitPayCard = SessionBasket.BitPayGiftCards.FirstOrDefault(Function(x) x.name = T.DestinationWallet.Replace("card:", ""))
                            If Card.type = "fixed" Then
                                If Card.amount.FirstOrDefault(Function(x) x = T.PrivateInvoice.TotalNoFees()) = 0 Then
                                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount must be one of the following: $" & Join(Card.amount.Select(Function(x) x.ToString).ToArray, ", ")})
                                End If
                            Else
                                If T.PrivateInvoice.TotalNoFees() < Card.minAmount OrElse T.PrivateInvoice.TotalNoFees() > Card.maxAmount Then
                                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount must be between $" & Card.minAmount & " and $" & Card.maxAmount})
                                End If
                            End If
                        ElseIf T.PrivateInvoice.TotalNoFees < 25 Then
                            errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount must be equal Or greater than 25"})
                        End If
                    End If
                End If
                'If errors.Count = 0 Then
                '    If Common.ConvertBoolean(Profile("useIntermediate")) = True AndAlso T.Amount > 11000 AndAlso Profile("type") <> 1 Then
                '        errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount exceeds $11,000 for selected Profile"})
                '    End If
                'End If
                If errors.Count = 0 Then
                    If Profile("accountingCompanySale").ToString = "" AndAlso T.SaleInvoice.Items.Count > 0 Then
                        errors.Add(New DataItem With {.ID = FindKey("txtItemPrice3.1"), .Value = "Profile Is Not linked to Quickbooks. Sales Receipt cannot be synced"})
                    ElseIf Profile("accountingCompanySale").ToString <> "" AndAlso T.SaleInvoice.Items.Count = 0 Then
                        errors.Add(New DataItem With {.ID = FindKey("txtItemPrice3.1"), .Value = "Sales Receipt is required"})
                    End If
                End If
                If errors.Count = 0 AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.IsAgreementNeeded AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements Then
                    Dim rows As DataRow() = SessionBasket.Addresses.Select("id=" & Val(Profile("addressID").ToString))
                    If rows(0)("triggerID").ToString = "" Then
                        errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = "Agreement URL Is missing"})
                    End If
                End If
                If errors.Count = 0 Then
                    Dim ExchangeID As ExchangeService.Exchange = Common.ConvertInteger(Profile("withdrawExchangeID"))

                    If T.DestinationWallet.StartsWith("card:") = False _
                            AndAlso ExchangeID = ExchangeService.Exchange.None _
                            AndAlso Val(Profile("type").ToString) <> 4 _
                            AndAlso Val(Profile("type").ToString) <> 5 Then 'not bitpay and not withdrawal -  needs valid wallet

                        If Common.isValidCoinAddress(Profile("toCoinCode"), T.DestinationWallet) = False Then
                            errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = "Wallet Address Is invalid"})
                        End If
                    End If
                End If

                'sendwire EUR withdrawal for sasha
                'If Profile("withdrawApiKey").ToString = "AK-H3GXNQZ2-X79ZHVZ9-4PG6Z42P-YWXNMHTN" Then
                '    If T.Amount < 1500 Then
                '        errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "EUR Withdrawal requires at least $1500"})
                '    End If
                'End If
            End If
        End If



        If errors.Count = 0 Then
            Response.Clear()
            Return True
        Else
            Response.Clear()
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If
    End Function

    Private Sub PopulateInvoice(ID As Integer, T As NewTransfer)

        Dim Invoice As Invoice
        Select Case ID
            Case 1
                Try
                    Invoice = T.PrivateInvoice
                    Invoice.AddressID = SessionBasket.Profiles.Select("id = " & T.ProfileID)(0).Item("addressID")
                Catch ex As Exception
                    Throw New Exception("Private Receipient Address couldn't be retrieved", ex)
                End Try
            Case 2
                Try
                    Invoice = T.PublicInvoice
                    Invoice.AddressID = SessionBasket.Profiles.Select("id = " & T.ProfileID)(0).Item("publicAddressID")
                Catch ex As Exception
                    Throw New Exception("Public Receipient Address couldn't be retrieved", ex)
                End Try
            Case 3
                Invoice = T.SaleInvoice
            Case Else
                Exit Sub
        End Select

        Invoice.Memo = Request.Params(FindKey("txtMemo" & ID))
        Invoice.ExchangeFee = 0 ' Request.Params(FindKey("txtExchange" & ID))
        Invoice.NetworkFee = 0 'Request.Params(FindKey("txtNetword" & ID))
        Invoice.Discount = Request.Params(FindKey("txtDiscount" & ID))
        Invoice.Shipping = Request.Params(FindKey("txtShipping" & ID))
        Invoice.Tax = Request.Params(FindKey("txtTax" & ID))

        Invoice.Items.Clear()
        For i As Integer = 1 To Request.Params(FindKey("hrows" & ID))
            Dim newItem As New InvoiceItem
            newItem.Item = Request.Params(FindKey("txtItemName" & ID & "." & i))

            If newItem.Item = "" OrElse Request.Params(FindKey("txtItemPrice" & ID & "." & i)) = "" Then
                Continue For
            End If

            newItem.Price = Request.Params(FindKey("txtItemPrice" & ID & "." & i))
            newItem.Qty = Request.Params(FindKey("txtItemQty" & ID & "." & i))
            newItem.Description = Request.Params(FindKey("txtItemNote" & ID & "." & i))

            Invoice.Items.Add(newItem)
        Next
    End Sub


    Private Sub cboProfile_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboProfile.SelectedIndexChanged
        Try
            cboType.SelectedIndex = 0

            Dim rows As DataRow() = Nothing
            selPrfileID = cboProfile.SelectedValue
            If cboProfile.SelectedValue <> "" Then
                rows = SessionBasket.Profiles.Select("id = " & cboProfile.SelectedValue)
            End If
            If rows?.Count > 0 Then
                Dim pRow As DataRow = rows(0)
                Dim ExchangeID As ExchangeService.Exchange = Common.ConvertInteger(pRow("withdrawExchangeID"))
                lnkWalletAddress.HRef = ""

                If pRow("destinationWallet").ToString.StartsWith("card:") Then
                    divCoin.InnerHtml = pRow("destinationWallet").ToString
                    hWalletAddress.Value = pRow("destinationWallet").ToString
                ElseIf Val(pRow("type").ToString) = 5 OrElse ExchangeID > ExchangeService.Exchange.None Then 'wallet / withdrawal
                    divCoin.InnerHtml = "Withdraw - " & pRow("withdrawBankName").ToString
                    hWalletAddress.Value = "123"
                ElseIf Val(pRow("type").ToString) = 4 Then 'binance / bitpay
                    divCoin.InnerHtml = pRow("toCoinCode") & " - " & "BitPay Invoice"
                    hWalletAddress.Value = "123"
                ElseIf pRow("destinationWallet").ToString = "123" Then
                    divCoin.InnerHtml = pRow("toCoinCode") & " - " & "Dynamic Wallet"
                    hWalletAddress.Value = ""
                Else
                    divCoin.InnerHtml = pRow("toCoinCode") & " - " & Microsoft.VisualBasic.Right(pRow("destinationWallet").ToString, 4)
                    lnkWalletAddress.HRef = If(pRow("toCoinCode").ToString.ToLower = "btc", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & pRow("destinationWallet").ToString
                    hWalletAddress.Value = pRow("destinationWallet").ToString
                End If
                lnkWalletAddress.Visible = (lnkWalletAddress.HRef <> "")

                If pRow("toCoinCode") = "BTC" Then
                    hToPrice.Value = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("BTC", "USD", 1)).GetAwaiter.GetResult())
                    hToCoin.Value = "BTC"
                ElseIf pRow("toCoinCode") = "ETH" Then
                    hToPrice.Value = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("ETH", "USD", 1)).GetAwaiter.GetResult())
                    hToCoin.Value = "ETH"
                Else
                    hToPrice.Value = ""
                    hToCoin.Value = "USDC"
                End If

                'If pRow("withdrawExchangeID").ToString <> "" Then
                '    Dim bank As DataItem = Nothing
                '    Try
                '        bank = SessionBasket.ExchangeBankAccounts(ExchangeID, If(ExchangeID = ExchangeService.Exchange.SendWyreExternal, pRow("id"), pRow("withdrawapiKey").ToString), pRow("withdrawsecretKeyID").ToString, pRow("withdrawProxy").ToString)?.FirstOrDefault(Function(x) x.ID = pRow("withdrawBankID").ToString)
                '    Catch ex As Exception
                '        Master.ShowError(ex.Message)
                '    End Try
                '    If bank IsNot Nothing Then
                '        divCoin.InnerHtml &= " (Bank: " & bank.Value & ")"
                '    End If
                'End If

                For i As Integer = 0 To cboType.Items.Count - 1
                    If cboType.Items(i).Value = pRow("type").ToString Then
                        cboType.SelectedIndex = i
                        Exit For
                    End If
                Next

                'txtAmount.Text = 0

                If pRow("lastTransaction").ToString <> "" Then
                    lblLastPaidAmount.Text = FormatCurrency(pRow("lastAmount"))
                    lblLastPaidDate.Text = CDate(pRow("lastTransaction")).ToShortDateString
                Else
                    lblLastPaidAmount.Text = "n/a"
                    lblLastPaidDate.Text = "n/a"
                End If

                lblProfileType.Text = SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = pRow("type")).Value
                lblIntermediate.Text = If(Common.ConvertBoolean(pRow("useIntermediate")), "Yes", "No")

                cboSpeed_SelectedIndexChanged(sender, e)

                rows = SessionBasket.Addresses.Select("id=" & Val(pRow("publicAddressID").ToString))
                If rows.Count > 0 Then
                    Dim aR As DataRow = rows(0)
                    hProfilePublic.Value = aR.Item("name")
                    hReceipientPublic.Value = aR.Item("company").ToString & "~" & aR.Item("address1").ToString & "~" & aR.Item("city").ToString
                Else
                    hProfilePublic.Value = ""
                    hReceipientPublic.Value = ""
                End If
                rows = SessionBasket.Addresses.Select("id=" & Val(pRow("addressID").ToString))
                If rows.Count > 0 Then
                    Dim aR As DataRow = rows(0)
                    hProfilePrivate.Value = aR.Item("name")
                    hReceipientPrivate.Value = aR.Item("company").ToString & "~" & aR.Item("address1").ToString & "~" & aR.Item("city").ToString
                Else
                    hProfilePrivate.Value = ""
                    hReceipientPrivate.Value = ""
                End If

                hProfileSale.Value = pRow("name").ToString

                'If Common.ConvertBoolean(pRow("useIntermediate")) Then
                '    txtAmount.Attributes.Add("max", "11000")
                '    maxTotalAmountLbl.InnerHtml = "Maximum allowed total amount = <strong>$11,000</strong>"
                '    maxTotalAmountLbl.Visible = True
                'Else
                maxTotalAmountLbl.Visible = False
                'End If

                If Common.ConvertInteger(pRow("type")) = 4 Then 'bitpay
                    divInvoiceID.Visible = False 'True
                    cboFrequency.SelectedIndex = 0
                    cboFrequency.Enabled = False
                Else
                    cboFrequency.Enabled = True
                    divInvoiceID.Visible = False
                End If

                Dim selPayeeHTML As String = ""
                selPayeeHTML = "<div class='selPayee_name'>" & pRow("name").ToString & "</div>"
                Dim desc As String = Left(pRow("description").ToString, 25)
                If desc <> "" Then
                    selPayeeHTML &= "<div class='selPayee_desc'>" & desc & "</div>"
                Else
                    'selPayeeHTML &= "<div class='selPayee_desc'>Testing Testing Testing</div>"
                End If
                selectedPayee.InnerHtml = selPayeeHTML

            Else
                lblLastPaidAmount.Text = "n/a"
                lblLastPaidDate.Text = "n/a"
                lblProfileType.Text = "n/a"
                lblIntermediate.Text = "n/a"
                'txtAmount.Text = 0
            End If

            ScreenControl()
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub cboSpeed_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboSpeed.SelectedIndexChanged
        Try
            'Dim fees As Dictionary(Of String, Decimal) = SessionBasket.GetTransferFee(cboProfile.SelectedValue, cboSpeed.SelectedValue)
            hExchangeFee.Value = 0 'fees("ExchangeFee")
            hNetworkFee.Value = 0 'fees("NetworkFee")
            hMinFee.Value = 0 'fees("MinFee")
            hReplenishAmount.Value = 0 'fees("ReplenishAmount")

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Function InitiateQuickPay() As Boolean
        Dim errors As New List(Of DataItem)

        If SessionBasket.IsAuthenticated(Request, Response) = False Then
            Return False
        End If

        Dim profileRow As DataRow = SessionBasket.Profiles.Select("id = " & Request.Params("hProfileID"))(0)
        Dim Profile As DestinationProfile = New DestinationProfile(profileRow)
        Dim toAddress As String = ""
        Dim toCoinCode As String = Request.Params("cboCurrency")
        Dim amount As Decimal = Val(Request.Params("txtAmount"))

        If profileRow("destinationWallet").ToString = "" AndAlso Request.Params("txtToAddress") = "" Then
            errors.Add(New DataItem With {.ID = "txtToAddress", .Value = "Destination Wallet is required"})
        ElseIf Profile.toAddress <> "" Then
            toAddress = Profile.toAddress
        Else
            toAddress = Request.Params("txtToAddress")
            If toAddress <> "123" AndAlso Profile.Type <> eDestinationProfileType.BitPay AndAlso Common.isValidCoinAddress(toCoinCode, toAddress) = False Then
                errors.Add(New DataItem With {.ID = FindKey("txtToAddress"), .Value = "Destination Wallet is not valid"})
            End If
        End If

        Dim usdcAmount As Decimal = amount
        If toCoinCode <> "USDC" Then
            usdcAmount = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(toCoinCode, "USDC", amount)).GetAwaiter.GetResult())
        End If

        If usdcAmount = 0 Then
            errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount Is required"})
        ElseIf usdcAmount < 11 Then
            errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount must be equal Or greater than 10"})
        End If

        If errors.Count = 0 Then
            Dim scheduleID As Integer = 0
            Dim DT As DataTable
            Dim params As List(Of SqlParameter)

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@type", 5)) 'vendor
            params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
            params.Add(New SqlParameter("@fromWallet", SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address))
            params.Add(New SqlParameter("@toWallet", toAddress))
            params.Add(New SqlParameter("@fromCoinCode", SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.CoinCode))
            params.Add(New SqlParameter("@toCoinCode", profileRow("toCoinCode").ToString))
            If toCoinCode = "USDC" Then
                params.Add(New SqlParameter("@fromAmountFiat", amount))
            Else
                params.Add(New SqlParameter("@fromAmountFiat", usdcAmount))
                params.Add(New SqlParameter("@toAmount", amount))
                params.Add(New SqlParameter("@toAmountFixed", 1))
            End If
            params.Add(New SqlParameter("@fromAmount", 0)) 'TODO: coin conversion
            params.Add(New SqlParameter("@confirmStatus", 1))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@transactionSpeeed", 0))

            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim res As DateTime = client.GetEstimatedFinishDate(usdcAmount, Val(Request.Params("urgency") + 1))
            Dim span As New TimeSpan(res.Ticks)
            span = span.Subtract(New TimeSpan(Now.Ticks))
            If Common.ConvertBoolean(Profile.useIntermediate) Then
                span = span.Add(New TimeSpan(0, 30, 0))
            End If
            params.Add(New SqlParameter("@timeToComplete", span.Ticks))
            params.Add(New SqlParameter("@estimateFee", Val(Request.Params("hFee"))))


            DT = DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
            Dim transactionID As Integer = DT.Rows(0).Item("id")


            Dim PublicInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
            Dim PrivateInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
            Dim SalesInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}

            PrivateInvoice.AddressID = Profile.addressID
            PrivateInvoice.ExchangeFee = 0 'Request.Params("hExchangeFee")
            PrivateInvoice.NetworkFee = 0 'Request.Params("hNetworkFee")
            Dim newItem As New InvoiceItem
            newItem.Item = Profile.Name
            newItem.Price = usdcAmount
            newItem.Qty = 1
            newItem.Description = ""
            PrivateInvoice.Items.Add(newItem)


            PublicInvoice.AddressID = Profile.publicAddressID
            PublicInvoice.ExchangeFee = 0 'Request.Params("hExchangeFee")
            PublicInvoice.NetworkFee = 0 'Request.Params("hNetworkFee")
            newItem = New InvoiceItem
            newItem.Item = Profile.Name
            newItem.Price = usdcAmount
            newItem.Qty = 1
            newItem.Description = ""
            PublicInvoice.Items.Add(newItem)

            SalesInvoice.AddressID = Profile.publicAddressID
            SalesInvoice.ExchangeFee = 0 'Request.Params("hExchangeFee")
            SalesInvoice.NetworkFee = 0 'Request.Params("hNetworkFee")
            newItem = New InvoiceItem
            newItem.Item = Profile.Name
            newItem.Price = usdcAmount
            newItem.Qty = 1
            newItem.Description = ""
            SalesInvoice.Items.Add(newItem)


            PrivateInvoice.Save(CN, 1, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
            If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                PublicInvoice.Save(CN, 2, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
                SalesInvoice.Save(CN, 3, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
            End If

        End If

        If errors.Count = 0 Then
            SessionBasket.PendingTransfer = Nothing
            SessionBasket.ResetAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address, "USDC")

            profileRow("lastTransaction") = Now
            profileRow("fiatLimit7day") = Common.ConvertDecimal(profileRow("fiatLimit7day")) + usdcAmount
            profileRow("fiatLimit30day") = Common.ConvertDecimal(profileRow("fiatLimit30day")) + usdcAmount
            SessionBasket.Profiles = SessionBasket.Profiles

            Dim disclaimer As String = ""
            If Request.Params("cboCurrency") <> "USDC" Then
                disclaimer = "<br/><span class='muted smaller'>(estimated based on " & amount & " " & Request.Params("cboCurrency") & ")</span>"
            End If
            'Dim data As String = "[{""wallet"":""" & T.DestinationWallet & """,""walletname"":""" & Profile("name").ToString & """, ""walletdesc"":""" & Left(Profile("description").ToString, 25) & """, ""amount"":""" & FormatCurrency(T.Amount) & """}]"
            Dim out As New Confirmation With {.wallet = toAddress, .walletname = Profile.Name, .walletdesc = Left(profileRow("description").ToString, 25), .amount = FormatCurrency(usdcAmount) & disclaimer, .sourcewallet = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address, .blockchain = "https://etherscan.io/address/" & SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address}
            Dim js As New JavaScriptSerializer()
            Response.Clear()
            Response.Write(js.Serialize(out))
            'Response.Write(data)
            Return True
        Else
            Response.Clear()
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If
    End Function

    Private Function InitiatePayment() As Boolean
        Dim errors As New List(Of DataItem)
        Dim T As NewTransfer = SessionBasket.PendingTransfer
        Dim Profile As DataRow = Nothing

        If SessionBasket.IsAuthenticated(Request, Response) = False Then
            Return False
        End If

        If T Is Nothing Then
            errors.Add(New DataItem With {.ID = "", .Value = "Time expired.  Please try again"})
        End If

        If errors.Count = 0 Then
            Dim scheduleID As Integer = 0
            Dim DT As DataTable
            Dim params As List(Of SqlParameter)

            Profile = SessionBasket.Profiles.Select("id = " & T.ProfileID)(0)

            If T.FrequencyID > 0 Then
                'create schedule

                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", 0))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@destinationProfileID", T.ProfileID))
                params.Add(New SqlParameter("@startDate", Today))
                params.Add(New SqlParameter("@interval", T.FrequencyID))
                params.Add(New SqlParameter("@coinCode", T.FromCoinCode))
                params.Add(New SqlParameter("@amount", T.Amount))
                params.Add(New SqlParameter("@transactionSpeeed", T.Speed))

                DT = DB.ExecuteDT(CN, "spSaveSchedule", params.ToArray)
                scheduleID = DT.Rows(0).Item("id")
                SessionBasket.Schedules = Nothing
            End If

            If T.DestinationWallet = "123" Then
                T.DestinationWallet = ""
            End If

            Dim toCoinCode As String = Profile("toCoinCode").ToString

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@type", T.TypeID))
            If scheduleID > 0 Then params.Add(New SqlParameter("@scheduleID", scheduleID))
            params.Add(New SqlParameter("@destinationProfileID", T.ProfileID))
            params.Add(New SqlParameter("@fromWallet", SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address))
            params.Add(New SqlParameter("@toWallet", T.DestinationWallet))
            params.Add(New SqlParameter("@fromCoinCode", T.FromCoinCode))
            params.Add(New SqlParameter("@toCoinCode", toCoinCode))
            params.Add(New SqlParameter("@fromAmountFiat", T.Amount))
            params.Add(New SqlParameter("@fromAmount", 0)) 'TODO: coin conversion
            params.Add(New SqlParameter("@confirmStatus", 1))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@transactionSpeeed", T.Speed))
            params.Add(New SqlParameter("@estimateFee", Request.Params("hFee")))

            If T.ExecuteDate > Now Then params.Add(New SqlParameter("@createDate", T.ExecuteDate))
            If T.ReplenishAmount > 0 Then params.Add(New SqlParameter("@replenishAmountFiat", T.ReplenishAmount))
            If T.WithdrawInvoiceID <> "" Then params.Add(New SqlParameter("@withdrawInvoiceID", T.WithdrawInvoiceID))


            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim res As DateTime = client.GetEstimatedFinishDate(T.Amount, Val(Request.Params("urgency") + 1))
            Dim span As New TimeSpan(res.Ticks)
            span = span.Subtract(New TimeSpan(Now.Ticks))
            If Common.ConvertBoolean(Profile.Item("useIntermediate")) Then
                span = span.Add(New TimeSpan(0, 30, 0))
            End If
            params.Add(New SqlParameter("@timeToComplete", span.Ticks))


            DT = DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
            Dim transactionID As Integer = DT.Rows(0).Item("id")


            T.PrivateInvoice.Save(CN, 1, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
            If T.PublicInvoice.Items.Count > 0 Then T.PublicInvoice.Save(CN, 2, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
            If T.SaleInvoice.Items.Count > 0 Then T.SaleInvoice.Save(CN, 3, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)

        End If

        If errors.Count = 0 Then
            SessionBasket.PendingTransfer = Nothing
            SessionBasket.ResetAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address, "USDC")

            Profile("lastTransaction") = Now
            Profile("fiatLimit7day") = Common.ConvertDecimal(Profile("fiatLimit7day")) + T.Amount
            Profile("fiatLimit30day") = Common.ConvertDecimal(Profile("fiatLimit30day")) + T.Amount
            SessionBasket.Profiles = SessionBasket.Profiles

            'Dim data As String = "[{""wallet"":""" & T.DestinationWallet & """,""walletname"":""" & Profile("name").ToString & """, ""walletdesc"":""" & Left(Profile("description").ToString, 25) & """, ""amount"":""" & FormatCurrency(T.Amount) & """}]"
            Dim out As New Confirmation With {.wallet = T.DestinationWallet, .walletname = Profile("name").ToString, .walletdesc = Left(Profile("description").ToString, 25), .amount = FormatCurrency(T.Amount), .sourcewallet = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address, .blockchain = "https://etherscan.io/address/" & SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address}
            Dim js As New JavaScriptSerializer()
            Response.Clear()
            Response.Write(js.Serialize(out))
            'Response.Write(data)
            Return True
        Else
            Response.Clear()
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If
    End Function

    <Serializable>
    Private Class Confirmation
        Public Property sourcewallet As String
        Public Property wallet As String
        Public Property walletname As String
        Public Property walletdesc As String
        Public Property amount As String
        Public Property blockchain As String
    End Class

    Private Sub Transfer_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try

            'For Each R As DataRow In SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and name not like 'gift card%'")
            '    Dim desc As String = Left(R("description").ToString, 25)
            '    If desc = "" Then
            '        desc = SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("type")).Value
            '    End If

            '    cboProfile.Items.Add(New ListItem(R("name") & " (" & desc & ")", R("id")))
            '    If Request.Params("pid") <> "" AndAlso R("id").ToString = Request.Params("pid") Then
            '        cboProfile.SelectedIndex = cboProfile.Items.Count - 1
            '        cboProfile_SelectedIndexChanged(sender, e)
            '    End If
            'Next

            'recentVendors.Append("<div class='payee_toggleWrp'>" &
            '    "<div class='payee_srchBox animated animated-fast fadeIn'> <svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg> <input id='payeeSearch' placeholder='Search Payees' /> <a href='javascript:void(0)' onclick='payeeToggle(3)'><svg class='icon-cross-mark'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg></a> </div>" &
            '    "<div class='payee_toggle'>" &
            '    "<a href ='javascript:void(0)' id='payeeTogAll' class='active' onclick='payeeToggle(0)'>All</a><a id='payeeTogRec' href='javascript:void(0)' onclick='payeeToggle(1)'>Recent</a>" &
            '    "</div>" &
            '    "<a id='payeeTogSrch' class='payeeTogSrch' href='javascript:void(0)' onclick='payeeToggle(2)'><svg class='icon-search-find'><use xlink:href='/content/icons/icons.svg#icon-search-find'></use></svg></a>" &
            '    "</div>")

            'recentVendors.Append("<div class='gs_addcont'>")

            Try
                screenMode = Page.RouteData.Values("type").ToString.ToLower
            Catch
                screenMode = "bill"
            End Try

            securityType = SessionBasket.CurrentVisitor.User.SecurityType

            Dim payeesHTMLRecent As New StringBuilder
            Dim payeesHTMLAZ As New StringBuilder

            Dim rows As DataRow() = Nothing
            Dim recentCount As Integer = 0

            If screenMode = "bill" Then
                Me.Title = "Pay Bill"
                rows = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and isnull(withdrawExchangeID,0) in (0)", "lastTransaction desc,  name")
            ElseIf screenMode = "wire" Then
                Me.Title = "Send Wire Transfer"
                rows = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and isnull(withdrawExchangeID,0) in (5)", "lastTransaction desc,  name")
            ElseIf screenMode = "withdraw" Then
                Me.Title = "Withdraw To Bank"
                rows = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and isnull(withdrawExchangeID,0) not in (0,5)", "lastTransaction desc,  name")
            End If

            For Each R As DataRow In rows.Take(6)
                If rows.Count <= 6 OrElse R("lastTransaction").ToString <> "" Then
                    payeesHTMLRecent.Append(ProfileBox(R, True))
                    recentCount += 1
                End If
            Next

            If rows.Count > 6 Then
                Dim prevLetter As String = ""
                For Each R As DataRow In rows.OrderBy(Function(x) x.Item("name").ToString)
                    If prevLetter.ToLower <> Left(R("name").ToString, 1).ToLower Then
                        prevLetter = Left(R("name").ToString, 1).ToUpper
                        payeesHTMLAZ.Append("<span class='col col-12 payeeGroupL'>" & prevLetter & "</span>")
                    End If
                    payeesHTMLAZ.Append(ProfileBox(R, False))
                Next

                If screenMode = "bill" Then
                    recentTitle = "Recently Paid"
                    allTitle = "All Payees"
                ElseIf screenMode = "wire" Then
                    recentTitle = "Recent Wires"
                    allTitle = "All Wires"
                ElseIf screenMode = "withdraw" Then
                    recentTitle = "Recent Withdrawals"
                    allTitle = "All Withdrawals"
                End If
            ElseIf rows.Count > 0 Then
                If screenMode = "bill" Then
                    recentTitle = "All Payees"
                ElseIf screenMode = "wire" Then
                    recentTitle = "All Wires"
                ElseIf screenMode = "withdraw" Then
                    recentTitle = "All Withdrawals"
                End If
            End If

            If rows.Count < 1 Then
                payeeSearch.Visible = False
                divPayeesWrp.Visible = False
                divPayeesAZWrp.Visible = False
                payeeTlbr.Visible = False
                mis_payee.Visible = True
            Else
                divPayees.Controls.Add(New LiteralControl(payeesHTMLRecent.ToString))
                divPayeesAZ.Controls.Add(New LiteralControl(payeesHTMLAZ.ToString))
            End If

            selPrfileID = cboProfile.SelectedValue
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

    Private Function ProfileBox(R As DataRow, sort As Boolean) As String
        Dim payeesHTML As New StringBuilder

        'Dim recent As String = ""
        'If R("lastTransaction").ToString <> "" Then
        '    recent = "recent"
        'End If

        Dim colClass As String = "col col-12 col-sm-12 col-md-6 col-lg-4"
        If sort = False Then
            colClass = "col col-12"
        End If

        payeesHTML.Append("<div class='" & colClass & "'>")
        payeesHTML.Append("<div class='gcBox payeeBox' onclick='selectProfile(" & R("id") & ", event)' data-id='" & R("id") & "' data-name='" & R("name").replace("'", "") & "'>")
        payeesHTML.Append("<div class='gcBoxOptions'>")
        payeesHTML.Append("<a href='javascript:void(0)' onclick='quickPay(" & R("id") & ")' data-tooltip='Quick Pay' data-tfixed='false'><svg class='icon-bolt'><use xlink:href='/content/icons/icons.svg#icon-bolt'></use></svg></a>")
        payeesHTML.Append("<a href='javascript:void(0)' onclick='payeeEdit(" & R("id") & ")' data-tooltip='Edit' data-tfixed='false'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a>")
        payeesHTML.Append("</div>") 'end gcBoxOptions
        payeesHTML.Append("<div class='gcContent'>")

        Dim name As String = R("name").ToString.Replace("[", "").Replace("(", "").Replace("'", "").Replace("-", "")
        Dim desc As String = Left(R("description").ToString, 25)


        payeesHTML.Append("<div class='payee_circle'>")
        payeesHTML.Append("<span>")
        If name.Split(" ").Length > 1 Then
            payeesHTML.Append(Left(Split(name, " ")(0), 1))
            payeesHTML.Append(Left(Split(name, " ")(1), 1))
        Else
            payeesHTML.Append(Left(Split(name, " ")(0), 1))
            payeesHTML.Append(Split(name, " ")(0).Substring(1, 1))
        End If
        payeesHTML.Append("</span>")
        payeesHTML.Append("<div></div>")
        payeesHTML.Append("</div>") 'end payee_circle

        payeesHTML.Append("      <span class='gcname'>" & R("name") & "</span>")

        If desc = "" Then
            desc = SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("type")).Value
        End If
        payeesHTML.Append("      <span class='payee-desc'>" & desc & "</span>")
        If R("lastTransaction").ToString <> "" Then
            Dim label As String = ""
            Select Case screenMode
                Case "bill"
                    label = "Paid"
                Case "withdraw"
                    label = "Withdrew"
                Case "wire"
                    label = "Used"
            End Select
            payeesHTML.Append("      <span class='gcamount'>" & label & " " & FormatCurrency(R("lastAmount")) & "&nbsp;&nbsp;<i>" & Common.DateText(CDate(R("lastTransaction")), 0) & "</i></span>")
        ElseIf R("lastTransaction").ToString = "" AndAlso sort = False Then
            payeesHTML.Append("      <span class='gcamount'></span>")
        End If

        payeesHTML.Append("</div>") 'end gcContent
        payeesHTML.Append("</div>") 'end payeebox
        payeesHTML.Append("</div>") 'end col

        Return payeesHTML.ToString


    End Function
End Class
