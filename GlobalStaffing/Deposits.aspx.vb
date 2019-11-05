Imports System.Data.SqlClient

Public Class Deposits
    Inherits PageBase


    Public availDollar As String
    Public availCoin As String
    Public avDollar As String
    Public avCoin As String
    Public pendingDollar As String
    Public pendingCoin As String
    Public maxDollar As Decimal
    Public maxCoin As Decimal
    Public walletPendingCoin As String
    Public tempWallet As String
    Public coinbaseAPI As String = ""

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If Context.Items("ajaxProcessed") = 1 Then
                Exit Sub
            End If

            Master.ClearErrors()

            PopulateVariables()

            If Page.IsPostBack = False Then
                cboHistoryStatus.Items.Add(New ListItem("<any>", ""))
                cboHistoryStatus.Items.Add(New ListItem("Waiting Signature", "1"))
                cboHistoryStatus.Items.Add(New ListItem("Signed", "2"))
                cboHistoryStatus.Items.Add(New ListItem("In-Progress", "3"))
                cboHistoryStatus.Items.Add(New ListItem("Completed", "4"))

                If SessionBasket.CurrentVisitor()?.ActiveCustomer?.APIKey <> "" Then
                    hTabActive.Value = "DepositC"
                    coinbaseAPI = SessionBasket.CurrentVisitor()?.ActiveCustomer?.APIKey

                    If Not SessionBasket.ExchangeBalances()?.FirstOrDefault(Function(x) x.ID = "USD")?.Value <> "" Then
                        Master.ShowError("Could not connect to Coinbase")
                    End If
                Else
                    hTabActive.Value = "DepositW"
                    coinbaseAPI = ""
                End If


                If SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
                    tempWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet
                Else
                    tempWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet
                End If
                If String.IsNullOrEmpty(tempWallet) Then
                    tempWallet = "< not available >"
                End If

                txtHistoryFromDate.Text = Now.AddMonths(-1).ToShortDateString

            Else
                If Request("__EVENTTARGET") = "saveDeposit" Then
                    Dim usdc As Integer = Request("__EVENTARGUMENT")
                    Dim type As String = If(optCoinbaseC.Checked, "usdc", "usd")
                    Dim usd As Decimal = usdc * 0.01
                    Dim dtUS As String = Today.ToString("MM.dd.yyyy")
                    Dim dtUA As String = Today.ToString("dd.MM.yyyy")
                    Dim source As Integer = If(type = "usdc", 1, 2)
                    Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

                    If type = "usd" AndAlso (usdc = 0 OrElse usdc > maxDollar) Then
                        Master.ShowError("Insufficient funds")
                        Exit Sub
                    ElseIf type = "usdc" AndAlso (usdc = 0 OrElse usdc > maxCoin) Then
                        Master.ShowError("Insufficient funds")
                        Exit Sub
                    End If



                    Dim DT As DataTable = DB.ExecuteDT(CN, "spCreateAgreement", New SqlParameter() {New SqlParameter("@customerID", C.ID), New SqlParameter("@amount", usdc), New SqlParameter("@source", source), New SqlParameter("@type", 1)})
                    Dim counter As Integer = DT.Rows(0).Item("counterID")
                    Dim agreementID As Integer = DT.Rows(0).Item("id")

                    Dim url As String = "https://hooks.zapier.com/hooks/catch/12661/ood2vws/?name=" & C.SignerName & "&email=" & C.SignerEmail & "&number=" & counter & "&usd=" & usd & "&usdc=" & usdc & "&dt1=" & dtUA & "&dt2=" & dtUS
                    Dim req As Net.HttpWebRequest = Net.WebRequest.Create(url)
                    req.Method = "GET"
                    Dim res As Net.HttpWebResponse = req.GetResponse()
                    Dim html As String = ""
                    If (req.HaveResponse AndAlso res IsNot Nothing) Then
                        Dim reader As IO.StreamReader = New IO.StreamReader(res.GetResponseStream())
                        Dim sbSource As Text.StringBuilder = New Text.StringBuilder(reader.ReadToEnd())

                        Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
                        Dim o As Object = ser.DeserializeObject(sbSource.ToString)
                        If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                            If CType(o, Generic.Dictionary(Of String, Object))("status") = "success" Then
                                Dim id As String = CType(o, Generic.Dictionary(Of String, Object))("id")

                                DB.ExecuteDT(CN, "spSaveAgreement", New SqlParameter() {New SqlParameter("@id", agreementID), New SqlParameter("@documentID", id), New SqlParameter("@status", 1)})

                                SessionBasket.ResetExchangeBalances()
                                SessionBasket.ResetAvailableFunds(SessionBasket.CurrentVisitor?.ActiveCustomer?.ID)
                                PopulateVariables()

                                Master.ShowInfo("Deposit was initiated successfully")
                            Else
                                Master.ShowError("Signature request failed. Agreement ID" & agreementID)
                            End If
                        Else
                            Master.ShowError("Signature request failed. Agreement ID" & agreementID)
                        End If
                    End If
                    req = Nothing
                    res.Close()
                    res = Nothing
                ElseIf Request("__EVENTTARGET") = "saveMapping" Then
                    Dim id As Integer = Request("__EVENTARGUMENT")
                    Dim wallet As String = Request.Form("txtMapWallet" & id)
                    Dim DT As DataTable = SessionBasket.Profiles
                    Dim rows As DataRow() = DT.Select("id=" & id)

                    DB.ExecuteDT(CN, "spSaveProfile", New SqlParameter() {New SqlParameter("@id", id), New SqlParameter("@incomingWallet", wallet), New SqlParameter("@versionStamp", rows(0).Item("timeStamp"))})
                    hTabActive.Value = "Mapping"
                    SessionBasket.Profiles = Nothing
                End If
            End If

            PopulateMappings()


        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub PopulateVariables()
        Dim item As DataItem
        Dim balances As List(Of DataItem) = SessionBasket.ExchangeBalances

        item = balances?.FirstOrDefault(Function(x) x.ID = "USD")
        maxDollar = Val(item?.Value) - Val(item?.Value2)
        If String.IsNullOrEmpty(item?.Value2) = False Then
            availDollar = "Available: " & FormatCurrency(item?.Value) & " / Pending: " & FormatCurrency(item?.Value2)
            avDollar = FormatCurrency(item?.Value)
            pendingDollar = FormatCurrency(item?.Value2)
        Else
            availDollar = "Available: " & FormatCurrency(Val(item?.Value))
            avDollar = FormatCurrency(Val(item?.Value))
            pendingDollar = FormatCurrency(0)
        End If

        item = balances?.FirstOrDefault(Function(x) x.ID = "USDC")
        maxCoin = Math.Floor(Val(item?.Value) - Val(item?.Value2))
        If String.IsNullOrEmpty(item?.Value2) = False Then
            availCoin = "Available: " & Math.Floor(Val(item?.Value)) & " / Pending: " & Math.Floor(Val(item.Value2))
            avCoin = Math.Floor(Val(item?.Value))
            pendingCoin = Math.Floor(Val(item?.Value2))
        Else
            availCoin = "Available: " & Math.Floor(Val(item?.Value))
            avCoin = Math.Floor(Val(item?.Value))
            pendingCoin = 0
        End If

        If SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
            item = balances?.FirstOrDefault(Function(x) x.ID = "wallet")
            walletPendingCoin = "Coin Pending: <strong>" & Math.Floor(Val(item?.Value2)) & "</strong>"
        End If
    End Sub

    Private Sub PopulateMappings()
        Dim html As New StringBuilder

        html.Append(
                    "    <Table id='profilesTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th>Profile</th>" &
                    "            <th>Source Wallet</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

        For Each R As DataRow In SessionBasket.Profiles.Select("type=1")
            html.Append(
            "<tr Class=""gridRow " & If(Common.ConvertBoolean(R("active")), "", "deactive") & """ onclick=""gridToggleRow(this)"">" &
            "                <td>" & R("name").ToString & "</td>" &
            "                <td><input type='text' name='txtMapWallet" & R("id") & "' value='" & R("incomingWallet").ToString & "'/></td>" &
            "                <td Class=""action"">" &
            "                    <a href = ""javascript:void(0)"" onclick=""saveMapping(" & R("id") & ")"" data-load=""profilesEditXtra()"">Save</a>" &
            "                </td>" &
           "</tr>")
        Next

        html.Append(
                    "        </tbody>" &
                    "    </table>")

        phMappings.Controls.Add(New LiteralControl(Html.tostring))
    End Sub

    Private Sub Transactions_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Context.Session.Item("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If Request.Params("action") <> "" Then
                'ajax logic

                Select Case Request.Params("action")
                    Case "search"
                        Dim html As String = Search()
                        Controls.Clear()
                        Response.Clear()
                        Response.Write(html)
                End Select

                Context.Items("ajaxProcessed") = 1
                Exit Sub
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Function Search() As String
        Dim html As New StringBuilder
        Dim totalMoney As Decimal
        Dim totalTransactions As Integer


        html.AppendLine("<div class='trans_resultsHead'>")
        html.Append("<div class='trans_resLine left'><span><span class='muted'>Total</span> ~totalMoney~</span></div>")
        html.Append("<div class='trans_resLine left'><span><span class='muted'>Transactions</span> ~totalTransactions~</span></div>")
        html.AppendLine("</div>")

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        If Request.Params(FindKey("txtHistoryFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", Request.Params(FindKey("txtHistoryFromDate"))))
        If Request.Params(FindKey("txtHistoryToDate")) <> "" Then params.Add(New SqlParameter("@toDt", Request.Params(FindKey("txtHistoryToDate"))))
        If Request.Params(FindKey("cboHistoryStatus")) <> "" Then params.Add(New SqlParameter("@status", Request.Params(FindKey("cboHistoryStatus"))))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetAgreements", params.ToArray)

        html.Append(
                    "    <Table Class="" cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class="" d-none d-sm-table-cell"">Date</th>" &
                    "            <th Class="" text-center d-none d-lg-table-cell"">Status</th>" &
                    "            <th Class="" text-center d-none d-lg-table-cell"">Amount</th>" &
                    "            <th Class="" text-center d-none d-lg-table-cell"">Type</th>" &
                    "        </thead>" &
                    "        <tbody>")

        For Each R As DataRow In DT.Select("agreementType in (1,2)", "createDate desc")
            Dim status As String
            Select Case R("status").ToString
                Case 1 : status = "Waiting Signature"
                Case 2 : status = "Waiting Transfer"
                Case 3 : status = "In-Progress"
                Case 4 : status = "Completed"
                Case Else : status = "Pending"
            End Select

            If R("lastError").ToString <> "" Then
                status &= "<span class='gridErrorSymb' data-tooltip='" & Left(R("lastError").ToString, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
            End If

            html.Append("<tr Class="" gridRow"" onclick="" gridToggleRow(this)"">" &
                    "                <td>" & CDate(R("createDate")).ToShortDateString & " " & CDate(R("createDate")).ToShortTimeString & "</td>" &
                    "                <td Class="" text-center d-none d-lg-table-cell"">" & status & "</td>" &
                    "                <td Class="" text-center d-none d-lg-table-cell"">" & FormatCurrency(R("amount")) & "</td>" &
                    "                <td Class="" text-center d-none d-lg-table-cell nowrap"">" & If(R("source") = 1 OrElse R("source") = 2, "Coinbase", "Wallet") & "</td>" &
                    "           </tr>")

            totalTransactions += 1
            totalMoney += R("amount")
        Next

        html.Append(
                    "        </tbody>" &
                    "    </table>")

        Return "<div Class='grid_regular borderRadius shadow-normal'>" &
                html.ToString.Replace("~totalTransactions~", totalTransactions).Replace("~totalMoney~", FormatCurrency(totalMoney)) &
                "</div>"

    End Function
End Class