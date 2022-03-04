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
    Public kycID As Integer = 0
    Protected isBusiness As Boolean = False

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim U As User = SessionBasket.CurrentVisitor.User

            kycID = U.KYCid
            If kycID <> 0 Then
                isBusiness = SessionBasket.KYC(kycID)?.BusinessAccountType > 0
            End If

            If Page.IsPostBack = False Then
                cboFrequency.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Single Transfer"), 0))
                cboFrequency.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Daily"), 1))
                cboFrequency.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Weekly"), 2))
                cboFrequency.Items.Add(New ListItem(LabelMgr.GetText(LabelMgr.eType.Label, "Monthly"), 3))

                cboPayTime.Items(0).Text = LabelMgr.GetText(LabelMgr.eType.Label, "Anytime")
                cboPayTime.Items(1).Text = LabelMgr.GetText(LabelMgr.eType.Label, "Anytime")

                cboPayDate.Attributes.Add("placeholder", "Today")
                txtInvoice.Attributes.Add("placeholder", "Invoice Number")
                txtDate.Attributes.Add("placeholder", "Invoice Date")
                txtReference.Attributes.Add("placeholder", "Reference")
                txtBankInvoiceID.Attributes.Add("placeholder", "pInvoice")
                txtAmount.Attributes.Add("placeholder", "amount")

                cboProfile.Items.Add(New ListItem("< " & LabelMgr.GetText(LabelMgr.eType.Label, "Choose one") & " >", ""))

                Dim rowsRaw As DataRow() = Nothing
                Dim rows As List(Of DataRow) = Nothing
                If screenMode = "bill" Then
                    rowsRaw = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and isnull(withdrawExchangeID,0) in (0)", "name")
                ElseIf screenMode = "wire" Then
                    rowsRaw = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and isnull(withdrawExchangeID,0) in (3,5) and isnull(withdrawBankID,'') = ''", "name")
                ElseIf screenMode = "withdraw" Then
                    rowsRaw = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and ((isnull(withdrawExchangeID,0) in (1,2,3,4) and isnull(withdrawBankID,'') <> '') or isnull(withdrawExchangeID,0) in (7)) ", "name")
                End If

                If SessionBasket.CurrentVisitor.User.ProfileRestrictions.Count = 0 Then
                    rows = rowsRaw.ToList
                Else
                    Dim restrictions As List(Of Integer) = SessionBasket.CurrentVisitor.User.ProfileRestrictions
                    rows = rowsRaw.Where(Function(x) restrictions.Contains(x("id"))).ToList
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

                Dim customerCoin As CryptoCoin = SessionBasket.CurrentVisitor.ActiveCustomer.Coin
                For Each Coin As GlobalStaffingCrypto.CryptoCoin In SessionBasket.CurrentVisitor.ActiveCustomer.PublicCoins
                    cboFromCoin.Items.Add(New ListItem(Coin.CoinCode, Coin.CoinCode & "-" & Coin.Network))
                    If Coin Is customerCoin Then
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
    End Sub





    Private Sub cboProfile_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboProfile.SelectedIndexChanged
        Try
            cboType.SelectedIndex = 0

            Dim rows As DataRow() = Nothing
            selPrfileID = cboProfile.SelectedValue
            toID.Value = selPrfileID
            fromID.Value = 0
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
                    lnkWalletAddress.Target = "_blank"
                    hWalletAddress.Value = pRow("destinationWallet").ToString
                End If
                lnkWalletAddress.Visible = (lnkWalletAddress.HRef <> "")

                Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(pRow("toCoinCode"), pRow("preferredNetwork").ToString)
                If coin.isFiat Then
                    hToPrice.Value = ""
                Else
                    hToPrice.Value = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode.ToUpper, "USD", 1)).GetAwaiter.GetResult())
                End If
                hToCoin.Value = coin.CoinCode.ToUpper
                CoinTo.Value = coin.CoinCode.ToUpper & "-" & coin.Network
                CoinFrom.Value = coin.CoinCode.ToUpper
                CoinCurrency.Value = coin.CoinCode.ToUpper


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
                lblIntermediate.Text = If(Common.ConvertInteger(pRow("AnonymousType")) <> eAnonymousType.None, "Yes", "No")

                hExchangeFee.Value = 0
                hNetworkFee.Value = 0
                hMinFee.Value = 0
                hReplenishAmount.Value = 0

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
            '    "<div class='payee_srchBox animated animated-fast fadeIn'> <svg class='icon-search-find'><use xlink:href='/ui/public/content/icons/icons.svg#icon-search-find'></use></svg> <input id='payeeSearch' placeholder='Search Payees' /> <a href='javascript:void(0)' onclick='payeeToggle(3)'><svg class='icon-cross-mark'><use xlink:href='/ui/public/content/icons/icons.svg#icon-cross-mark'></use></svg></a> </div>" &
            '    "<div class='payee_toggle'>" &
            '    "<a href ='javascript:void(0)' id='payeeTogAll' class='active' onclick='payeeToggle(0)'>All</a><a id='payeeTogRec' href='javascript:void(0)' onclick='payeeToggle(1)'>Recent</a>" &
            '    "</div>" &
            '    "<a id='payeeTogSrch' class='payeeTogSrch' href='javascript:void(0)' onclick='payeeToggle(2)'><svg class='icon-search-find'><use xlink:href='/ui/public/content/icons/icons.svg#icon-search-find'></use></svg></a>" &
            '    "</div>")

            'recentVendors.Append("<div class='gs_addcont'>")

            If Page.RouteData.Values.TryGetValue("type", screenMode) Then
                screenMode = screenMode.ToLower().Trim()
            Else
                screenMode = "bill"
            End If

            divTransaction.Attributes("class") &= " " & screenMode.ToLower.Trim

            securityType = SessionBasket.CurrentVisitor.User.SecurityType

            Dim payeesHTMLRecent As New StringBuilder
            Dim payeesHTMLAZ As New StringBuilder

            Dim rowsRaw As DataRow() = Nothing
            Dim rows As List(Of DataRow) = Nothing
            Dim recentCount As Integer = 0

            If screenMode = "bill" Then
                Me.Title = "Pay Bill"
                rowsRaw = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and isnull(withdrawExchangeID,0) in (0)", "lastTransaction desc,  name")
            ElseIf screenMode = "wire" Then
                Me.Title = "Send Wire Transfer"
                rowsRaw = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and isnull(withdrawExchangeID,0) in (3,5) and isnull(withdrawBankID,'') = ''", "lastTransaction desc,  name")
            ElseIf screenMode = "withdraw" Then
                Me.Title = "Withdraw To Bank"
                rowsRaw = SessionBasket.Profiles.Select("active=1 and isnull(incomingTransfer,0)=0 and isnull(incomingWallet,'') = '' and isnull(destinationWallet,'') not like 'card:%' and isnull(destinationWallet,'') not like 'DebitCard:%' and ((isnull(withdrawExchangeID,0) in (1,2,3,4) and isnull(withdrawBankID,'') <> '') or isnull(withdrawExchangeID,0) in (7))", "lastTransaction desc,  name")
            End If

            If SessionBasket.CurrentVisitor.User.ProfileRestrictions.Count = 0 Then
                rows = rowsRaw.ToList
            Else
                Dim restrictions As List(Of Integer) = SessionBasket.CurrentVisitor.User.ProfileRestrictions
                rows = rowsRaw.Where(Function(x) restrictions.Contains(x("id"))).ToList
            End If


            For Each R As DataRow In rows.Take(6)
                Dim Profile As New DestinationProfile(R)
                If rows.Count <= 6 OrElse Profile.lastTransaction > DateTime.MinValue Then
                    payeesHTMLRecent.Append(ProfileBox(Profile, True))
                    recentCount += 1
                End If
            Next

            If rows.Count > 6 Then
                Dim prevLetter As String = ""
                For Each R As DataRow In rows.OrderBy(Function(x) If(x.Item("AddressName").ToString <> "", x.Item("AddressName").ToString, x.Item("name").ToString))
                    Dim Profile As New DestinationProfile(R)

                    If prevLetter.ToLower <> Left(Profile.AddressName, 1).ToLower Then
                        prevLetter = Left(Profile.AddressName, 1).ToUpper
                        payeesHTMLAZ.Append("<span class='col col-12 payeeGroupL'>" & prevLetter & "</span>")
                    End If
                    payeesHTMLAZ.Append(ProfileBox(Profile, False))
                Next

                If screenMode = "bill" Then
                    recentTitle = LabelMgr.GetText(LabelMgr.eType.Label, "Recently Paid")
                    allTitle = LabelMgr.GetText(LabelMgr.eType.Label, "All Payees")
                ElseIf screenMode = "wire" Then
                    recentTitle = LabelMgr.GetText(LabelMgr.eType.Label, "Recent Wires")
                    allTitle = LabelMgr.GetText(LabelMgr.eType.Label, "All Wires")
                ElseIf screenMode = "withdraw" Then
                    recentTitle = LabelMgr.GetText(LabelMgr.eType.Label, "Recent Withdrawals")
                    allTitle = LabelMgr.GetText(LabelMgr.eType.Label, "All Withdrawals")
                End If
            ElseIf rows.Count > 0 Then
                If screenMode = "bill" Then
                    recentTitle = LabelMgr.GetText(LabelMgr.eType.Label, "All Payees")
                ElseIf screenMode = "wire" Then
                    recentTitle = LabelMgr.GetText(LabelMgr.eType.Label, "All Wires")
                ElseIf screenMode = "withdraw" Then
                    recentTitle = LabelMgr.GetText(LabelMgr.eType.Label, "All Withdrawals")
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

    Private Function ProfileBox(Profile As DestinationProfile, sort As Boolean) As String
        Dim payeesHTML As New StringBuilder

        'Dim recent As String = ""
        'If R("lastTransaction").ToString <> "" Then
        '    recent = "recent"
        'End If

        Dim colClass As String = "col col-12 col-sm-12 col-md-6 col-lg-4"
        If sort = False Then
            colClass = "col col-12"
        End If

        Dim name As String = Profile.AddressName.Replace("[", "").Replace("]", "").Replace("(", "").Replace(")", "").Replace("'", "").Replace("-", "")
        Dim desc As String = Left(Profile.description, 25)
        Dim wallet As String = Profile.toAddress
        Dim coin As String = "--"
        If Profile.toAddress.StartsWith("card:") Then
            wallet = Profile.toAddress
        ElseIf Profile.Type = eDestinationProfileType.Withdraw OrElse Profile.withdrawExchangeID > ExchangeService.Exchange.None Then 'wallet / withdrawal
            wallet = LabelMgr.GetText(LabelMgr.eType.Label, "Withdraw") & " - " & Profile.withdrawBankName
        ElseIf Profile.Type = eDestinationProfileType.BitPay Then 'binance / bitpay
            coin = Profile.toCoinCode
            wallet = "BitPay Invoice"
        ElseIf Profile.toAddress = "123" OrElse Profile.toAddress = "" Then
            coin = Profile.toCoinCode
            wallet = LabelMgr.GetText(LabelMgr.eType.Label, "Dynamic Wallet")
        Else
            coin = Profile.toCoinCode
            wallet = "<a href='" & If(Profile.toCoinCode.ToLower = "btc", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & Profile.toAddress & "' target='_blank' class='db'>" & Microsoft.VisualBasic.Right(Profile.toAddress, 4) & "</a>"
        End If

        Dim hint As String = "<div class='pInfoTip'>" &
            "<table>
            <tr>
                <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Receipient") & ":</td>
                <td>" & name & If(desc = "", "", "<br/>" & desc) & "</td>
            </tr>
            <tr>
                <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Wallet") & ":</td>
                <td>" & wallet & "</td>
            </tr>
            <tr>
                <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Currency") & ":</td>
                <td>" & coin & "</td>
            </tr>
            <tr>
                <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous") & ":</td>
                <td>" & If(Profile.Anonymous <> eAnonymousType.None, LabelMgr.GetText(LabelMgr.eType.Label, "Yes"), LabelMgr.GetText(LabelMgr.eType.Label, "No")) & "</td>
            </tr></table>" &
            "</div>"

        payeesHTML.Append("<div class='" & colClass & " gcBoXCol_wrp'>")
        payeesHTML.Append("<div class='gcBox payeeBox' onclick='quickPay(" & Profile.ID & ", event)' data-id='" & Profile.ID & "' data-name='" & Profile.Name.Replace("'", "") & "'>")

        Dim label As String = ""
        If Profile.lastTransaction > DateTime.MinValue Then
            Select Case screenMode
                Case "bill"
                    label = LabelMgr.GetText(LabelMgr.eType.Label, "Paid")
                Case "withdraw"
                    label = LabelMgr.GetText(LabelMgr.eType.Label, "Withdrew")
                Case "wire"
                    label = LabelMgr.GetText(LabelMgr.eType.Label, "Used")
            End Select
        End If

        payeesHTML.Append("<div class='gsContextMenu hasTitle fr cn' onclick='gsContextMenu(this,event)'>")
        payeesHTML.Append("<div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
        payeesHTML.Append(" <span class='gs_cm_title'>" & name & "</span>")
        If Profile.AddressName <> Profile.Name Then
            payeesHTML.Append("<span Class='gs_cm_ni pb_c_lastp'>" & Profile.Name & "</span>")
        Else
            payeesHTML.Append("<span Class='gs_cm_ni pb_c_lastp'>&nbsp;</span>")
        End If
        If Profile.lastTransaction > DateTime.MinValue Then
            payeesHTML.Append("<span class='gs_cm_ni pb_c_lastp'>" & label & " " & FormatCurrency(Profile.lastAmount) & "&nbsp;&nbsp;<i>" & Common.DateText(Profile.lastTransaction, 0) & "</i></span>")
        End If
        payeesHTML.Append("<span class='gs_cm_ni pb_c_paydtl'>" & hint & "</span>")
        payeesHTML.Append("<hr>")
        payeesHTML.Append(" <span class='gs_cm_item'><a href='javascript:void(0)' onclick='selectProfile(" & Profile.ID & ", event)' data-tooltip='Create an Invoice' data-tfixed='false'><svg class='icon-list-alt'><use xlink:href='/ui/public/content/icons/icons.svg#icon-list-alt'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Create an Invoice") & "</a></span>")
        payeesHTML.Append(" <span class='gs_cm_item'><a href='javascript:void(0)' onclick='payeeEdit(" & Profile.ID & ")' data-tooltip='Edit' data-tfixed='false'><svg class='icon-pencil-square-o'><use xlink:href='/ui/public/content/icons/icons.svg#icon-pencil-square-o'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Edit Payee") & "</a></span>")
        payeesHTML.Append(" <span class='gs_cm_item'><a href='javascript:void(0)' onclick='removePayee(this, ""vendor" & Profile.ID & """)' data-tooltip='Remove' data-tfixed='false'><svg class='icon-trash-o'><use xlink:href='/ui/public/content/icons/icons.svg#icon-trash-o'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Remove Payee") & "</a></span>")

        payeesHTML.Append("</div>") 'end gs_cmw
        payeesHTML.Append("</div>") 'end gsContextMenu


        payeesHTML.Append("<div class='gcBoxOptions'>")
        payeesHTML.Append("<a href='javascript:void(0)' onclick='selectProfile(" & Profile.ID & ", event)' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Create an Invoice") & "' data-tfixed='false'><svg class='icon-list-alt'><use xlink:href='/ui/public/content/icons/icons.svg#icon-list-alt'></use></svg></a>")
        payeesHTML.Append("<a href='javascript:void(0)' onclick='payeeEdit(" & Profile.ID & ")' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit") & "' data-tfixed='false'><svg class='icon-pencil-square-o'><use xlink:href='/ui/public/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a>")
        payeesHTML.Append("<a href='javascript:void(0)' data-tooltip=""" & hint & """><svg class='icon-payees'><use xlink:href='/ui/public/content/icons/icons.svg#icon-payees'></use></svg></a>")
        payeesHTML.Append("</div>") 'end gcBoxOptions
        payeesHTML.Append("<div class='gcContent'>")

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

        payeesHTML.Append("<span class='gcname mw100 overflow-h'>" & Profile.AddressName & "</span>")
        If Profile.AddressName <> Profile.Name Then
            payeesHTML.Append("<span Class='payee-desc mdn'>" & Profile.Name & "</span>")
        Else
            payeesHTML.Append("<span Class='payee-desc mdn'></span>")
        End If


        If desc = "" Then
            'desc = Profile.toCoinCode
            desc = SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = Profile.Type).Value
        End If
        payeesHTML.Append("      <span class='payee-desc mdn'>&nbsp;" & desc & "</span>")

        If Profile.lastTransaction > DateTime.MinValue Then
            payeesHTML.Append("      <span class='gcamount'>" & label & " " & FormatCurrency(Profile.lastAmount) & "&nbsp;&nbsp;<i>" & Common.DateText(Profile.lastTransaction, 0) & "</i></span>")
        ElseIf Profile.lastTransaction = DateTime.MinValue AndAlso sort = False Then
            payeesHTML.Append("      <span class='gcamount'></span>")
        End If

        payeesHTML.Append("</div>") 'end gcContent
        payeesHTML.Append("</div>") 'end payeebox
        payeesHTML.Append("</div>") 'end col

        Return payeesHTML.ToString


    End Function
End Class
