Imports System.Data.SqlClient
Imports System.Web.Script.Serialization

Public Class GiftCards
    Inherits PageBase

    Public securityType As String

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Select Case Request.Params("action")
                Case "getCard"
                    Response.Clear()

                    Dim defaultProfile As String = "Gift Card " & Request.Params("hcard")
                    Dim profileExists As Boolean = SessionBasket.Profiles.Select("name='" & defaultProfile & "'").Count > 0

                    If SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements AndAlso profileExists Then
                        Throw New Exception("Please create profile for " & defaultProfile & " and try again")
                    Else
                        Response.Write(BuildCardBox(profileExists))
                    End If

                    Response.End()
                Case "getFees"
                    Response.Clear()
                    Dim js As New Script.Serialization.JavaScriptSerializer()
                    js.RecursionLimit = 500
                    Response.Write(EstimateTotal)
                    Response.End()
                Case "inititate"
                    Response.Clear()
                    CreateTransaction()
                    Response.End()
                Case "search"
                    Response.Clear()
                    If Request.Params("flag") = "3" Then
                        Response.Write(Manage())
                    Else
                        Response.Write(Search())
                    End If
                    Response.End()
                Case "markCard"
                    Response.Clear()
                    Dim params = New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", Request.Params("id")))
                    params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                    params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                    If Request.Params("flag") = 1 Then
                        params.Add(New SqlParameter("@archiveDate", Today))
                    Else
                        params.Add(New SqlParameter("@archiveDate", #1/1/2000#))
                    End If
                    Dim DT = DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
                    Response.Write(Search())
                    Response.End()

                Case "edit"
                    Response.Clear()
                    Response.Write(BuildEditPopupVendor)
                    Response.End()
                Case "save"
                    Response.Clear()

                    SaveProfile(Request.Params("id"), Request.Params("txtName"), Request.Params("txtDescription"), Request.Params("cboCoin"), Request.Params("txtLimit7"), Request.Params("txtLimit30"), Request.Params("chkIntermediate"))

                    Response.End()
            End Select
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

            securityType = SessionBasket.CurrentVisitor.User.SecurityType

            Dim html As New StringBuilder
            html.Append("<div class='row gCardsList'>")
            For Each Card As BitPayCard In SessionBasket.BitPayGiftCards
                Dim instructions As Boolean = Card.redeemUrl <> "" OrElse Card.redeemInstructions <> ""
                Dim description As Boolean = Card.description <> ""
                Dim terms As Boolean = Card.terms <> ""

                html.Append("<div class='col col-12 col-sm-12 col-md-6 col-lg-4'>")
                html.Append("<div class='gcBox' onclick='startCard(this,""" & Card.name & """)'>")
                'html.Append("<a href='http://" & Card.website & "' class='gclink' target='_blank'><img src='" & Card.icon & "' alt='" & Card.name & "'/>")
                html.Append("  <span class='gcContent'>")
                html.Append("       <img src='" & Card.icon & "' alt='" & Card.name & "'/>")
                html.Append("      <span class='gcname'>" & Card.name & "</span>")
                If Card.type = "fixed" Then
                    html.Append("  <span class='gcamount'><span>Available amounts: </span>" & Join(Card.amount.Select(Function(x) "$" & x).ToArray, ", ") & "</span>")
                Else
                    html.Append("  <span class='gcamount'><span>Available amount: </span>$" & Card.minAmount & " - $" & Card.maxAmount & "</span>")
                End If
                html.Append("</span>")
                'html.Append("</a>")
                html.Append("</div>") 'end gcBox
                'html.Append("<div class='gcInstructions' data-id=""spanC" & Card.name & """>")
                'html.Append("   <a href='javascript:void(0)' class='gc-info-close' onclick='gcInfoClose()'><svg class='icon-angle-down r90'><use xlink:href='/content/icons/icons.svg#icon-angle-down'></use></svg> Close</a>")
                'html.Append("   <a class='gcLnkToIss' target='_blank' href='http://" & Card.website & "'>" & Card.name & "</a>")
                'html.Append("   <div class='switch_tabs_component'>")
                'html.Append("       <div class='switch_tabs'>")
                'html.Append("           " & If(instructions, "<a class='switch_tab active' data-id='inst'>Instructions</a>", ""))
                'html.Append("           " & If(description, "<a class='switch_tab " & If(instructions = False, "active", "") & "' data-id='desc'>Description</a>", ""))
                'html.Append("           " & If(terms, "<a class='switch_tab " & If(instructions = False AndAlso description = False, "active", "") & "' data-id='term'>Terms</a>", ""))
                'html.Append("       </div>")
                'html.Append("       <div class='switch_tabs_content'>")
                'html.Append("           <div class='switch_tab_box " & If(instructions, "active", "") & "' id='inst'>" & If(Card.redeemUrl <> "", "Redeem at: " & Card.redeemUrl, Card.redeemInstructions) & "</div>")
                'html.Append("           <div class='switch_tab_box " & If(instructions = False AndAlso description, "active", "") & "' id='desc'>" & Card.description & "</div>")
                'html.Append("           <div class='switch_tab_box " & If(instructions = False AndAlso description = False AndAlso terms, "active", "") & "' id='term'>" & Card.terms & "</div>")
                'html.Append("       </div>")
                'html.Append("   </div>") 'end switch_tabs_component
                'html.Append("</div>")
                html.Append("</div>")

            Next
            html.Append("</div>") 'end row

            divCards.InnerHtml = html.ToString

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Function BuildCardBox(profileExists As Boolean)
        Dim html As New StringBuilder
        Dim card As BitPayCard = SessionBasket.BitPayGiftCards.FirstOrDefault(Function(x) x.name = Request.Params("hcard"))

        Dim profileSettings As String
        Dim amountBox As String
        Dim amounts As String
        If card.minAmount = 0 AndAlso card.maxAmount = 0 Then
            amounts = "<span class='gcAvAmounts'><span>Available amounts:</span>" & Join(card.amount.Select(Function(x) FormatCurrency(x)).ToArray, ", ") & "</span>"
            amountBox = "<select id='gcAmountDropdown' class='form-control' onchange='gcAmountDD()'>
                    <option value='0' disabled selected>Select Amount...</option>
                    " & Join(card.amount.Select(Function(x) "<option value='" & x & "'>" & FormatCurrency(x) & "</option>").ToArray, ", ") & "
                </select>
                <input type='hidden' id='txtAmount' name='txtAmount' value='' onchange='calculateTotal(this)'/>"
        Else
            amounts = "<span class='gcAvAmounts'><span>Available amount:</span>
                            From: " + FormatCurrency(card.minAmount) & " – " & FormatCurrency(card.maxAmount) & "
                       </span>"
            amountBox = "<input type='number' name='txtAmount' id='txtAmount' class='form-control req' placeholder='Enter amount' onchange='calculateTotal(this)' onkeyup='calculateTotal(this)' min='" & card.minAmount & "' max='" & card.maxAmount & "' />"
        End If

        If profileExists Then
            profileSettings = ""
        Else
            profileSettings = "<div Class='modCheckBox AlignCenter mt-3 small' style='display:table;'><input type='checkbox' id='chkIntermediate' name='chkIntermediate' value='1'/><label for='chkIntermediate'>Anonymous:</label></div>"
        End If

        Dim instructions As Boolean = card.redeemUrl <> "" OrElse card.redeemInstructions <> ""
        Dim description As Boolean = card.description <> ""
        Dim terms As Boolean = card.terms <> ""

        securityType = SessionBasket.CurrentVisitor.User.SecurityType

        html.Append("
            <form name='frmEdit' action='post'>
            <div class='cardCreateInfo'>
                <div class='cardInstructonsBox animated slideInLeft'>
                    <div class='gcInstructions' data-id=""spanC" & card.name & """>
                       <a href='javascript:void(0)' class='gc-info-close' onclick='gcInfoClose()'><svg class='icon-angle-down r90'><use xlink:href='/content/icons/icons.svg#icon-angle-down'></use></svg> Close</a>
                       <a class='gcLnkToIss' target='_blank' href='http://" & card.website & "'>" & card.name & "</a>
                       <div class='switch_tabs_component'>
                           <div class='switch_tabs'>
                               " & If(instructions, "<a class='switch_tab active' data-id='inst'>Instructions</a>", "") & "
                               " & If(description, "<a class='switch_tab " & If(instructions = False, "active", "") & "' data-id='desc'>Description</a>", "") & "
                               " & If(terms, "<a class='switch_tab " & If(instructions = False AndAlso description = False, "active", "") & "' data-id='term'>Terms</a>", "") & "
                           </div>
                           <div class='switch_tabs_content'>
                               <div class='switch_tab_box " & If(instructions, "active", "") & "' id='inst'>" & If(card.redeemUrl <> "", "Redeem at: " & card.redeemUrl, card.redeemInstructions) & "</div>
                               <div class='switch_tab_box " & If(instructions = False AndAlso description, "active", "") & "' id='desc'>" & card.description & "</div>
                               <div class='switch_tab_box " & If(instructions = False AndAlso description = False AndAlso terms, "active", "") & "' id='term'>" & card.terms & "</div>
                           </div>
                       </div>
                    </div>
                </div>

                <div id='gcCardInfo' class='gcCardInfo'>
                    <img src='" + card.cardImage + "' /><div><span class='h3'>" + card.name + "</span><span class='h5'>" + amounts + "</span></div>
                    <a href='javascript:void(0)' onclick='gcPopupMoreInfo()' class='btn btn-xs black wire'>More Information</a><a href='https://www." + card.website + "' target='_blank' class='btn btn-xs black wire'>Website</a>
                </div>

                <div class='gc-popenter'>
                    " & amountBox & "
                " & profileSettings & "
                    <input type='hidden' id='hFee' name='hFee' />
                    <input type='hidden' id='hFeeReplenish' name='hFeeReplenish' value='0' />
                    <input type='hidden' id='hTransactionAmount' name='hTransactionAmount' value='' />
                </div>

                <div class='form-group row mb-1'>
                    <div id='divAmount' class='dt AlignCenter mb-3'>
                        <span class='transferFunds_lbl muted'>Estimated Total Amount</span>
                        <span class='transferFunds_estimate'>$0.00</span>
                    </div>
                </div>

                <button type='button' id='initiateTransferBtn' class='btn AlignCenter btn-primary btn-glow big gcCardCreate' data-validateBefore='cardCreateInfo' data-2Fa='" & securityType & "' data-2Farun='createCard(~token~)' onclick='show2fa(this, true);'>Create a Card</button>
            </div>
            </form>
        ")

        Return html.ToString
    End Function
    Private Function EstimateTotal() As String
        Dim inputWallet As Account = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet
        Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = inputWallet.CoinCode).Value
        Dim inputCoin = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = inputWallet.CoinCode, .Decimals = Val(coin.Value2), .ContractAddress = coin.Value3}

        coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = "USDC").Value
        Dim outputCoin = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = "USDC", .Decimals = Val(coin.Value2), .ContractAddress = coin.Value3}

        Dim usdcAmount As Decimal
        usdcAmount = Request.Params("txtAmount")

        Dim fees As Decimal = SessionBasket.GetTransferFee(
                                        SessionBasket.CurrentVisitor.ActiveCustomer,
                                        inputWallet,
                                        Nothing,
                                        GetProfile.Item("id"),
                                        inputCoin,
                                        Request.Params("txtAmount"),
                                        outputCoin,
                                        outputCoin,
                                        usdcAmount,
                                        True)


        Dim output As New Dictionary(Of String, Decimal)

        output.Add("amount", usdcAmount)
        output.Add("fees", fees)
        output.Add("total", usdcAmount + fees)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        Return js.Serialize(output)
    End Function

    Private Function GetProfile() As DataRow
        If Request.Params("hcard") = "" AndAlso Request.Params("cboProfile") = "" Then
            Throw New Exception("Card is not defined")
        End If

        Dim rows As DataRow()
        Dim defaultProfile As String = "Gift Card " & Request.Params("hcard")
        If Request.Params("cboProfile") <> "" Then
            rows = SessionBasket.Profiles.Select("id=" & Request.Params("cboProfile"))
        Else
            rows = SessionBasket.Profiles.Select("name='" & defaultProfile & "'")
        End If

        If rows.Count > 0 Then
            Return rows(0)
        Else
            Dim privateAddressID As Integer = 0
            Dim publicAddressID As Integer = 0
            Dim params As List(Of SqlParameter)
            Dim DT As DataTable
            Dim addressCreated As Boolean = False

            rows = SessionBasket.Addresses.Select("type=1 and name = 'Gift Card'")
            If rows.Count > 0 Then
                privateAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", "Gift Card"))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", "Gift Card"))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 1))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                privateAddressID = DT.Rows(0).Item("id")
                addressCreated = True
            End If

            rows = SessionBasket.Addresses.Select("type=2 and name = 'Gift Card'")
            If rows.Count > 0 Then
                publicAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", "Gift Card"))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", "Gift Card"))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 2))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                publicAddressID = DT.Rows(0).Item("id")
                addressCreated = True
            End If

            If addressCreated Then
                SessionBasket.Addresses = Nothing
            End If


            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@name", defaultProfile))
            params.Add(New SqlParameter("@description", ""))
            params.Add(New SqlParameter("@AddressID", privateAddressID))
            params.Add(New SqlParameter("@PublicAddressID", publicAddressID))
            params.Add(New SqlParameter("@Type", 4))
            params.Add(New SqlParameter("@destinationWallet", "card:" & Request.Params("hcard")))
            params.Add(New SqlParameter("@toCoinCode", "USDC"))
            If Request.Params("chkIntermediate") = "1" Then params.Add(New SqlParameter("@useIntermediate", 1))
            params.Add(New SqlParameter("@versionStamp", DBNull.Value))

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            ID = DT.Rows(0).Item("id")

            SessionBasket.Profiles = Nothing
            rows = SessionBasket.Profiles.Select("id=" & ID)
            Return rows(0)
        End If
    End Function

    Private Function CreateTransaction() As Boolean
        If SessionBasket.IsAuthenticated(Request, Response) = False Then
            Return False
        End If

        If Val(Request.Params("txtAmount")) <= 1 Then
            Throw New Exception("Amount is missing")
        End If

        Dim Profile As DataRow = GetProfile()

        Dim DT As DataTable
        Dim params As List(Of SqlParameter)

        Dim PublicInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
        Dim PrivateInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
        Dim SalesInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}

        PrivateInvoice.AddressID = Profile.Item("addressID")
        PrivateInvoice.ExchangeFee = Request.Params("hExchangeFee")
        PrivateInvoice.NetworkFee = Request.Params("hNetworkFee")
        Dim newItem As New InvoiceItem
        newItem.Item = Profile("name")
        newItem.Price = Request.Params("txtAmount")
        newItem.Qty = 1
        newItem.Description = ""
        PrivateInvoice.Items.Add(newItem)


        PublicInvoice.AddressID = Profile.Item("publicAddressID")
        PublicInvoice.ExchangeFee = Request.Params("hExchangeFee")
        PublicInvoice.NetworkFee = Request.Params("hNetworkFee")
        newItem = New InvoiceItem
        newItem.Item = Profile("name")
        newItem.Price = Request.Params("txtAmount")
        newItem.Qty = 1
        newItem.Description = ""
        PublicInvoice.Items.Add(newItem)


        SalesInvoice.AddressID = Profile.Item("publicAddressID")
        SalesInvoice.ExchangeFee = Request.Params("hExchangeFee")
        SalesInvoice.NetworkFee = Request.Params("hNetworkFee")
        newItem = New InvoiceItem
        If Request.Params("txtPublic") = "" Then
            newItem.Item = Profile("name")
        Else
            newItem.Item = Request.Params("txtPublic")
        End If
        newItem.Price = Request.Params("txtAmount")
        newItem.Qty = 1
        newItem.Description = ""
        SalesInvoice.Items.Add(newItem)


        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", 0))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@type", 5))
        params.Add(New SqlParameter("@destinationProfileID", Profile("id")))
        params.Add(New SqlParameter("@fromWallet", SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address))
        params.Add(New SqlParameter("@toWallet", Profile("destinationWallet").ToString))
        params.Add(New SqlParameter("@fromCoinCode", "USDC"))
        params.Add(New SqlParameter("@toCoinCode", Profile("toCoinCode").ToString))
        params.Add(New SqlParameter("@fromAmountFiat", Request.Params("txtAmount"))) 'TOTAL 
        params.Add(New SqlParameter("@fromAmount", 0))
        params.Add(New SqlParameter("@confirmStatus", 1))
        params.Add(New SqlParameter("@confirmDate", Now))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@transactionSpeeed", 0))

        'If T.ReplenishAmount > 0 Then params.Add(New SqlParameter("@replenishAmountFiat", T.ReplenishAmount))  'REPLENISHMENT


        Dim client As New ExchangeService.TokensExchangeServiceClient
        Dim res As DateTime = client.GetEstimatedFinishDate(Request.Params("txtAmount"), 1) 'TOTAL 
        Dim span As New TimeSpan(res.Ticks)
        span = span.Subtract(New TimeSpan(Now.Ticks))
        If Common.ConvertBoolean(Profile.Item("useIntermediate")) Then
            span = span.Add(New TimeSpan(0, 30, 0))
        End If
        params.Add(New SqlParameter("@timeToComplete", span.Ticks))
        params.Add(New SqlParameter("@estimateFee", Val(Request.Params("hFee"))))


        DT = DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
        Dim transactionID As Integer = DT.Rows(0).Item("id")


        PrivateInvoice.Save(CN, 1, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
            PublicInvoice.Save(CN, 2, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
            SalesInvoice.Save(CN, 3, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
        End If

        Return True
    End Function

    Private Function Manage() As String
        Dim DT As DataTable = SessionBasket.Profiles
        Dim rows As DataRow() = DT.Select("destinationWallet like 'card:%'", "active desc,  name")
        Dim html As New StringBuilder

        If rows.Count > 0 Then
            html.Append(
            "<div class='grid_regular borderRadius shadow-normal'>" &
            "    <Table id='profilesTable' Class=""cell-valignMiddle"">" &
            "        <thead>" &
            "            <th>Name</th>" &
            "            <th Class=""d-none d-sm-table-cell"">Description</th>" &
            "            <th Class=""text-center d-none d-lg-table-cell"">To Coin</th>" &
            "            <th>Limit</th>" &
            "            <th style='display:none'>Wallet</th>" &
            "            <th Class=""action""></th>" &
            "        </thead>" &
            "        <tbody>" &
            "</div>")

            For Each R As DataRow In DT.Select("destinationWallet like 'card:%'", "active desc,  name")
                html.Append(BuildProfileRow(R, True))
            Next

            html.Append(
            "        </tbody>" &
            "    </table>")
        Else
            html.Append("<div class='missingDataMessage mis_payee' id='noManageMsg'>
                            <img src='/Content/images/modules/missingGift@2x.png' width='104' alt='Missing Cards' />
                            <span class='messageTitle'>Create Your First Gift Card.</span>
                            <span class='messageText'>Click on ""Create a Card"" to create your first gift card.</span>
                            <a href='javascript:switchTabsClick(""new"")' class='btn btn-primary btn-lg round btn-glow AlignCenter'>Create a Card</a>
                        </div>")
        End If

        Return html.ToString
    End Function

    Private Function BuildProfileRow(R As DataRow, IncludeRow As Boolean) As String

        Dim limit As String
        If Val(R("fiatLimit7day").ToString) > 0 OrElse Val(R("fiatLimit30day").ToString) > 0 Then
            limit = "7day: " & FormatCurrency(Val(R("fiatLimit7day").ToString)) & "<br/>30day: " & FormatCurrency(Val(R("fiatLimit30day").ToString))
        Else
            limit = "no limit"
        End If

        Dim bank As String = CType(Val(R("withdrawExchangeID").ToString), ExchangeService.Exchange).ToString
        If bank <> "" Then
            bank &= "<br/>" & R("withdrawBankName").ToString
        End If
        Dim edithWidth As String = 600


        Return _
            If(IncludeRow, "<tr data-rowid=""" & R("id") & """ Class=""gridRow " & If(Common.ConvertBoolean(R("active")), "", "deactive") & """ onclick=""gridToggleRow(this)"">", "") &
            "                <td>" & R("name").ToString & "</td>" &
            "                <td class='d-none d-lg-table-cell'>" & R("destinationWallet").ToString & "</td>" &
            "                <td Class=""text-center d-none d-lg-table-cell"">" & R("toCoinCode").ToString & "</td>" &
            "                <td class='d-none d-lg-table-cell nowrap'>" & limit & "</td>" &
            "                <td style='display:none'>" & R("destinationWallet").ToString & "</td>" &
            If(Common.ConvertBoolean(R("locked")) = False,
            "                <td Class=""action wBtn"">" &
            "                   <div class='d-flex'>" &
            "<div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                <div class='gs_cmw animated fadeIn animated-fast'>
                    <span class='gs_cm_title'>ID: " & R("id") & "</span>
                    <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""gridEditRow(this, " & R("id") & ", 0, " & edithWidth & ")"" data-load=""profilesEditXtra()"">Edit</a>
                </div>" &
            "</div>" & 'end gsContextMenu
            "</div>" &
            "</td>", "<td></td>") &
            If(IncludeRow, "</tr>", "")

    End Function

    Private Function BuildEditPopupVendor() As String
        Dim secretKey As String = ""
        Dim DT As DataTable = SessionBasket.Profiles
        Dim R As DataRow = Nothing
        Dim newRow As Boolean = False
        If Request.Params("id") <> "-1" AndAlso Request.Params("id") <> "" Then
            R = DT.Select("id=" & Request.Params("id"))(0)
            secretKey = R("withdrawsecretKeyID").ToString
        ElseIf Val(Request.Params("clonefromid")) > 0 Then
            newRow = True
            R = DT.Select("id=" & Request.Params("clonefromid"))(0)
        End If
        If R Is Nothing Then
            R = DT.NewRow
            newRow = True
        End If
        Dim html As New StringBuilder

        Dim errors As String = ""


        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'><input type='text' id='txtName' name='txtName' class='form-control' value='" & R("name").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Description:</label><div class='col-sm-9'><input type='text' id='txtDescription' name='txtDescription' maxlength='255' class='form-control' value='" & R("description").ToString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>To Coin:</label><div class='col-sm-9'><select id='cboCoin' name='cboCoin' class='form-control' onchange='profilesEditXtra()'><option value=''>Select One</option>")
        For Each coin As KeyValuePair(Of String, DataItem) In SessionBasket.CurrentVisitor.ActiveCustomer.Coins
            html.Append("<option value='" & coin.Key & "' " & If(R("toCoinCode").ToString = coin.Key, " selected='selected' ", "") & ">" & coin.Key & "</Option>")
        Next
        html.Append("</select></div></div>")

        html.Append("<div class='form-group row rowSeparatorTitle'><span>Transfer Privacy</span></div>")
        html.Append("<div class='form-group row privacyTransfer'>")
        html.Append("   <div class='col-sm-12'>")
        html.Append("       <div class='dt tlf w100'>")
        html.Append("           <div class='dtc'> <div Class='modCheckBox'><input type='checkbox' id='chkIntermediate' name='chkIntermediate' value='1' " & If(Common.ConvertBoolean(R("useIntermediate")), " checked='checked' ", "") & "/><label for='chkIntermediate'>Anonymous:</label></div> </div>")
        html.Append("       </div>")
        html.Append("   </div>")
        html.Append("</div>")
        html.Append("<div class='form-group row rowSeparatorTitle'><span>Transfer Limits</span></div>")
        html.Append("<div class='form-group row'>")
        html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>7-day Limit:</label><div class='col-sm-6'><input type='text' id='txtLimit7' name='txtLimit7' class='form-control' value='" & Math.Floor(Val(R("fiatLimit7day").ToString) * 100) / 100 & "'/></div></div></div>")
        html.Append("   <div class='col-sm-6'><div class='row'><Label Class='col-sm-6 col-form-label'>30-day Limit:</label><div class='col-sm-6'><input type='text' id='txtLimit30' name='txtLimit30' class='form-control' value='" & Math.Floor(Val(R("fiatLimit30day").ToString) * 100) / 100 & "'/></div></div></div>")
        html.Append("</div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow


        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form><script>profilesEditXtra();</script>"

    End Function

    Private Function SaveProfile(Id As Integer, Name As String, Description As String, CoinCode As String, Limit7 As String, Limit30 As String, useIntermediate As String) As Boolean
        Dim errors As New List(Of DataItem)
        Dim newRow As Boolean = Id = -1

        If String.IsNullOrEmpty(Name) Then errors.Add(New DataItem With {.ID = "txtName", .Value = "Payee Name is required"})
        If String.IsNullOrEmpty(CoinCode) Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "To Coin is required"})

        If errors.Count = 0 Then
            Dim params As List(Of SqlParameter)
            Dim DT As DataTable


            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", Id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@name", Name))
            params.Add(New SqlParameter("@description", Description))
            params.Add(New SqlParameter("@toCoinCode", CoinCode))
            params.Add(New SqlParameter("@fiatLimit7day", Limit7))
            params.Add(New SqlParameter("@fiatLimit30day", Limit30))
            If useIntermediate = "1" Then
                params.Add(New SqlParameter("@useIntermediate", 1))
            Else
                params.Add(New SqlParameter("@useIntermediate", 0))
            End If

            DT = SessionBasket.Profiles
            Dim rows As DataRow() = DT.Select("id=" & Id)
            If rows.Count > 0 Then
                params.Add(New SqlParameter("@versionStamp", rows(0).Item("timeStamp")))
            Else
                params.Add(New SqlParameter("@versionStamp", DBNull.Value))
            End If

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            Id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Profiles = Nothing

            DT = SessionBasket.Profiles
            rows = DT.Select("id=" & Id)
            If rows.Count > 0 Then
                Response.Write(BuildProfileRow(rows(0), True))
            End If

            Return True
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If


    End Function


    Private Function Search() As String
        Dim html As New StringBuilder

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@fromDt", Today.AddMonths(-6)))
        params.Add(New SqlParameter("@toWallet", "card:"))
        params.Add(New SqlParameter("@type", "-1"))
        If Request.Params("flag") = 2 Then
            params.Add(New SqlParameter("@archived", 1))
        Else
            params.Add(New SqlParameter("@archived", 0))
        End If

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)

        html.Append("<div class='userGiftCards'>")

        If DT.Rows.Count = 0 Then
            html.Append("<div class='missingDataMessage mis_payee' id='noManageMsg'>
                            <img src='/Content/images/modules/missingGift@2x.png' width='104' alt='Missing Cards' />
                            <span class='messageTitle'>Create Your First Gift Card.</span>
                            <span class='messageText'>Click on ""Create a Card"" to create your first gift card.</span>
                            <a href='javascript:switchTabsClick(""new"")' class='btn btn-primary btn-lg round btn-glow AlignCenter'>Create a Card</a>
                        </div>")
        End If

        For Each R As DataRow In DT.Rows
            If Common.ConvertInteger(R("confirmStatus")) = 3 AndAlso CDate(R("createDate")).AddDays(14) < Today Then 'ignore old cancelled cards
                Continue For
            End If

            Dim status As String
            Dim markCard As String = "<div class='gsContextMenu p-a l-r' onclick='gsContextMenu(this,event)'><div class='gs_cmw animated fadeIn animated-fast'>"
            Dim card As BitPayCard = SessionBasket.BitPayGiftCards.FirstOrDefault(Function(x) x.name = R("toWallet").ToString.Replace("card:", ""))

            If card Is Nothing Then
                Continue For
            End If

            Dim cardStatus As String = "pending"

            markCard &= "<span class=""gs_cm_item"">Card ID: " & R("id") & "</span><hr>"
            Dim mrk As String = ""
            Dim archived As String = ""
            Dim createDate As String = "Created on: " & CDate(R("createDate")).ToShortDateString & ""

            Dim inputNeeded As Boolean = R("profileType") = 4 AndAlso Val(R("exchangePauseReason").ToString) <> 0 AndAlso R("withdrawInvoiceID").ToString = ""
            If CDate(R("createDate")) > Now Then
                status = "<span Class='usrGC_stat pending'>Scheduled</span>"
                mrk &= "<span class='gs_cm_ni'>Card is pending</span>"
                inputNeeded = True
            ElseIf (Common.ConvertInteger(R("confirmStatus")) = 4 OrElse Common.ConvertInteger(R("confirmStatus")) = 5) AndAlso R("exchangeState").ToString <> "" Then 'processing
                status = "<span class='usrGC_stat pending'>" & SessionBasket.ProcessingState(Val(R("exchangeState").ToString)) & "</span>"
                mrk &= "<span class='gs_cm_ni'>Card is pending</span>"
            Else
                status = "<span class='usrGC_stat pending'>" & SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = Common.ConvertInteger(R("confirmStatus"))).Value & "</span>"
                mrk &= "<span class='gs_cm_ni'>Card is pending</span>"
            End If

            If Common.ConvertInteger(R("confirmStatus")) <> 2 Then 'complete
                markCard &= mrk
            End If

            If Common.ConvertInteger(R("confirmStatus")) = 2 Then 'complete
                status = ""
                cardStatus = "confirmed"

                If R("profileType") = 4 Then 'wallet / bitpay
                    If R("exchangeData").ToString <> "" Then
                        If card.redeemUrl <> "" Then
                            status &= "<a href='" & card.redeemUrl & R("exchangeData").ToString & "' class='btn btn-success btn-sm round wire svg t-6' target='_blank'>Redeem <svg class='icon-angle-double-down r270'><use xlink:href='/content/icons/icons.svg#icon-angle-double-down'></use></svg></a>"
                        Else
                            If R("exchangeData").ToString.IndexOf("Pin:") > -1 Then
                                status &= "<div class='usrGC_code'><div class='d-flex'>"
                                status &= "<input class='form-control mr-0' value='" & R("exchangeData").ToString.Split(" Pin:")(0) & "' readonly />"
                                status &= "<a href='javascript:void(0)' class='btn btn-default' onclick='copyTextToClipboard(this,""" & R("exchangeData").ToString.Split(" Pin:")(0) & """)'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></a>"
                                status &= "<span class='usrGC_pin'>Pin: " & R("exchangeData").ToString.Split(" Pin:")(2) & "</span>"
                                status &= "</div><a href='javascript:void(0)' onclick='gcPopupMoreInfo(""spanC" & card.name & """)' class='usrGC_code_inst'>Redeem Instructions</a></div>"
                            Else
                                status &= "<div class='usrGC_code'><div class='d-flex'>"
                                status &= "<input class='form-control mr-0' value='" & R("exchangeData").ToString & "' readonly />"
                                status &= "<a href='javascript:void(0)' class='btn btn-default' onclick='copyTextToClipboard(this,""" & R("exchangeData").ToString & """)'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></a>"
                                status &= "</div><a href='javascript:void(0)' onclick='gcPopupMoreInfo(""spanC" & card.name & """)' class='usrGC_code_inst'>Redeem Instructions</a></div>"
                            End If
                        End If

                        If R("archiveDate").ToString <> "" Then
                            archived = "archived"
                            markCard &= "<a href = ""javascript:void(0)"" class=""gs_cm_item"" onclick='markCard(" & R("ID") & ",2, this)'><svg class='icon-checkmark-round text-success'><use xlink:href='/content/icons/icons.svg#icon-checkmark-round'></use></svg> Activate Card</a>"
                            createDate = "Redeemed on: " & CDate(R("archiveDate")).ToShortDateString & ""
                        Else
                            markCard &= "<a href = ""javascript:void(0)"" class=""gs_cm_item"" onclick='markCard(" & R("ID") & ",1, this)'><svg class='icon-cross-mark text-danger'><use xlink:href='/content/icons/icons.svg#icon-cross-mark'></use></svg> Mark Used</a>"
                        End If

                        markCard &= "<hr> <a href='javascript:void(0)' onclick='gcPopupMoreInfo(""spanC" & card.name & """)' class=""gs_cm_item"">More Information</a>"
                    Else
                        status = "<span class='usrGC_stat confirmed'>Complete</span>"
                    End If
                End If
            ElseIf Common.ConvertInteger(R("confirmStatus")) = 3 Then 'cancelled
                status = "<span class='usrGC_stat archived'>Cancelled</span>"
                archived = "archived"
            End If

            If R("lastError").ToString <> "" Then
                cardStatus = "error"
                status &= "<span class='usrGC_statError' data-tooltip='" & Left(R("lastError").ToString, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
            End If

            markCard &= "</div></div>" 'ends gsContextMenu

            If inputNeeded = False AndAlso Val(R("timeToComplete").ToString) > 0 Then
                Select Case Common.ConvertInteger(R("confirmStatus"))
                    Case 2, 3  'cancelled complete
                    Case Else
                        If Val(R("exchangeState").ToString) = GlobalStaffingCrypto.ExchangeTaskState.WithdrawalToBankCreated Then
                            Dim span As New TimeSpan(Now.Ticks)
                            span = span.Subtract(New TimeSpan(CDate(R("createDate")).Ticks))
                            If span.TotalDays >= 1 Then
                                status &= "<span class='usrGC_time'>Started:" & Math.Floor(span.TotalDays) & " days " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " hr ago</span>"
                            ElseIf span.TotalHours >= 1 Then
                                status &= "<span class='usrGC_time'>Started:" & Math.Floor(span.TotalHours) & " hr " & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " min ago</span>"
                            ElseIf span.TotalMinutes >= 0 Then
                                status &= "<span class='usrGC_time'>Started:" & Math.Floor(span.TotalMinutes) & " min</span>"
                            Else
                                status &= "<span class='usrGC_time'>Just started</span>"
                            End If
                        Else
                            Dim span As New TimeSpan(CLng(R("timeToComplete").ToString))
                            Dim d As DateTime = CDate(R("createDate")).Add(span)
                            span = d.Subtract(Now)
                            If span.TotalDays >= 1 Then
                                status &= "<span class='usrGC_time'>ETA: " & Math.Floor(span.TotalDays) & " days " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " hours</span>"
                            ElseIf span.TotalHours >= 1 Then
                                status &= "<span class='usrGC_time'>ETA: " & Math.Floor(span.TotalHours) & " hours " & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " minutes</span>"
                            ElseIf span.TotalMinutes >= 0 Then
                                status &= "<span class='usrGC_time'>ETA: " & Math.Floor(span.TotalMinutes) & " minutes</span>"
                            Else
                                status &= "<span class='usrGC_time'>ETA: EXPIRED</span>"
                            End If
                        End If
                End Select
            End If

            Dim ExchangeID As ExchangeService.Exchange = Common.ConvertInteger(R("withdrawExchangeID"))

            html.Append("<div class='usrGCBox " & cardStatus & " " & archived & "' data-id=""spanC" & card.name & """>")
            html.Append("   <div class='usrGCInnr'>")
            html.Append("       <img src='" & card.cardImage & "' />")
            html.Append("       <div class='usrGCContent'>")
            html.Append("           <div class='usrGCCol col1'>")
            html.Append("               <span class='muted smaller usrGC_date'>" & createDate & "</span><span class='usrGCName'>" & R("name").ToString & If(R("description").ToString <> "", "<span class='muted smaller'>" & R("description").ToString & "</span>", "") & "</span>")
            html.Append("           </div>")
            html.Append("           <div class='usrGCCol col2'>")
            html.Append("               <span class='usrGCAmount'>" & FormatCurrency(Val(R("subTotal").ToString)) & "</span>")
            html.Append("           </div>")
            html.Append("           <div class='usrGCCol col3'>")
            html.Append("               <div class='usrGCStatus'>" & status & "</div>")
            html.Append(markCard)
            html.Append("           </div>")
            html.Append("       </div>") 'end userGCContent
            html.Append("   </div>") 'end usrGCInnr
            html.Append("</div>") 'end usrGCBox
        Next

        html.Append("</div>") 'end userGiftCards

        'html.Append(
        '              "        </tbody>" &
        '              "    </table>")
        'html.Append("</div>") 'end grid_regular

        Return html.ToString
    End Function
End Class