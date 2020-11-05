Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient

Public Class DepositSchedule
    Inherits PageBase



    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If
            If Context.Items("ajaxProcessed") = 1 Then
                Exit Sub
            End If
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If


            If Page.IsPostBack = False Then
                If SessionBasket.DepositSchedule.Select("active=1").Length > 0 Then
                    hTabActive.Value = "Transfers"
                Else
                    hTabActive.Value = "Deposits"
                End If

                txtTransferFromDate.Text = Today.AddMonths(-3)
                txtTransferFromDate.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pFromDate"))
                txtTransferToDate.Attributes.Add("placeholder", LabelMgr.GetText(LabelMgr.eType.Label, "pToDate"))

            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

    Private Sub DepositSchedule_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If Request.Params("action") <> "" Then
                'ajax logic

                Select Case Request.Params("action")
                    Case "download"
                        Download()
                End Select

                Context.Items("ajaxProcessed") = 1
                Exit Sub
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub Download()
        Dim output As New StringBuilder
        Dim filename As String = ""

        filename = "transfers.csv"

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        If txtTransferFromDate.Text <> "" Then params.Add(New SqlParameter("@fromDt", txtTransferFromDate.Text))
        If txtTransferToDate.Text <> "" Then params.Add(New SqlParameter("@toDt", txtTransferToDate.Text))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetDepositTransactions", params.ToArray)

        output.AppendLine("Date,Company,From,Satus,Amount,Balance")
        For Each R As DataRow In DT.Rows
            Dim status As String = ""
            Select Case R("confirmStatus")
                Case 1
                    status = "pending"
                Case 2
                    status = "complete"
                Case 4
                    status = "withdrawing"
                Case 5
                    status = "processing"
            End Select

            output.AppendLine(
                                CSVReady(R("createDate").ToString) & "," &
                                CSVReady(R("name").ToString) & "," &
                                CSVReady(R("bankName")) & "," &
                                CSVReady(status) & "," &
                                CSVReady(R("transferAmount")) & "," &
                                CSVReady(R("startingBalance") - R("transferAmount"))
                            )

        Next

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

    Private Function CSVReady(Text As String) As String
        Return """" & Text.Replace("""", """""").Replace(vbCr, " ").Replace(vbLf, " ") & """"
    End Function








End Class