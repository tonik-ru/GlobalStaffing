Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports GlobalStaffingCrypto

Public Class Transactions
    Inherits PageBase

    Public availableFunds As String = ""
    Public walletFunds As String = ""
    Public targetWalletAddress As String = ""
    Public targetWallet As Account
    Public entryWallet As String
    Public qbExists As Boolean = False
    Public isMobile As Boolean = False


    Private Sub Transactions_Load(sender As Object, e As EventArgs) Handles Me.Load
        Try
            If Context.Items("ajaxProcessed") = 1 Then
                Exit Sub
            End If

            Dim myBrowserCaps As System.Web.HttpBrowserCapabilities = Request.Browser
            isMobile = myBrowserCaps.IsMobileDevice And Request.UserAgent.ToLower.Contains("ipad") = False And Request.UserAgent.ToLower.Contains("mobile") = True

            If String.IsNullOrEmpty(Request.Params("aid")) Then
                Dim label As String = ""
                Dim html As New StringBuilder
                html.Append("<div class='gsContextMenu transAccount fl cn wa' onclick='gsContextMenu(this,event)' data-dropdown>
                                <span id='transAccountLabel'>~label~</span>
                                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
                For Each X As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                    Select Case X.Type
                        Case eAccountType.StorageWallet, eAccountType.IncomeWallet
                            If targetWalletAddress = X.Address Then
                                label = X.DisplayName
                            End If
                            html.Append("<span class='gs_cm_item " & If(targetWalletAddress = X.Address, " active", "") & "' data-address='" & X.Address & "' onclick='transSwitchAcc(this)'>" & X.DisplayName & "</span>")
                    End Select
                Next
                html.Append("  </div>
                        </div>")

                divAccounts.Controls.Add(New LiteralControl(html.ToString.Replace("~label~", label)))
            End If

            Dim available As WalletBalance = SessionBasket.AvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID, targetWalletAddress, targetWallet.CoinCode)
            availableFunds = FormatCurrency(CDec(available.availableFiat))

            If targetWallet.Type = eAccountType.IncomeWallet Then
                Dim inWallet As Decimal = SessionBasket.ExchangeBalances().FirstOrDefault(Function(x) x.ID = "usdcWallet" & targetWalletAddress)?.Value
                Dim inWalletText As String = FormatCurrency(inWallet)
                walletFunds = "<a href='" & restCommon.BlockchainURL(targetWallet, Account.eBlockChain.Auto, 0) & "' target='_blank'><span style='color:#767c8c' >" & inWalletText & "</span></a>"
                'lnkMissingRecords.Visible = False ' (CDec(available.availableFiat) <> inWallet AndAlso CDec(available.availableFiat) + CDec(available.waitingTransaction) <> inWallet)
            Else
                'lnkMissingRecords.Visible = False
            End If
            Master.ClearErrors()

            If SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate <> "" OrElse SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic <> "" Then
                qbExists = True
            End If

            Dim DT As DataTable = Nothing

            If IsPostBack = False Then
                cboProfile.Items.Add(New ListItem("< any >", ""))
                choScheduleProfile.Items.Add(New ListItem("< any >", ""))
                For Each R As DataRow In SessionBasket.Profiles.Rows
                    cboProfile.Items.Add(New ListItem(R("name") & If(R("description").ToString <> "", " (" & R("description").ToString & ")", ""), R("id")))
                    choScheduleProfile.Items.Add(New ListItem(R("name") & If(R("description").ToString <> "", " (" & R("description").ToString & ")", ""), R("id")))
                Next

                cboType.Items.Add(New ListItem("< any >", ""))
                For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionTypes.Where(Function(x) x.Key > 0).ToList
                    cboType.Items.Add(New ListItem(type.Value, type.Key))
                Next

                cboStatus.Items.Add(New ListItem("< any >", ""))
                For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionStatuses
                    cboStatus.Items.Add(New ListItem(type.Value, type.Key))
                Next


                cboQBStatus.Items.Add(New ListItem("Pending", "0"))
                cboQBStatus.Items.Add(New ListItem("Approved", "1"))
                cboQBStatus.Items.Add(New ListItem("Synced", "2"))

                cboInvoice.Items.Add(New ListItem("< any >", ""))
                cboInvoice.Items.Add(New ListItem("Attached All", "1"))
                cboInvoice.Items.Add(New ListItem("Attached Internal", "2"))
                cboInvoice.Items.Add(New ListItem("Attached Public", "3"))
                cboInvoice.Items.Add(New ListItem("Attached Private", "4"))
                cboInvoice.Items.Add(New ListItem("Pending Internal", "5"))
                cboInvoice.Items.Add(New ListItem("Pending Public", "6"))
                cboInvoice.Items.Add(New ListItem("Pending Private", "7"))

                txtScheduleFromDate.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pFromDate"))
                txtScheduleToDate.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pToDate"))
                txtID.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pTranID"))
                txtIDMobile.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pTranID"))
                txtFromDate.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pFromDate"))
                txtToDate.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pToDate"))
                txtFromDate.Text = Today.AddDays(-3)

                txtFfromDate.Text = "1/1/" & Year(Today)
                txtFtoDate.Text = Today

                txtFfromDate.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pFromDate"))
                txtFtoDate.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pToDate"))

                hTabActive.Value = "Debit"
                hWallet.Value = targetWalletAddress
                hAccount.Value = Request.Params("aid")
            End If

            hAction.Value = ""
            hActionValue.Value = ""
            hTransactionID.Value = ""
            hInvoiceType.Value = ""
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub


    Private Function CSVReady(Text As String) As String
        If String.IsNullOrEmpty(Text) Then Return """"""
        Return """" & Text.Replace("""", """""").Replace(vbCr, " ").Replace(vbLf, " ") & """"
    End Function

    Private Sub Download(Type As Integer)
        Dim output As New StringBuilder
        Dim filename As String = ""

        Select Case Type
            Case 1 'schedule
                filename = "schedule.csv"

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                If Request.Params(FindKey("txtScheduleFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", Request.Params(FindKey("txtScheduleFromDate"))))
                If Request.Params(FindKey("txtScheduleToDate")) <> "" Then params.Add(New SqlParameter("@toDt", Request.Params(FindKey("txtScheduleToDate"))))
                If Request.Params(FindKey("choScheduleProfile")) <> "" Then params.Add(New SqlParameter("@profileID", Request.Params(FindKey("choScheduleProfile"))))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetSchedules", params.ToArray)
                output.AppendLine("Recipient,Type,Next Payment,Amount,Coin,Last Payment")
                For Each R As DataRow In DT.Rows
                    output.AppendLine(
                        CSVReady(SessionBasket.Profiles.Select("id=" & R("destinationProfileID").ToString)(0)("name")) & "," &
                        CSVReady(CType(R("type"), eTransactionType).ToString) & "," &
                        CSVReady(R("nextTransaction")) & "," &
                        CSVReady(R("amount")) & "," &
                        CSVReady(R("coinCode").ToString) & "," &
                        CSVReady(R("lastTransaction").ToString)
                    )
                Next

            Case 2 'transactions
                filename = "transactions.csv"

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@type", If(cboType.SelectedValue <> "", Request.Params("cboType"), -1)))
                params.Add(New SqlParameter("@walletAddress", targetWalletAddress))
                If Request.Params("txtFromDate") <> "" Then params.Add(New SqlParameter("@fromDt", Request.Params("txtFromDate")))
                If Request.Params("txtToDate") <> "" Then params.Add(New SqlParameter("@toDt", Request.Params("txtToDate")))
                If Request.Params("cboProfile") <> "" Then params.Add(New SqlParameter("@profileID", Request.Params("cboProfile")))
                If Request.Params("cboStatus") <> "" Then params.Add(New SqlParameter("@status", Request.Params("cboStatus")))
                If Request.Params("cboInvoice") <> "" Then params.Add(New SqlParameter("@invoice", Request.Params("cboInvoice")))
                If isMobile Then
                    If Request.Params("txtIDMobile") <> "" Then params.Add(New SqlParameter("@id", Request.Params("txtIDMobile")))
                Else
                    If Request.Params("txtID") <> "" Then params.Add(New SqlParameter("@id", Request.Params("txtID")))
                End If


                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)
                Dim qbPrivate As List(Of DataItem) = SessionBasket.QBcategories(1)
                Dim qbPublic As List(Of DataItem) = SessionBasket.QBcategories(2)

                output.AppendLine("Date,Type,Invoice,PO,Receipient,Descriptor,Agreement,Status,From,To,Coin,Note,QB Public Sync,QB Public,QB Private Sync,QB Private,TxID,FromWallet,ToWallet")
                For Each R As DataRow In DT.Rows
                    Dim publicCat As String = ""
                    Dim privateCat As String = ""
                    If qbPublic IsNot Nothing AndAlso R("publicQBcat").ToString <> "" Then
                        publicCat = qbPublic.FirstOrDefault(Function(x) x.ID = R("publicQBcat").ToString)?.Value
                    End If
                    If qbPrivate IsNot Nothing AndAlso R("privateQBcat").ToString <> "" Then
                        privateCat = qbPrivate.FirstOrDefault(Function(x) x.ID = R("privateQBcat").ToString)?.Value
                    End If
                    output.AppendLine(
                                CSVReady(R("createDate").ToString) & "," &
                                CSVReady(CType(R("type"), eTransactionType).ToString) & "," &
                                CSVReady(R("invoice").ToString) & "," &
                                CSVReady(R("PO").ToString) & "," &
                                CSVReady(R("name").ToString) & "," &
                                CSVReady(R("description").ToString) & "," &
                                CSVReady(R("agreement").ToString) & "," &
                                CSVReady(SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = Common.ConvertInteger(R("confirmStatus"))).Value) & "," &
                                CSVReady(Val(R("fromAmountFiat").ToString)) & "," &
                                CSVReady(Val(R("toAmountFiat").ToString)) & "," &
                                CSVReady(R("toAmount").ToString & " " & R("toCoinCode").ToString) & "," &
                                CSVReady(R("notes").ToString) & "," &
                                CSVReady(R("publicInvoiceStatus").ToString) & "," &
                                CSVReady(publicCat) & "," &
                                CSVReady(R("privateInvoiceStatus").ToString) & "," &
                                CSVReady(privateCat) & "," &
                                CSVReady(R("txID").ToString) & "," &
                                CSVReady(R("fromWallet").ToString) & "," &
                                CSVReady(R("toWallet").ToString)
                            )

                Next
        End Select

        Response.Clear()
        If output.Length > 0 Then
            Response.Buffer = True
            Response.AddHeader("Content-Length", output.Length)
            Response.AddHeader("content-disposition", "attachment;filename=" & filename)
            Response.Charset = ""
            Response.ContentType = "text/csv" '"application/text"
            Response.Output.Write(output.ToString)
            Response.Flush()
            Response.End()
        End If
    End Sub

    Private Sub Transactions_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If


            entryWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
            targetWalletAddress = Request.Params("w")
            If targetWalletAddress = "" AndAlso Request.Params(FindKey("hWallet")) <> "" Then
                targetWalletAddress = Request.Params(FindKey("hWallet"))
            End If
            If targetWalletAddress = "" Then targetWalletAddress = entryWallet
            targetWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.Accounts.FirstOrDefault(Function(x) String.Compare(x.Address, targetWalletAddress) = 0)

            If Request.Params("action") <> "" Then
                'ajax logic

                Select Case Request.Params("action")
                    Case "download"
                        Download(Request.Params("type"))
                End Select

                Context.Items("ajaxProcessed") = 1
                Exit Sub
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub
End Class