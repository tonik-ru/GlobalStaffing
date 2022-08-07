Imports System.Data.SqlClient
Imports System.Web.Script.Serialization

Public Class Recipient
    Inherits PageBase

    Dim sortColumn As String
    Dim sortDirection As String

    Dim qboExists As Boolean

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder
            qboExists = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate <> "" OrElse SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic <> ""


            If Page.IsPostBack = False Then

                If SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate <> "" Then
                    Try
                        Dim x = SessionBasket.QBvendors(1)
                        x = SessionBasket.QBcategories(1)
                    Catch ex As Exception
                        Master.ShowError(ex.Message)
                    End Try
                End If
                If SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic <> "" Then
                    Try
                        Dim x = SessionBasket.QBvendors(2)
                        x = SessionBasket.QBcategories(2)
                    Catch ex As Exception
                        Master.ShowError(ex.Message)
                    End Try
                End If


                sortColumn = Request.QueryString("sortCol")
                sortDirection = Request.QueryString("sortDir")

                html.Append(
                    "    <Table id='recipientsTable' Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    If(SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice, "            <th><a href=""javascript:void(sort('type','" & If(sortColumn <> "type", "asc", If(sortDirection = "asc", "desc", "asc")) & "'))"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</a></th>", "") &
                    "            <th><a class=""" & sortDirection & If(sortColumn = "name", " active", "") & """ href=""javascript:void(sort('name','" & If(sortColumn <> "name", "asc", If(sortDirection = "asc", "desc", "asc")) & "'))"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Name") & "</a></th>" &
                    "            <th Class=""d-none d-lg-table-cell""><a class=""" & sortDirection & If(sortColumn = "company", " active", "") & """ href=""javascript:void(0)"" onclick=""sort('company','" & If(sortColumn <> "company", "asc", If(sortDirection = "asc", "desc", "asc")) & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Company") & "</a></th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Country") & "</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Address") & "</th>" &
                    If(qboExists, "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Vendor") & "</th>", "") &
                    If(qboExists, "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Category") & "</th>", "") &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

                Dim DT As DataTable = SessionBasket.Addresses
                Dim rows As DataRow()
                If sortColumn <> "" AndAlso sortDirection <> "" Then
                    rows = DT.Select("", sortColumn & " " & sortDirection)
                Else
                    rows = DT.Select("", "name")
                End If
                For Each R As DataRow In rows
                    If R("type") = 3 AndAlso SessionBasket.CurrentVisitor.User.SuperUser = False Then
                        Continue For
                    End If
                    html.Append(siteRecipients.BuildGridRow(R, True))
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                phList.Controls.Add(New LiteralControl(html.ToString))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub



    Private vendors As New Dictionary(Of Integer, List(Of DataItem))
    Private categories As New Dictionary(Of Integer, List(Of DataItem))



End Class