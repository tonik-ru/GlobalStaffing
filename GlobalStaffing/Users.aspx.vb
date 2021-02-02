Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient

Public Class Users
    Inherits PageBase

    Public AllowCustomerProfile As Boolean = False
    Public isMobile As Boolean = False
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder

            AllowCustomerProfile = SessionBasket.CurrentVisitor.User?.SuperUser

            Dim myBrowserCaps As System.Web.HttpBrowserCapabilities = Request.Browser
            isMobile = myBrowserCaps.IsMobileDevice And Request.UserAgent.ToLower.Contains("ipad") = False And Request.UserAgent.ToLower.Contains("mobile") = True

            If Page.IsPostBack = False Then
                html.Append(
                    "    <Table Class=""cell-valignMiddle tiny"">" &
                    "        <thead>" &
                    "            <th>Username</th>" &
                    "            <th>First Name</th>" &
                    "            <th>Last Name</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell fs80"">Transfers</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell fs80"">Profiles</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell fs80"">Recipients</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell fs80"">Transactions</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell fs80"">Users</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell fs80"">Deposits</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell fs80"">Invoices</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetUser", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID)})
                Dim optionList As New StringBuilder
                For Each R As DataRow In DT.Rows
                    If R("id") <> SessionBasket.CurrentVisitor.User.ID Then
                        optionList.Append("<option value='" & R("id") & "'>" & R("username") & "</option>")
                    End If
                    html.Append(siteUsers.BuildGridRow(R, True))
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                If SessionBasket.CurrentVisitor.User.ID = SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID Then
                    html.Append(
                        "<br/><br/>
                        <div class='container'>
                        <div class='db p30 mp10 borderRadius bg-lightgrey' style='max-width: 430px;'>
                            <h5 class='mb-3'>Master User Settings</h5>
                                <p style='margin-bottom: 10px;'>Change Master User to:</p>
                            <div class='input-group' style='max-width:400px;'>
                                <select id='cboMaster' name='cboMaster' class='form-control'>
                                    <option>Select Master User</option>" _
                                    & optionList.ToString &
                                 "</select> 
                                  <div class='input-group-append'>
                                    <input type='button' onclick='changeMaster()' value='Change' class='btn btn-primary'/>
                                  </div>
                                </div>
                        </div>
                        </div>
                        <br/>")
                End If

                phList.Controls.Add(New LiteralControl(html.ToString))

                DT = DB.ExecuteDT(CN, "spGetUserInvite", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID)})
                html.Clear()
                If DT.Rows.Count > 0 Then
                    html.Append("<br><br> <h5 class='title-withbtn mb-0'>Pending User Invites</h5>")
                    html.Append(
                        "    <Table class='cell-valignMiddle tiny'>" &
                        "        <thead>" &
                        "            <th>First Name</th>" &
                        "            <th>Last Name</th>" &
                        "            <th>Invited</th>" &
                        "            <th>Invite Link</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")
                    For Each R As DataRow In DT.Rows
                        Dim link As String = "https://" & Request.Url.Host & "/login?invite=" & Server.UrlEncode(Common.Encrypt(R("expireDate") & "," & R("id")))
                        html.Append(
                           "<tr data-rowid=""" & R("id") & """ Class=""gridRow"" onclick=""gridToggleRow(this)"">
                                 <td>" & R("fname").ToString & "</td> 
                                 <td>" & R("lname").ToString & "</td>
                                 <td>" & CDate(R("createDate")).ToShortDateString & "</td>
                                 <td><input type='text' class='form-control' readonly='readonly' id='link" & R("id") & "' value='" & link & "'/></td>
                                 <td Class=""action"">
                                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                        <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                            <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""emailInvite(this, " & R("id") & ")"">Email Invite</a>
                                            <a href = ""javascript:void(0)"" class='gs_cm_item' data-name='" & R("fname").ToString & "' onclick=""gridRowRemove(this, " & R("id") & ", 'invite', '', 'User Invite Removal')"">Remove</a>
                                         </div>
                                    </div>
                                 </td>
                            </tr>"
                        )
                    Next
                    html.Append(
                    "        </tbody>" &
                    "    </table>")
                    phList.Controls.Add(New LiteralControl(html.ToString))
                End If
            Else
                hAction.Value = ""
                hActionValue.Value = ""
                hActionValue2.Value = ""
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

End Class
