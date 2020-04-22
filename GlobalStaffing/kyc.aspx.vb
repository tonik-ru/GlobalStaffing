Imports System.Data.SqlClient

Public Class kyc1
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



            Dim params As New List(Of SqlParameter)
            If txtID.Text <> "" Then params.Add(New SqlParameter("@id", txtID.Text))
            If txtLast.Text <> "" Then params.Add(New SqlParameter("@lname", txtLast.Text))
            If txtID.Text = "" AndAlso txtLast.Text = "" Then params.Add(New SqlParameter("@flag", 1))
            Dim CN As SqlConnection = SessionBasket.CN
            Dim list As List(Of KYC)
            Using CN
                Dim DS = DB.ExecuteDS(CN, "spGetKYC", params.ToArray)
                DS.Relations.Add(New DataRelation("Docs", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("kycID")))
                list = DS.Tables(0).Select.Select(Function(x) New KYC(x)).ToList
            End Using

            Dim html As New StringBuilder
            html.Append(
                    "<div class='grid_regular borderRadius shadow-normal'>" &
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Date</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Name</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Company</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Country</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Documents</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">ID</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

            For Each kyc As KYC In list
                html.Append(
                "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">
                    <td>" & kyc.CreateDate.ToShortDateString & "</td>
                    <td Class=""text-center d-none d-lg-table-cell"">" & kyc.Name & "</td>
                    <td Class=""text-center d-none d-lg-table-cell"">" & kyc.LegalName & "</td>
                    <td>" & kyc.CountryCode & "</td>
                    <td>" & kyc.Documents.Count & "</td>
                    <td><a href='javascript:void(editKYC(" & kyc.ID & "))'>" & kyc.ID & "</a></td>
                    <td Class=""action"">
                        <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                            <div Class='gs_cmw animated fadeIn animated-fast'>
                                <span Class='gs_cm_title'>ID: " & kyc.ID & "</span>
                                <a href="" javascript:void(0)"" class='gs_cm_item' onclick=""saveKYC(this," & kyc.ID & ",1)"">Approve</a>
                                <a href="" javascript:void(0)"" class='gs_cm_item text-danger' onclick=""saveKYC(this," & kyc.ID & ", 2)"">Reject</a>
                            </div>
                        </div>  
                    </td>
                </tr>")
            Next
            html.Append(
                    "        </tbody>
                    </table>
                    </div>")

            phList.Controls.Add(New LiteralControl(html.ToString))
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub kyc1_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If Request.Params("action") <> "" Then
                'ajax logic

                Select Case Request.Params("action")
                    Case "download"
                        DownloadDoc()
                End Select

                Context.Items("ajaxProcessed") = 1
                Exit Sub
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub DownloadDoc()
        Dim filename As String = ""
        Dim KYC As KYC = SessionBasket.KYC(Request.Params("kID"))
        Dim doc As KYCdoc = KYC.Documents.FirstOrDefault(Function(x) x.ID = Request.Params("dID"))
        Dim img As Byte() = doc.GetImage
        filename = doc.Filename

        IO.File.WriteAllBytes("c:\log\test.png", img)

        Response.Clear()
        Response.ClearContent()
        Response.ClearHeaders()
        Response.BufferOutput = True

        Response.AddHeader("Content-Disposition", "inline; filename=" & filename)
        Response.AddHeader("Content-Length", img.Length)
        Response.ContentType = doc.ContentType
        Response.OutputStream.Write(img, 0, img.Length)
        Response.Flush()

        Context.Items("ajaxProcessed") = 1
    End Sub
End Class