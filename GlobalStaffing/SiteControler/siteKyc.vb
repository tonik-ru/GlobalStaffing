Imports System.Data.SqlClient
Imports System.Net.Http
Imports Twilio
Imports Twilio.Rest.Api.V2010.Account
Imports Twilio.Rest.Lookups.V1
Imports VaultClient

Public Class siteKyc
    Private Shared Function FindKey(ID As String) As String
        Return Web.HttpContext.Current.Request.Params.AllKeys.FirstOrDefault(Function(x) x.ToLower.EndsWith(ID.ToLower))
    End Function

    Public Shared Function Search(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim U As User = SessionBasket.CurrentVisitor.User

        Dim params As New List(Of SqlParameter)
        'If txtID.Text <> "" Then params.Add(New SqlParameter("@id", txtID.Text))
        If ReqParams(FindKey("txtLast")) <> "" Then params.Add(New SqlParameter("@lname", ReqParams(FindKey("txtLast"))))
        If ReqParams(FindKey("txtFirst")) <> "" Then params.Add(New SqlParameter("@fname", ReqParams(FindKey("txtFirst"))))
        If ReqParams(FindKey("txtFrom")) <> "" Then params.Add(New SqlParameter("@fromDt", ReqParams(FindKey("txtFrom"))))
        If ReqParams(FindKey("toDt")) <> "" Then params.Add(New SqlParameter("@toDt", ReqParams(FindKey("toDt"))))
        If ReqParams(FindKey("cboStatus")) <> "0" Then params.Add(New SqlParameter("@status", ReqParams(FindKey("cboStatus"))))
        If ReqParams(FindKey("cboFlagged")) <> "0" Then params.Add(New SqlParameter("@flag", ReqParams(FindKey("cboFlagged"))))

        'If txtID.Text = "" AndAlso txtLast.Text = "" Then params.Add(New SqlParameter("@flag", 1))
        Dim CN As SqlConnection = SessionBasket.CN
        Dim DT = DB.ExecuteDT(CN, "spGetKYC", params.ToArray)

        Dim html As New StringBuilder

        If DT.Rows.Count = 0 Then
            html.Append("No Records found")
        Else
            html.Append(
                "<div class='grid_regular borderRadius shadow-normal'>" &
                "    <div class=""recSearchWrp mt-4""><span data-icon=""<svg class='icon-search-find'><use xlink:href='ui/assets/content/icons/icons.svg#icon-search-find'></use></svg>""><svg class=""icon-search-find""><use xlink:href=""ui/assets/content/icons/icons.svg#icon-search-find""></use></svg></span><input type=""text"" id=""recSearch"" class=""recSearch form-control"" onkeyup=""searchTable('kycDTrans')"" onpaste=""searchTable('kycDTrans')"" placeholder=" & LabelMgr.GetText(LabelMgr.eType.Label, "pSearchApps") & " autocomplete=""off""/></div>" &
                "    <Table id='kycDTrans' Class=""cell-valignMiddle"">" &
                "        <thead>" &
                "            <th Class="" d-none d-sm-table-cell"">Date</th>" &
                "            <th Class="" text-left"">User</th>" &
                "            <th Class="" text-left"">Company</th>" &
                "            <th Class="" text-left d-none d-lg-table-cell"">Activity</th>" &
                "            <th Class="" text-left"">Risk</th>" &
                "            <th Class="" text-left d-none d-lg-table-cell"">Created</th>" &
                "            <th Class="" text-left d-none d-lg-table-cell"">Country</th>" &
                "            <th Class="" text-left d-none d-lg-table-cell"">Status</th>" &
                "            <th Class=""action""></th>" &
                "        </thead>" &
                "        <tbody>")

            For Each R As DataRow In DT.Rows
                Dim status As String
                If Common.ConvertDate(R("approveDate")) > Common.ConvertDate(R("submitDate")) Then
                    status = "Approved"
                ElseIf Common.ConvertDate(R("rejectDate")) > Common.ConvertDate(R("submitDate")) Then
                    status = "Rejected"
                Else
                    status = "Pending"
                End If

                Dim company As String = R("legalname").ToString
                If company = "" Then
                    If U.SuperUser Then
                        company = R("name")
                    Else
                        company = "--"
                    End If
                End If


                html.Append(
                    "<tr Class=""gridRow"" onclick=""gridToggleRow(this)"" data-uid='" & R("userID") & "' data-kycid='" & R("id") & "' data-cid='" & R("customerID") & "'>
                            <td class='kyci_date'>" & Common.ConvertDate(R("createDate")).ToShortDateString & "</td>
                            <td Class=""kyci_user text-left"">" & R("fname").ToString & " " & R("lname").ToString & "</td>
                            <td Class=""kyci_company text-left"">" & company & "</td>
                            <td class='kyci_act text-left d-none d-lg-table-cell'>
                                <span class='db fs100 nowrap mb-1'>Balance: " & FormatCurrency(Common.ConvertDecimal(R("balance"))) & "</span>
                                <span class='db muted fs90 nowrap mb-1'>30-Day Activity: " & FormatCurrency(Common.ConvertDecimal(R("total30"))) & "</span>
                                <span class='db muted fs90 nowrap'>Lifetime Activity: " & FormatCurrency(Common.ConvertDecimal(R("total"))) & "</span>
                            </td>
                            <td Class=""kyci_risk text-left"">" & If(R("riskScore") < 0, "n/a", R("riskScore")) & "</td>
                            <td class='kyci_created text-left d-none d-lg-table-cell'>" & CDate(R("startDate")).ToShortDateString & "</td>
                            <td class='kyci_country text-left d-none d-lg-table-cell'>" & R("countryCode").ToString & "</td>
                            <td class='kyci_status text-left d-none d-lg-table-cell'>" & status & "</td>
                            <td Class=""action wBtn noContext"">
                                <div class='d-flex'>
                                    <a href='javascript:void(0)' class='btn btn-xs btn-primary' onclick=""expandKYC(this," & R("ID") & "," & R("customerID") & ")"">Details</a>
                                </div>  
                            </td>
                        </tr>")

            Next

            html.Append(
                "        </tbody>
                    </table>
                    </div>")
        End If


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html.ToString)
        Return res

    End Function

    'Public Shared Function Edit(Request As HttpRequestMessage) As HttpResponseMessage
    '    Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params


    '    Dim id As String = ReqParams("id")
    '    Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)

    '    Dim kyc As KYC = SessionBasket.KYC(id)
    '    Dim errors As String = ""

    '    Dim html As New StringBuilder
    '    Dim readonlyMode As String = " readonly='readonly'"

    '    If errors = "" Then
    '        html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
    '    Else
    '        html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
    '    End If
    '    html.Append("<div class='row gEditPopMainRow'>")
    '    html.Append("<div class='col-lg-12 col-sm-12'>")

    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>First Name:</label><div class='col-sm-8'><input type='text' id='txtFname' name='txtFname' class='form-control' " & readonlyMode & " value='" & kyc.FirstName & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Last Name:</label><div class='col-sm-8'><input type='text' id='txtLname' name='txtLname' class='form-control' " & readonlyMode & " value='" & kyc.LastName & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>DOB:</label><div class='col-sm-8'><input type='text' id='txtDOB' name='txtDOB' class='form-control' " & readonlyMode & " value='" & kyc.Dob.ToShortDateString & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>SSN:</label><div class='col-sm-8'><input type='text' id='txtSSN' name='txtSSN' class='form-control' " & readonlyMode & " value='" & kyc.SSN & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Mobile:</label><div class='col-sm-8'><input type='text' id='txtMobile' name='txtMobile' class='form-control' " & readonlyMode & " value='" & kyc.Mobile & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Email:</label><div class='col-sm-8'><input type='text' id='txtEmail' name='txtEmail' class='form-control' " & readonlyMode & " value='" & kyc.EmailAddress & "'/></div></div>")

    '    If kyc.CustomerID > 0 Then
    '        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Business Legal Name:</label><div class='col-sm-8'><input type='text' id='txtLegalName' name='txtLegalName' class='form-control' " & readonlyMode & " value='" & kyc.LegalName & "'/></div></div>")
    '        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>Company Type:</label><div class='col-sm-9'><select id='cboCompanyType' name='cboCompanyType' class='form-control' " & readonlyMode & ">
    '            <option value='1' " & If(kyc.CompanyType = 1, "selected", "") & ">General Partnership</option>
    '            <option value='2' " & If(kyc.CompanyType = 2, "selected", "") & ">For-profit Corporation (Inc)</option>
    '            <option value='3' " & If(kyc.CompanyType = 3, "selected", "") & ">Limited Company</option>
    '            <option value='4' " & If(kyc.CompanyType = 4, "selected", "") & ">Limited Liability Company (LLC)</option>
    '            <option value='5' " & If(kyc.CompanyType = 5, "selected", "") & ">Limited Liability Partnership (LLP)</option>
    '            <option value='6' " & If(kyc.CompanyType = 6, "selected", "") & ">Limited Partnership (LP)</option>
    '            <option value='7' " & If(kyc.CompanyType = 7, "selected", "") & ">Non-profit Corporation</option>
    '            <option value='8' " & If(kyc.CompanyType = 8, "selected", "") & ">Sole Proprietorship</option>
    '            <option value='9' " & If(kyc.CompanyType = 9, "selected", "") & ">Other</option>
    '        </select></div></div>")
    '        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Tax ID:</label><div class='col-sm-8'><input type='text' id='txtTaxID' name='txtTaxID' class='form-control' " & readonlyMode & " value='" & kyc.TaxID & "'/></div></div>")
    '        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Website:</label><div class='col-sm-8'><input type='text' id='txtWebsite' name='txtWebsite' class='form-control' " & readonlyMode & " value='" & kyc.Website & "'/></div></div>")
    '        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Business Established:</label><div class='col-sm-8'><input type='text' id='txtBusinessDate' name='txtBusinessDate' class='form-control' " & readonlyMode & " value='" & kyc.BusinessDate.ToShortDateString & "'/></div></div>")
    '        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>Public Company:</label><div class='col-sm-9'><select id='cboPublicBusiness' name='cboPublicBusiness' class='form-control' " & readonlyMode & ">
    '            <option value='1' " & If(kyc.PublicBusiness = 1, "selected", "") & ">No</option>
    '            <option value='2' " & If(kyc.PublicBusiness = 2, "selected", "") & ">Yes</option>
    '        </select></div></div>")
    '        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Beneficial Owners:</label><div class='col-sm-8'><input type='text' id='txtOwner' name='txtOwner' class='form-control' " & readonlyMode & " value='" & Join(kyc.BeneficialOwners.ToArray, ", ") & "'/></div></div>")
    '    End If

    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Country:</label><div class='col-sm-8'><input type='text' id='cboCountry' name='cboCountry' class='form-control' " & readonlyMode & " value='" & kyc.CountryCode & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Address 1:</label><div class='col-sm-8'><input type='text' id='txtAddress1' name='txtAddress1' class='form-control' " & readonlyMode & " value='" & kyc.Address1 & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Address 2:</label><div class='col-sm-8'><input type='text' id='txtAddress2' name='txtAddress2' class='form-control' " & readonlyMode & " value='" & kyc.Address2 & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>City:</label><div class='col-sm-8'><input type='text' id='txtCity' name='txtCity' class='form-control' " & readonlyMode & " value='" & kyc.City & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>State:</label><div class='col-sm-8'><input type='text' id='cboState' name='cboState' class='form-control' " & readonlyMode & " value='" & kyc.State & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Postal Code:</label><div class='col-sm-8'><input type='text' id='txtPostalCode' name='txtPostalCode' class='form-control' " & readonlyMode & " value='" & kyc.PostalCode & "'/></div></div>")

    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Routing Number:</label><div class='col-sm-8'><input type='text' id='txtRouting' name='txtRouting' class='form-control' " & readonlyMode & " value='" & kyc.BankRoutingNum & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Account Number:</label><div class='col-sm-8'><input type='text' id='txtAccount' name='txtAccount' class='form-control' " & readonlyMode & " value='" & kyc.BankAccountNum & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Account Type:</label><div class='col-sm-9'><select id='cboAccountType' name='cboAccountType' class='form-control' " & readonlyMode & ">
    '            <option value='1' " & If(kyc.BankAccounType = 1, "selected", "") & ">Checking</option>
    '            <option value='2' " & If(kyc.BankAccounType = 2, "selected", "") & ">Saving</option>
    '        </select></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Bank Notes:</label><div class='col-sm-8'><input type='text' id='txtNotes' name='txtNotes' class='form-control' " & readonlyMode & " value='" & kyc.BankNotes & "'/></div></div>")

    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-4 col-form-label'>Documents:</label><div class='col-sm-8'>
    '        <ul>" & Join(kyc.Documents.Select(Function(x) "<li><a href='javascript:void(showDocImage(" & kyc.ID & "," & x.ID & "))'>" & x.typeID.ToString & "</a></li>").ToArray, " ") & "</ul>
    '    </div></div>")

    '    html.Append("</div>") 'end col-lg-6 col-sm-12
    '    html.Append("</div>") 'end gEditPopMainRow


    '    res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
    '    Return res
    'End Function

    Public Shared Function SaveKYCStatus(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim id As Integer = ReqParams("id")
        Dim flag As Integer = ReqParams("flag")
        Dim customerID As Integer = Val(ReqParams("customerID"))
        Dim reason As String = ReqParams("reason")
        Dim removeAll As Boolean = Common.ConvertBoolean(ReqParams("removeAll"))
        Dim rejectReasons As String = ReqParams("chkReject")
        Dim blockCompany As String = ReqParams("blockAccount")
        Dim lockUser As Integer = 0
        Dim lockCustomer As Customer.eActiveStatus = Customer.eActiveStatus.None


        Dim res As HttpResponseMessage
        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500


        Dim kyc As KYC = SessionBasket.KYC(id)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If flag = 1 Then
            kyc.ApproveDate = Now
            lockUser = 0
            Notifications.SendUserKYCNotification(kyc.ID, "approve")
        ElseIf flag = 2 Then
            If String.IsNullOrEmpty(rejectReasons) Then
                Dim errors As New List(Of DataItem)
                errors.Add(New DataItem With {.ID = "chkReject", .Value = "Reject Reason required"})

                res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
                res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
                Return res
            End If

            kyc.RejectDate = Now
            kyc.ApproveDate = #1/1/2000#

            Dim rows As DataRow() = SessionBasket.KYCRejectReasons.Select("id in (" & rejectReasons & ")")
            If rows.Where(Function(x) Common.ConvertBoolean(x.Item("lockAccount")) = True).Count > 0 Then
                lockCustomer = Customer.eActiveStatus.Locked
            Else
                lockCustomer = Customer.eActiveStatus.ViewOnly
            End If


            If blockCompany = "1" OrElse lockCustomer = Customer.eActiveStatus.Locked Then
                kyc.RejectMessage = "Application was rejected. Please contact us for further assistance"
                kyc.RejectRequest = ""
                lockUser = 2

                Notifications.SendUserKYCNotification(kyc.ID, "block")
            Else
                kyc.RejectMessage = "Application contains following error(s)"
                kyc.RejectRequest = rejectReasons
                lockUser = 1

                Notifications.SendUserKYCNotification(kyc.ID, "reject")
            End If

            If removeAll Then
                For Each Doc As KYCdoc In kyc.Documents
                    Doc.Save(CN, kyc.ID, True)
                Next
            End If
        ElseIf flag = 3 Then
            kyc.ApproveDate = #1/1/2000#
            kyc.RejectDate = #1/1/2000#
            kyc.SubmitDate = #1/1/2000#
            kyc.RejectMessage = ""
            kyc.RejectRequest = ""
            lockUser = 0

            If kyc.ApplicantID <> "" Then
                Dim appToken = ConfigurationManager.AppSettings.Item("sumSubToken")
                Dim appSecret = ConfigurationManager.AppSettings.Item("subSubSecret")
                Dim sumSubClient As SumSub.SumSubClient = New SumSub.SumSubClient(appToken, appSecret, ("0" = ConfigurationManager.AppSettings.Item("sumSubEnv")))
                sumSubClient.ResetApplicant(kyc.ApplicantID)
            End If

            Notifications.SendUserKYCNotification(kyc.ID, "reset")
        End If
        kyc.Save(CN, lockUser, lockCustomer)
        SessionBasket.KYC(kyc.ID) = kyc

        res = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function


    Public Shared Function ProcessUploads(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim KYC As KYC = SessionBasket.KYC(ReqParams("id"))
        Dim docType As String = ReqParams("doc")
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim errors As New List(Of DataItem)
        Dim err As Boolean = False

        For Each key As String In Web.HttpContext.Current.Request.Files.AllKeys
            Dim File As HttpPostedFile = Web.HttpContext.Current.Request.Files(key)
            If File IsNot Nothing Then
                If File.ContentLength > 5 * (1024 * 1024) Then
                    errors.Add(New DataItem With {.ID = File.FileName, .Value = "File cannot exceed 5mb"})
                    err = True
                End If
                If docType = "" Then
                    errors.Add(New DataItem With {.ID = File.FileName, .Value = "Document Type is required"})
                    err = True
                End If
                Select Case IO.Path.GetExtension(File.FileName).ToLower
                    Case ".jpeg", ".jpg", ".jpe", ".bmp", ".gif", ".png", ".tif", ".tiff", ".webp"
                        'good
                    Case Else
                        errors.Add(New DataItem With {.ID = File.FileName, .Value = "Invalid file. Please upload image"})
                        err = True
                End Select

                Dim m_Bytes As Byte()
                Using helper As New IO.MemoryStream
                    File.InputStream.CopyTo(helper)
                    m_Bytes = helper.ToArray
                End Using

                Dim doc As New KYCdoc With {.ID = (KYC.Documents.Count + 1) * -1,
                                            .typeID = docType,
                                            .Filename = File.FileName}
                doc.SetImage(m_Bytes)
                doc.IsDirty = False

                KYC.Documents.Add(doc)

                errors.Add(New DataItem With {.ID = File.FileName, .Value = ""})
            End If
        Next
        KYC.Save(CN)
        SessionBasket.KYC(KYC.ID) = KYC


        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(If(err = False, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function VerifyStart(KYCid As Long, Flag As String) As Boolean
        Dim KYC As KYC = SessionBasket.KYC(KYCid)
        Dim sent As Boolean = False
        KYC.GenerateVerificationCode(False)
        SessionBasket.KYC(KYCid) = KYC

        'If HttpContext.Current.Request.IsLocal Then
        '    IO.File.WriteAllText("c:\log\devtest.txt", "")
        'End If


        If Flag = "emailphone" OrElse Flag = "email" OrElse Flag = "emailphonequestions" OrElse Flag = "2faemailphone" OrElse Flag = "2faemailphonequestions" Then
            Dim Theme As Theme = SessionBasket.CurrentTheme("")
            Dim securityCode As String = ""
            If SessionBasket.CurrentVisitor.User IsNot Nothing Then
                securityCode = SessionBasket.CurrentVisitor.User.emailSecurityCode
            End If

            Theme.SendEmail(KYC.EmailAddress, "Verification Code", "<p>Your verification Code Is " & KYC.EmailVerificationCode & "</p><p>Above code Is valid For 5 minutes</p><p>If you didn't request this code please contact us</p>", securityCode)
            'If HttpContext.Current.Request.IsLocal Then
            '    IO.File.AppendAllText("c:\log\devtest.txt", "Email code: " & KYC.EmailVerificationCode & vbCrLf)
            'Else
            '    Theme.SendEmail(KYC.EmailAddress, "Verification Code", "<p>Your verification Code Is " & KYC.EmailVerificationCode & "</p><p>Above code Is valid For 5 minutes</p><p>If you didn't request this code please contact us</p>", securityCode)
            'End If

            sent = True
        End If
        If Flag = "emailphone" OrElse Flag = "phone" OrElse Flag = "emailphonequestions" OrElse Flag = "2faemailphone" OrElse Flag = "2faemailphonequestions" Then
            Dim Theme As Theme = SessionBasket.CurrentTheme("")
            Dim countryR As DataRow
            Try
                countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & KYC.MobileCountryCode & "'")(0)
            Catch ex As Exception
                Throw New Exception("invalid phone country")
            End Try
            'If HttpContext.Current.Request.IsLocal Then
            '    IO.File.AppendAllText("c:\log\devtest.txt", "SMS code: " & KYC.MobileVerificationCode & vbCrLf)
            'Else
            '    Theme.SendSMS("+" & countryR("countryPhoneCode") & KYC.Mobile, "Your verification Code is " & KYC.MobileVerificationCode & "." & vbCrLf & "Code is valid for 5 minutes")
            'End If
            Theme.SendSMS("+" & countryR("countryPhoneCode") & KYC.Mobile, "Your verification Code is " & KYC.MobileVerificationCode & "." & vbCrLf & "Code is valid for 5 minutes")
            sent = True
        End If

        Return sent
    End Function

    Public Shared Function VerifyStart(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim flag As String = ReqParams("flag")
        Dim user As User = SessionBasket.CurrentVisitor.User

        Dim kycID As Integer = Val(ReqParams("id"))
        If kycID = 0 Then
            kycID = user.KYCid
        End If

        Dim KYC As KYC = SessionBasket.KYC(kycID)

        If KYC IsNot Nothing AndAlso
                (KYC.ID < 0 OrElse (user IsNot Nothing AndAlso KYC.UserID = user.ID)) AndAlso
                VerifyStart(kycID, ReqParams("flag")) Then

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            If flag = "emailphone" OrElse flag = "phone" OrElse flag = "2faemailphone" Then
                res.Content = New StringContent(KYC.Mobile)
            ElseIf flag = "emailphonequestions" OrElse flag = "2faemailphonequestions" Then
                If KYC.UserID = user.ID Then
                    Dim questions As List(Of DataItem) = user.SecretQuestions
                    Dim output As New List(Of String)

                    output.Add(SessionBasket.SecretQuestions(1).FirstOrDefault(Function(x) x.Key = questions(0).ID).Value)
                    output.Add(SessionBasket.SecretQuestions(2).FirstOrDefault(Function(x) x.Key = questions(1).ID).Value)
                    output.Add(SessionBasket.SecretQuestions(3).FirstOrDefault(Function(x) x.Key = questions(2).ID).Value)

                    Dim js As New Script.Serialization.JavaScriptSerializer()
                    js.RecursionLimit = 500

                    res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
                Else
                    res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
                End If
            End If
            Return res
        Else
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            Return res
        End If
    End Function

    Public Shared Function VerifyValidate(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim U As User = SessionBasket.CurrentVisitor.User

        Dim kycID As Integer = Val(ReqParams("id"))
        If kycID = 0 Then
            kycID = U.KYCid
        End If

        Dim res As HttpResponseMessage

        If kycID = 0 Then
            res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            Return res
        End If

        Dim KYC As KYC = SessionBasket.KYC(kycID)

        'Select Case ReqParams("action")
        'Case "resetQ"
        '    If KYC.EmailVerificationCode = ReqParams("txtEmail") AndAlso KYC.MobileVerificationCode = ReqParams("txtSMS") AndAlso KYC.VerificationDate.AddMinutes(5) > Now AndAlso SessionBasket.TwoFA(ReqParams("txtToken")).Count = 0 Then
        '        U.SecretQuestions = Nothing

        '        Dim params As New List(Of SqlParameter)
        '        params.Add(New SqlParameter("@operatorUserID", KYC.UserID))
        '        params.Add(New SqlParameter("@customerID", 0))
        '        params.Add(New SqlParameter("@id", KYC.UserID))
        '        params.Add(New SqlParameter("@username", U.Username))
        '        params.Add(New SqlParameter("@secretQuestionsID", U.SecretQuestionsID))

        '        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        '        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        '        SessionBasket.CurrentVisitor.IsDirty = True
        '        SessionBasket.Visitor = SessionBasket.Visitor
        '    Else
        '        res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        '        Return res
        '    End If
        'Case "reset2fa"
        '    If KYC.EmailVerificationCode = ReqParams("txtEmail") AndAlso KYC.MobileVerificationCode = ReqParams("txtSMS") AndAlso KYC.VerificationDate.AddMinutes(5) > Now Then
        '        If U.SecretQuestions(0).Value.ToLower.Trim = ReqParams("txtQ1").ToLower.Trim AndAlso
        '            U.SecretQuestions(1).Value.ToLower.Trim = ReqParams("txtQ2").ToLower.Trim AndAlso
        '            U.SecretQuestions(2).Value.ToLower.Trim = ReqParams("txtQ3").ToLower.Trim Then

        '            Dim params As New List(Of SqlParameter)
        '            params.Add(New SqlParameter("@operatorUserID", SessionBasket.CurrentVisitor.User.ID))
        '            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        '            params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.User.ID))
        '            params.Add(New SqlParameter("@twoFactorKeyID", ""))

        '            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        '            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        '            If SessionBasket.CurrentVisitor.User.TwoFactorKeyID <> "" Then
        '                Dim vault As New DataManager(Nothing) With {
        '                  .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
        '                  .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
        '                  .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
        '                vault.RemoveData(New StorageKey(SessionBasket.CurrentVisitor.User.TwoFactorKeyID))
        '            End If

        '            SessionBasket.CurrentVisitor.User.TwoFactorKeyID = ""
        '            SessionBasket.CurrentVisitor.IsDirty = True
        '            SessionBasket.Visitor = SessionBasket.Visitor

        '            Notifications.SendUserNotification("2fa")

        '        Else
        '            res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        '            Return res
        '        End If
        '    Else
        '        res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        '        Return res
        '    End If
        'Case "accountsExport"
        '    If KYC.EmailVerificationCode = ReqParams("txtEmail") AndAlso KYC.MobileVerificationCode = ReqParams("txtSMS") AndAlso KYC.VerificationDate.AddMinutes(5) > Now AndAlso SessionBasket.TwoFA(ReqParams("txtToken")).Count = 0 Then
        '        If U.SecretQuestions(0).Value.ToLower.Trim = ReqParams("txtQ1").ToLower.Trim AndAlso
        '            U.SecretQuestions(1).Value.ToLower.Trim = ReqParams("txtQ2").ToLower.Trim AndAlso
        '            U.SecretQuestions(2).Value.ToLower.Trim = ReqParams("txtQ3").ToLower.Trim Then

        '            Return siteAccounts.Export(Request)
        '        Else
        '            res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        '            Return res
        '        End If
        '    Else
        '        res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        '        Return res
        '    End If

        '    Case Else  'registration kyc verification

        'End Select

        Dim code As String = ReqParams("code")
        Dim flag As String = ReqParams("flag")

        Dim params As New List(Of SqlParameter)

        If flag = "emailphone" OrElse flag = "email" Then
            If KYC.EmailVerificationCode = code AndAlso KYC.VerificationDate.AddMinutes(5) > Now Then
                params.Add(New SqlParameter("@emailAddressVerified", 1))
                KYC.EmailVerified = 1
                If U IsNot Nothing Then U.EmailVerified = True
            Else
                res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
                Return res
            End If
        End If
        If flag = "emailphone" OrElse flag = "phone" Then
            If KYC.MobileVerificationCode = code AndAlso KYC.VerificationDate.AddMinutes(5) > Now Then
                params.Add(New SqlParameter("@phoneMobileVerified", 1))
                KYC.MobileVerified = 1
                If U IsNot Nothing Then U.MobileVerified = True
            Else
                res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
                Return res
            End If
        End If

        params.Add(New SqlParameter("@operatorUserID", KYC.UserID))
        params.Add(New SqlParameter("@customerID", 0))
        params.Add(New SqlParameter("@id", KYC.UserID))

        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        SessionBasket.KYC(ReqParams("id")) = KYC
        If U IsNot Nothing Then
            SessionBasket.CurrentVisitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.CurrentVisitor
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        res = Request.CreateResponse(Net.HttpStatusCode.OK)
        If KYC IsNot Nothing Then
            res.Content = New StringContent(KYC.Mobile)
        End If
        Return res

    End Function

    Public Shared Function CountryStates(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim R As DataRow = SessionBasket.Countries.Tables(0).Select("countryCode='" & ReqParams("code") & "'")(0)

        Dim list As List(Of DataItem) = R.GetChildRows("States").Select(Function(x) New DataItem() With {.ID = x("abbr").ToString.Replace("XX", ""), .Value = If(x("state").ToString = "", x("abbr").ToString, x("state").ToString.Replace("XX", "None"))}).ToList

        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(js.Serialize(list), Encoding.UTF8, "application/json")
        Return res
    End Function

    'Public Shared Function RejectPrepare(Request As HttpRequestMessage) As HttpResponseMessage
    '    Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

    '    Dim id As String = ReqParams("id")
    '    Dim i As Integer = 0
    '    Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)

    '    Dim kyc As KYC = SessionBasket.KYC(id)

    '    Dim html As New StringBuilder
    '    Dim readonlyMode As String = " readonly='readonly'"

    '    html.Append("<div class='row gEditPopMainRow'>")
    '    html.Append("<div class='col-lg-12 col-sm-12'>")

    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>User:</label><div class='col-sm-9'><input type='text' id='txtUser' name='txtLname' class='form-control' " & readonlyMode & " value='" & kyc.LastName & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>Company:</label><div class='col-sm-9'><input type='text' id='txtUser' name='txtLname' class='form-control' " & readonlyMode & " value='" & kyc.FirstName & "'/></div></div>")
    '    html.Append("<div class='fg mb-3 row rowSeparatorTitle'><span>Reject Reasons</span></div>")
    '    html.Append("<div class='fg mb-3 row'><div class='col-12 columns-count2'>")
    '    For Each item In SessionBasket.KYCRejectReasons
    '        i += 1
    '        html.Append("<div class='custom-checkbox mb-2'><input type='checkbox' id='chk" & i & "' name='chkReject' value='" & item.Key & "'/><label for='chk" & item.Key & "'></label>" & item.Value & "</div>")
    '    Next
    '    html.Append("</div></div>") 'end reason col-12

    '    html.Append("</div>") 'end col-lg-6 col-sm-12
    '    html.Append("</div>") 'end gEditPopMainRow

    '    res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
    '    Return res
    'End Function

    Public Shared Function Details(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim id As String = ReqParams("id")
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)

        Dim kyc As KYC = SessionBasket.KYC(id)
        Dim customerID As Integer = kyc.CustomerID
        Dim customerName As String = ""
        If customerID = 0 Then
            customerID = Val(ReqParams("customerID"))
        End If
        If customerID = 0 Then
            Return Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        End If

        customerName = kyc.CustomerLookup(customerID).name

        Dim MasterUserKyc As KYC = Nothing
        If kyc.MasterUserKycID > 0 Then
            MasterUserKyc = SessionBasket.KYC(kyc.MasterUserKycID)
        End If

        Dim appToken = ConfigurationManager.AppSettings.Item("sumSubToken")
        Dim appSecret = ConfigurationManager.AppSettings.Item("subSubSecret")
        Dim sumSubClient As SumSub.SumSubClient = New SumSub.SumSubClient(appToken, appSecret, ("0" = ConfigurationManager.AppSettings.Item("sumSubEnv")))

        Dim docs As SumSub.Models.RequiredIdDocsStatus = Nothing
        Dim applicant As SumSub.Models.Applicant = Nothing
        Try
            docs = sumSubClient.GetApplicantStatus(kyc.ApplicantID)
            If docs IsNot Nothing AndAlso ((docs.SELFIE IsNot Nothing AndAlso docs.SELFIE.imageIds.Count > 0) OrElse (docs.IDENTITY IsNot Nothing AndAlso docs.IDENTITY.imageIds.Count > 0)) Then
                applicant = sumSubClient.GetApplicantData(kyc.ApplicantID)
            End If
        Catch ex As Exception
            Debug.Print("applicant not found")
        End Try

        Dim html As New StringBuilder
        Dim readonlyMode As String = " readonly='readonly'"
        Dim sumSubURL As String = If(ConfigurationManager.AppSettings.Item("sumSubEnv") = 0, SumSub.SumSubClient._sumsubTestBaseUrl, SumSub.SumSubClient._sumsubProductionBaseUrl)

        html.Append("<div class='kycDetails_p_hdr bg-white ss'>")
        html.Append("   <div class='w100 dt p10 pl20 pr20 pb0 mb-1'>")
        html.Append("       <span class='fs120 t-6'>Account Details  |  <span class='fs80 t-4'>" & kyc.FirstName & " " & kyc.LastName & ", " & customerName & "</span></span>")
        html.Append("       <a href='javascript:void(0)' onclick='overlayBoxClose()' class='fr text-default'></a>")
        html.Append("   </div>")
        html.Append("   <div class='df flex-sb flex-wrap p10 pl20 pr20'>")
        html.Append("   <div class=""switch_tabs st_flr wa"">")
        html.Append("       <a class=""switch_tab " & If(ReqParams("trans") = "", " active ", "") & """ data-id=""kyc-account"">Account</a>")
        html.Append("       <a class=""switch_tab"" data-id=""kyc-user"">User</a>")
        html.Append("       <a class=""switch_tab"" data-id=""kyc-rules"">Rules</a>")
        html.Append("       <a class=""switch_tab"" data-id=""kyc-alerts"">Alerts</a>")
        html.Append("       <a class=""switch_tab"" " & If(ReqParams("trans") <> "", " active ", "") & " data-id=""kyc-transactions"" data-switchrun=""kycDetailsTransSearch(" & customerID & ")"">Transactions</a>")
        html.Append("   </div>") 'end switch_tabs
        html.Append("   <div class='fr cr kycDetActionSelectBtns'>")
        html.Append("       <a href='javascript:void(0)' onclick='kycReset(" & customerID & ", " & kyc.ID & ")' class='btn btn-default round'>Reset</a>")
        html.Append("       <a href='javascript:void(0)' onclick='kycApprove(" & customerID & ", " & kyc.ID & ")' class='btn btn-success round'>Approve</a>")
        html.Append("       <a href='javascript:void(0)' onclick='kycDetailReject(this)' class='btn btn-danger round'>Reject</a>")
        html.Append("       <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-primary black round wire'>Cancel</a>")
        html.Append("       <span class='kycDet_rej_pointer fr dn' onclick='kycDetRejScrnClose(this)'><svg class='icon-angle-double-down r270 svg-25'><use xlink:href='ui/assets/content/icons/icons.svg#icon-angle-double-down'></use></svg></span>")
        html.Append("   </div>")
        html.Append("   </div>") 'end df
        html.Append("</div>") 'end kycDetails_p_hdr

        html.Append("<div class='kycView_w p20'>")
        html.Append("<div class=""switch_tabs_component mt0 mb0"">")
        html.Append("<div class=""switch_tabs_content mt0 mb0"">")
        html.Append("<div id=""kyc-user"" class=""switch_tab_box" & If(customerID = 0, " active", "") & """>")
        html.Append("   <div class='row'>")
        html.Append("       <div class='col col-12 col-md-6 col-lg-6'>")
        html.Append("           <div class='kyc_catbox borderRadius shadow_s p25 bg-white'>")
        html.Append("               <h5 class='fs100 t-6 db w100 mb-4''>User Information</h5>")
        html.Append("               <div class='dcolumns-count2 mb-3'>")
        html.Append("                   <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>First Name:</label><input type='text' id='txtFname' name='txtFname' class='form-control' " & readonlyMode & " value='" & kyc.FirstName & "'/> </div>")
        html.Append("                   <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Last Name:</label><input type='text' id='txtLname' name='txtLname' class='form-control' " & readonlyMode & " value='" & kyc.LastName & "'/> </div>")
        html.Append("                   <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>DOB:</label><input type='text' id='txtDOB' name='txtDOB' class='form-control' " & readonlyMode & " value=''" & kyc.Dob.ToShortDateString & "'/> </div>")
        html.Append("                   <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>SSN:</label><input type='text' id='txtSSN' name='txtSSN' class='form-control' " & readonlyMode & " value='" & kyc.SSN & "'/> </div>")
        html.Append("                   <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Mobile:</label><input type='text' id='txtMobile' name='txtMobile' class='form-control' " & readonlyMode & " value='" & kyc.Mobile & "'/> </div>")
        html.Append("                   <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Email:</label><input type='text' id='txtEmail' name='txtEmail' class='form-control' " & readonlyMode & " value='" & kyc.EmailAddress & "'/> </div>")
        html.Append("                   <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Occupation:</label><input type='text' id='txtOccupation' name='txtOccupation' class='form-control' " & readonlyMode & " value='" & kyc.Occupation & "'/> </div>")
        html.Append("                   <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Gross Income:</label><input type='text' id='txtGross' name='txtGross' class='form-control' " & readonlyMode & " value='" & kyc.GrossIncome & "'/> </div>")
        html.Append("                   <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Source of Income:</label><input type='text' id='txtIncomeSource' name='txtIncomeSource' class='form-control' " & readonlyMode & " value='" & kyc.IncomeSourceText & "'/> </div>")
        If MasterUserKyc IsNot Nothing Then
            html.Append("               <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Address</label><textarea name='txtAddress' cols='40' rows='4' class='form-control' " & readonlyMode & ">" & MasterUserKyc.Address1 & LTrim(" " & MasterUserKyc.Address2) & vbCrLf & MasterUserKyc.City & ", " & MasterUserKyc.State & " " & MasterUserKyc.PostalCode & vbCrLf & MasterUserKyc.CountryCode & "</textarea> </div>")
        Else
            html.Append("               <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Address</label><textarea name='txtAddress' cols='40' rows='4' class='form-control' " & readonlyMode & ">" & kyc.Address1 & LTrim(" " & kyc.Address2) & vbCrLf & kyc.City & ", " & kyc.State & " " & kyc.PostalCode & vbCrLf & kyc.CountryCode & "</textarea> </div>")
        End If
        html.Append("               </div>") 'end dcolumns-count2
        html.Append("               <a href='" & sumSubURL & "/checkus/#/applicant/" & kyc.ApplicantID & "/basicInfo?clientId=chimpion.io' target='_blank' class='btn btn-primary btn-sm btn-w2 AlignRight'>Open Sumsub</a>")
        html.Append("           </div>") 'end kyc_catbox
        html.Append("       </div>")
        html.Append("       <div class='col col-12 col-md-6 col-lg-6'>")

        If applicant IsNot Nothing AndAlso applicant.Review IsNot Nothing Then
            html.Append("       <div class='kyc_catbox kyc_usr_rs borderRadius shadow_s p25 bg-white mb-4'>")
            html.Append("       <h5 class='fs100 t-6 db w100 mb-4''>Summary</h5>")
            html.Append("       <table class='styled tiny pl0 pr0 no-h'>")
            html.Append("       <tr>")
            Dim statusLight As String
            Try
                statusLight = applicant.Review.ReviewResult.ReviewAnswer.ToLower
            Catch ex As Exception
                statusLight = "unknown"
            End Try
            html.Append("           <td class='w10 nowrap'>Review Status:</td><td> " & If(statusLight = "red", "<svg class='icon-exclamation-triangle svg-16 text-danger'><use xlink:href='ui/assets/content/icons/icons.svg#icon-exclamation-triangle'></use></svg>", If(statusLight = "yellow", "<svg class='icon-exclamation-triangle svg-16 text-warning'><use xlink:href='ui/assets/content/icons/icons.svg#icon-exclamation-triangle'></use></svg>", "<svg class='icon-check svg-16 text-success'><use xlink:href='ui/assets/content/icons/icons.svg#icon-check'></use></svg>")) & " </td>")
            html.Append("       </tr>")
            html.Append("       <tr>")
            html.Append("           <td class='w10 nowrap'>Review Date:</td><td>" & applicant.Review.CreateDate & "</td>")
            html.Append("       <tr>")
            html.Append("           <td class='w10 nowrap'>Review Type:</td><td>" & If(applicant.Review.AutoChecked, "Auto", "Manual") & "</td>")
            html.Append("       </tr>")
            html.Append("       </table>")
            html.Append("       </div>") 'end kyc_catbox
        End If

        If applicant IsNot Nothing AndAlso applicant.ApplicantRiskLevel IsNot Nothing Then
            html.Append("           <div class='kyc_catbox kyc_usr_riskbeh borderRadius shadow_s bg-white mb-4'>")
            html.Append("           <h5 onclick='toggleActive(this, ""-1"")' data-ta-arrow class='fs100 t-6 db w100 p25 borderRadius " & If(applicant.ApplicantRiskLevel.RiskScoreInfo.Answer.ToLower = "red", "bg-danger bg-danger-text", If(applicant.ApplicantRiskLevel.RiskScoreInfo.Answer.ToLower = "yellow", "bg-warning bg-warning-text", "bg-success bg-success-text")) & "'>Behavioral Risk (" & applicant.ApplicantRiskLevel.RiskLevel & ") <span class='fr cr fs90 t-4'>Last Check: " & applicant.ApplicantRiskLevel.RiskScoreInfo.ModifiedAt.ToShortDateString & "</span></h5>")
            html.Append("<div class='kyc_usr_riskb p25'>")
            For Each item In applicant.ApplicantRiskLevel.RiskScoreInfo.RiskScoreItems
                Dim statusLight As String = "<svg class='icon-exclamation-triangle svg-14 text-danger me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-exclamation-triangle'></use></svg>"
                If item.Answer.ToLower = "green" Then
                    statusLight = "<svg class='icon-check svg-14 text-success me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-check'></use></svg>"
                End If
                html.Append("<span class='db bg-lightgrey borderRadius mb-2 p5 px-3 tt-c'>" & statusLight & " " & item.Category & "</span>")
            Next
            html.Append("</div>") 'end kyc_usr_riskb
            html.Append("           </div>") 'end kyc_catbox
        End If

        html.Append("           <div class='kyc_catbox kyc_userd_w borderRadius shadow_s p25 bg-white mb-4'>")
        html.Append("           <h5 class='fs100 t-6 db w100 mb-4''>User Documents</h5>")
        If applicant Is Nothing Then
            html.Append("               <img src='https://support.kraken.com/hc/article_attachments/360002652566/ID-good-01.png' />")
        Else
            Dim imgc As Integer = 0

            html.Append("<div class='kyc_usr_img_w'>")
            For Each item In docs.AllDocs
                For Each id In item.Value.imageIds
                    Dim result = item.Value.imageReviewResults(id)
                    Dim img = sumSubClient.GettingDocumentImages(applicant.InspectionId, id)
                    imgc += 1
                    If imgc = 4 Then
                        html.Append("<div class='flex-break'></div>")
                        imgc = 0
                    End If

                    html.Append("<div class='kyc_usr_img_b " & If(result.ReviewAnswer.ToLower = "red", "rejected", "") & "' data-src='data:" & img.Mime & ";base64, " & img.Content & "'>
                                    <span class='" & If(result.ReviewAnswer.ToLower = "red", "bg-danger", "") & "'>" & item.Key & "</span>
                                    <div class='kyc_usr_img' style='background-image:url(""data:" & img.Mime & ";base64, " & img.Content & """);'></div>
                                    <div>   <span class='db fs80'>Type: " & item.Value.idDocType.ToUpper & "</span> <span class='db fs80'>Country: " & item.Value.country & "</span>
                                    " & If(result.RejectLabels IsNot Nothing, "<span class='db fs80' data-tooltip=""" & If(result.RejectLabels IsNot Nothing, Join(result.RejectLabels.Select(Function(x) "<span class='db fs90 mb-1'>" & x & "</span>").ToArray, " "), "") & """>Issues: <svg class='icon-commenting-o svg-14 mt--1 p-r'><use xlink:href='ui/assets/content/icons/icons.svg#icon-commenting-o'></use></svg></span>", "") & "
                                    </div>
                                </div>")
                Next
            Next
            html.Append("   </div>") 'end kyc_usr_img_w
        End If
        html.Append("           </div>") 'end kyc_catbox

        html.Append("       </div>") 'end col
        html.Append("   </div>") 'end row
        html.Append("</div>") 'end kyc-user
        html.Append("<div id=""kyc-account"" class=""switch_tab_box" & If(customerID > 0, " active", "") & """>")
        html.Append("   <div class='row'>")
        html.Append("       <div class='col col-12 col-md-7'>")
        html.Append("           <div class='kyc_catbox borderRadius shadow_s p25 bg-white'>")
        html.Append("           <h5 class='fs100 t-6 db w100 mb-4''>Account Information</h5>")
        html.Append("           <div class='dcolumns-count2'>")
        html.Append("           <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Status:</label>
                                        <select class='form-select' onchange='kycStatus(" & customerID & ",this)'>
                                            <option value='1' " & If(kyc.CustomerLookup(customerID).activeStatus = "1", " selected ", "") & ">Active</option>
                                            <option value='2' " & If(kyc.CustomerLookup(customerID).activeStatus = "2", " selected ", "") & ">Locked</option>
                                            <option value='3' " & If(kyc.CustomerLookup(customerID).activeStatus = "3", " selected ", "") & ">View Only</option>
                                        </select>
                                </div>")
        html.Append("           <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Tier:</label>
                                        <select class='form-select' onchange='kycTier(" & customerID & ",this)'>
                                            <option value='1' " & If(kyc.CustomerLookup(customerID).tierID = "1", " selected ", "") & ">Tier 1 - Single:100 / Daily:100 / Annual:500</option>
                                            <option value='2' " & If(kyc.CustomerLookup(customerID).tierID = "2", " selected ", "") & ">Tier 2 - Single:1000 / Daily:1000 / Annual:10000</option>
                                            <option value='3' " & If(kyc.CustomerLookup(customerID).tierID = "3", " selected ", "") & ">Tier 3 - Single:1000 / Daily:10000 / Annual:500000</option>
                                            <option value='4' " & If(kyc.CustomerLookup(customerID).tierID = "4", " selected ", "") & ">Tier 4 - Daily:100000 / Annual:5000000</option>
                                            <option value='5' " & If(kyc.CustomerLookup(customerID).tierID = "5", " selected ", "") & ">Tier 5 - Annual:10000000</option>
                                        </select>
                                </div>")
        html.Append("           <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Purpose of This Account:</label><input type='text' id='txtAccountPurpose' name='txtAccountPurpose' class='form-control' " & readonlyMode & " value='" & kyc.AccountPurposeText & "'/> </div>")
        html.Append("           <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Monthly Deposits:</label><input type='text' id='txtDepositNumber' name='txtDepositNumber' class='form-control' " & readonlyMode & " value='" & kyc.DepositNumberText & "'/> </div>")
        html.Append("           <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Deposit Volumne:</label><input type='text' id='txtDepositVolume' name='txtDepositVolume' class='form-control' " & readonlyMode & " value='" & kyc.DepositVolumeText & "'/> </div>")
        html.Append("           <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Monthly Withdrawals:</label><input type='text' id='txtWithdrawNumber' name='txtWithdrawNumber' class='form-control' " & readonlyMode & " value='" & kyc.WithdrawNumberText & "'/> </div>")
        html.Append("           <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Withdraw Volumne:</label><input type='text' id='txtWithdrawVolume' name='txtWithdrawVolume' class='form-control' " & readonlyMode & " value='" & kyc.WithdrawVolumeText & "'/> </div>")
        If kyc.BusinessAccountType > 0 Then
            html.Append("       <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Legal Name:</label><input type='text' id='txtLegalName' name='txtLegalName' class='form-control' " & readonlyMode & " value='" & kyc.LegalName & "'/> </div>")
            html.Append("       <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Company Type:</label><input type='text' id='txtCompanyType' name='txtCompanyType' class='form-control' " & readonlyMode & " value='" & kyc.CompanyTypeText & "'/> </div>")
            html.Append("       <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Tax ID:</label><input type='text' id='txtTaxID' name='txtTaxID' class='form-control' " & readonlyMode & " value='" & kyc.TaxID & "'/> </div>")
            html.Append("       <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Business Date:</label><input type='text' id='txtBusinessDate' name='txtBusinessDate' class='form-control' " & readonlyMode & " value='" & kyc.BusinessDate.ToShortDateString & "'/> </div>")
            html.Append("       <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Public Company:</label><input type='text' id='txtPublicBusiness' name='txtPublicBusiness' class='form-control' " & readonlyMode & " value='" & kyc.PublicBusiness & "'/> </div>")
            html.Append("       <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Website:</label><input type='text' id='txtWebsite' name='txtWebsite' class='form-control' " & readonlyMode & " value='" & kyc.Website & "'/> </div>")
            html.Append("       <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Benefitiaries:</label><input type='text' id='txtOwner' name='txtOwner' class='form-control' " & readonlyMode & " value='" & Join(kyc.BeneficialOwners.ToArray, ",") & "'/> </div>")
            html.Append("       <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Address</label><textarea name='txtAddressBus' cols='40' rows='4' class='form-control' " & readonlyMode & ">" & kyc.Address1 & LTrim(" " & kyc.Address2) & vbCrLf & kyc.City & ", " & kyc.State & " " & kyc.PostalCode & vbCrLf & kyc.CountryCode & "</textarea> </div>")
            html.Append("       <div class='fg mb-3 tiny'> <Label Class='col-form-label muted t-6'>Operating Address:</label><input type='text' id='txtAddressOper' name='txtAddressOper' class='form-control' " & readonlyMode & " value='" & kyc.OperatingAddress & "'/> </div>")
        End If
        html.Append("           </div>") 'end dcolumns-count2
        html.Append("       </div>") 'end kyc_catbox
        html.Append("       </div>")
        html.Append("       <div class='col col-12 col-md-5'>")
        html.Append("           <div class='kyc_catbox kyc_userd_w borderRadius shadow_s p25 bg-white'>")
        html.Append("               <h5 class='fs100 t-6 db w100 mb-4''>Account Documents</h5>")
        html.Append("               <ul>" & Join(kyc.Documents.Select(Function(x) "<li id='kdoc-" & kyc.ID & "-" & x.ID & "' class='" & If(x.Verified, "approved", "") & "'>
                                        <a href='javascript:void(showDocImage(" & kyc.ID & "," & x.ID & "))'>" & x.typeID.ToString & "</a>
                                        " & If(x.Verified, "", "
                                        <a href=""javascript:void(0)"" onclick=""kycDocMark(" & kyc.ID & "," & x.ID & ", 1)"">Accept</a>
                                        <a class='text-danger' href=""javascript:void(0)"" onclick=""kycDocMark(" & kyc.ID & "," & x.ID & ", 0)"">Reject</a>")
                                        ).ToArray, " ") & "</ul>")
        html.Append("           </div>")
        html.Append("       </div>")
        html.Append("   </div>")
        html.Append("</div>") 'end kyc-account
        html.Append("<div id=""kyc-rules"" class=""switch_tab_box"">")
        html.Append("   <div class='kyc_catbox borderRadius shadow_s p25 bg-white'>")
        html.Append("       <h5 class='fs100 t-6 db w100 mb-4''>
                                Rules
                                <a href='javascript:void(0)' onclick='kycRulesTglAll(this)' class='link-icon fs90 text-default fr'><svg class='icon-check-square-o'><use xlink:href='ui/assets/content/icons/icons.svg#icon-check-square-o'></use></svg> Toggle All</a>
                            </h5>")
        html.Append("       <div class='dcolumns-count3 tcolumns-count2'>")
        For Each R As DataRow In SessionBasket.MonitorRules.Rows
            html.Append("       <div>")
            html.Append("           <div class='modCheckBox small s l'><input type='checkbox' id='rulesChk" & R("id") & "' name='rulesChk" & R("id") & "' data-id='" & customerID & "' data-rid='" & R("id") & "' onchange='kycRules(" & customerID & ",this, """ & R("id") & """)' value='1'" & If(kyc.WhiteListRules.Exists(Function(x) x.ID = R("id")), "", " checked") & "/><label class='form-label' for='rulesChk" & R("id") & "'>" & R("name") & "</label></div>")
            html.Append("       </div>")
        Next
        html.Append("       </div>") 'end dcolumns-count2
        html.Append("   </div>") 'end kyc_catbox
        html.Append("</div>") 'end kyc-rules
        html.Append("<div id=""kyc-alerts"" class=""switch_tab_box"">")
        html.Append("       <a href='javascript:void(0)' onclick='kycAlertsRevAll()' class='link-icon text-default fr mb-3'><svg class='icon-check-square-o'><use xlink:href='ui/assets/content/icons/icons.svg#icon-check-square-o'></use></svg> Mark Reviewed (All)</a>")
        html.Append("   <div class='grid_regular'>")
        html.Append("   <table class='styled cell-valignMiddle tlf modv2 collapsible wAction'>")
        html.Append("       <thead>")
        html.Append("       <tr>")
        html.Append("           <th>Rule</th>")
        html.Append("           <th>Date</th>")
        html.Append("           <th>Transactions</th>")
        html.Append("           <th>Reviewed</th>")
        html.Append("           <th></th>")
        html.Append("       </tr>")
        html.Append("       </thead>")
        html.Append("       <tbody>")
        If customerID > 0 Then
            For Each rR As DataRow In SessionBasket.MonitorAlerts(customerID).Tables("Rule").Select("", "sort")
                Dim rows As DataRow() = rR.GetChildRows("Transactions")
                If rows.Count > 0 Then
                    html.Append(AlertRow(customerID, rR, rows))
                End If
            Next
            html.Append("  </tbody>")
        End If
        html.Append("   </table>")
        html.Append("   </div>") 'end grid_regular
        html.Append("</div>") 'end kyc-alerts
        html.Append("<div id=""kyc-transactions"" class=""switch_tab_box"">")
        html.Append("<div class='kyc_d_t_s mb-3 fl cb w100'>
	                    <div class='row med'>
		                    <div class='col col-12 col-md-3 mb-3 dmb0'>
				                    <label for='exampleInputEmail1' class='muted t-6 form-label'>Flagged:</label>
				                    <select id='cboFlagged' name='cboFlagged' class='form-select'>
					                    <option value='1' selected>Any</option>
					                    <option value='2'>Flagged</option>
					                    <option value='3'>Not Flagged</option>
				                    </select>
		                    </div>
		                    <div class='col col-6 col-md-3 col-lg-2 mb-3 dmb0'>
				                    <label for='exampleInputEmail1' class='muted t-6 form-label'>From:</label>
				                    <input id='txtFrom' name='txtFrom' class='tinydatepicker-init form-control' autocomplete='off'/>
		                    </div>
		                    <div class='col col-6 col-md-3 col-lg-2 mb-3 dmb0'>
				                    <label for='exampleInputEmail1' class='muted t-6 form-label'>To:</label>
				                    <input id='txtTo' name='txtTo' class='tinydatepicker-init form-control' autocomplete='off'/>
		                    </div>
		                    <div class='col col-12 col-md-12 col-lg-2'>
			                    <div class='w100'>
				                    <label for='' class='dn ddb form-label'>&nbsp;</label>
				                    <div class='d-grid gap-2'><button type='button' value='Search' onclick='kycDetailsTransSearch(""" & customerID & """)' class='btn btn-primary mdt tdt mround tround mbtn-lg tbtn-lg'>Search</button></div>
			                    </div>
		                    </div>
	                    </div>
                    </div>") 'end kyc_d_t_s
        html.Append("   <div id='kycDetailsTransfers' class='grid_regular'>")
        html.Append("   </div>") 'end grid_regular
        html.Append("</div>") 'end kyc-transactions

        html.Append("</div>") 'end switch_tabs_content
        html.Append("</div>") 'end switch_tabs_component
        html.Append("</div>") 'end kycView_w

        html.Append("<div class='kycDetailReject_w dn'>")
        html.Append("   <div class='kycDetailReject_inr'>")
        html.Append("       <h5 class='t-6 mb-4'>Reject Reasons</h5>")
        Dim i As Integer = 0
        html.Append("       <div class='kycDelReject_r_w columns-count2'>")
        For Each R In SessionBasket.KYCRejectReasons.Rows
            i += 1
            html.Append("       <div class='custom-checkbox mb-2'><input type='checkbox' onchange='kycTrackRR()' id='rejectChk" & i & "' name='chkReject' " & If(Common.ConvertBoolean(R("lockAccount")), "data-block", "") & " value='" & R("id") & "'/><label class='form-label' for='rejectChk" & R("id") & "'>" & R("name") & "</label></div>")
        Next
        html.Append("       </div>") 'end kycDelReject_r_w
        html.Append("       <div class='kycDetailReject_actb AlignCenter mt-4 mb-3'>")
        html.Append("           <a href='javascript:void(0)' onclick='kycReject(" & customerID & "," & kyc.ID & ")' class='btn btn-danger btn-w2 btn-lg round'>Reject</a>")
        html.Append("           <div class='custom-checkbox mt-3'><input type='checkbox' id='blockAccount' name='blockAccount'/><label class='form-label' for='blockAccount'>Block Account</label></div>")
        html.Append("       </div>")
        html.Append("   </div>") 'end kycDetailReject_inr
        html.Append("</div>") 'end kycDetailReject_w

        html.Append("<div class='kycDetailBottom'>")
        html.Append("</div>") 'end kycDetailBottom


        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
        Return res
    End Function

    Private Shared Function AlertRow(CustomerID As Integer, rR As DataRow, rows As DataRow()) As String
        Dim html As New StringBuilder

        html.Append("       <tr class='gridRow' data-rowid='1' onclick=""tableCollapseRow(this,'next')"">")
        html.Append("           <td class=''>" & rR("name") & "</td>")
        html.Append("           <td>" & If(Common.ConvertDate(rR("lastTriggerDate")) > DateTime.MinValue, CDate(rR("lastTriggerDate")).ToShortDateString, "&nbsp;") & "</td>")
        html.Append("           <td>" & rows.Count & "</td>")
        html.Append("           <td>" & If(Common.ConvertDate(rR("reviewDate")) > DateTime.MinValue, CDate(rR("reviewDate")).ToShortDateString, "&nbsp;") & "</td>")
        html.Append("           <td Class=""action align-vm"">" &
                    "                       <div class='gsContextMenu' onclick='gsContextMenu(this,event)'>
                                                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                                    <a class='gs_cm_item kyc_alert_revbtn' href= ""javascript:void(0)"" data-alertid='" & CustomerID & "' data-alertrid='" & rR("ruleid") & "' onclick=""kycAlertsReview(" & CustomerID & ",this, " & rR("ruleid") & ")"">Mark Reviewed</a>
                                                    <a class='gs_cm_item' href= ""javascript:void(0)"" onclick=""kycAlertsWList(" & CustomerID & ",this, " & rR("ruleid") & ")"">Whitelist</a>
                                                </div>
                                            </div>" &
                    "                   </td>")
        html.Append("       </tr>")

        html.Append("       <tr class='animated slideDown animated-fast'>")
        html.Append("           <td class='' colspan='5'>
                                            <table class='noAction tlf'>")
        html.Append("               <thead>")
        html.Append("                   <tr>")
        html.Append("                       <th>Date</th>")
        html.Append("                       <th>Amount</th>")
        html.Append("                       <th>Receipient</th>")
        html.Append("                   </tr>")
        html.Append("               </thead>")
        html.Append("               <tbody>")
        For Each tR As DataRow In rows
            html.Append("               <tr>")
            html.Append("                   <td>" & CDate(tR("createDate")).ToShortDateString & "</td>")
            html.Append("                   <td>" & FormatCurrency(tR("fromAmountFiat")) & "</td>")
            html.Append("                   <td>" & tR("name").ToString & "</td>")
            html.Append("               </tr>")
        Next
        html.Append("               </tbody>")
        html.Append("           </table></td>")
        html.Append("       </tr>")

        Return html.ToString
    End Function

    Public Shared Function GetMonitorAlerts(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim customerID As Integer = ReqParams("customerid")
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", customerID))
        params.Add(New SqlParameter("@view", ReqParams("cboFlagged")))
        If ReqParams("txtFrom") <> "" Then params.Add(New SqlParameter("@fromDt", ReqParams("txtFrom")))
        If ReqParams("txtTo") <> "" Then params.Add(New SqlParameter("@toDt", ReqParams("txtTo")))

        Dim CN As SqlConnection = SessionBasket.CN
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetMonitorAlerts", params.ToArray)

        Dim html As New StringBuilder
        html.Append("   <table class='styled'>")
        html.Append("       <tr>")
        html.Append("           <th>Name</th>")
        html.Append("           <th>Date</th>")
        html.Append("           <th>Amount</th>")
        html.Append("           <th>Risk</th>")
        html.Append("           <th>Trigger</th>")
        html.Append("       </tr>")
        For Each R As DataRow In DT.Rows
            html.Append("       <tr>")
            html.Append("           <td class=''>" & R("name") & "</td>")
            html.Append("           <td>" & CDate(R("createDate")).ToShortDateString & "</td>")
            html.Append("           <td>" & FormatCurrency(R("fromAmountFiat")) & "</td>")
            html.Append("           <td>" & Common.ConvertInteger(R("riskScore")) & " </td>")
            html.Append("           <td data-tooltip='Banned Country, Hight-Risk Country, Dormant 7, Dormant 30, Sanction List'>r" & R("trigger").ToString.Replace(",", " / r") & "</td>")
            html.Append("       </tr>")
        Next
        html.Append("   </table>")

        res.Content = New StringContent(html.ToString)
        Return res
    End Function

    Public Shared Function BuildRequestTierBox(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim html As New StringBuilder

        html.Append("<h2 Class='mSleek_title'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Tier Limit Increase Request") & "</h2>
            <div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Desired Limit") & ":</label><div class='col-sm-9'><input type='text' id='txtLimit' name='txtLimit' class='form-control' value=''/></div></div>
            <div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Reason for increase") & ":</label><div class='col-sm-9'><input type='text' id='txtReason' name='txtReason' class='form-control' value=''/></div></div>
        ")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
        Return res
    End Function
    Public Shared Function RequestTierSave(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params


        Dim Email As System.Net.Mail.MailMessage
        Email = New System.Net.Mail.MailMessage("noreply@shoppingcartelite.com", "nick@shoppingcartelite.com")
        Email.Subject = "Global Staffing Tier Increase Request"
        Email.IsBodyHtml = True
        Email.Body = "<p>Message From " & SessionBasket.CurrentVisitor.ActiveCustomer.Name & " (" & SessionBasket.CurrentVisitor.ActiveCustomer.ID &
            ") - User: " & SessionBasket.CurrentVisitor.User.Fname & " (" & SessionBasket.CurrentVisitor.User.ID & ")  </p>" &
            "<p>Level Requested: " & ReqParams("txtLimit") & "</p>" &
            ReqParams("txtReason")

        Email.From = New Net.Mail.MailAddress("noreply@shoppingcartelite.com")

        Dim mailClient As New System.Net.Mail.SmtpClient()
        Dim basicAuthenticationInfo As System.Net.NetworkCredential = New System.Net.NetworkCredential("noreply@shoppingcartelite.com", "FGer34!")
        mailClient.Host = "mail.shoppingcartelite.com"
        mailClient.Port = 587
        mailClient.UseDefaultCredentials = False
        mailClient.Credentials = basicAuthenticationInfo
        mailClient.DeliveryMethod = Net.Mail.SmtpDeliveryMethod.Network

        mailClient.Send(Email)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function DocumentSave(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim id As Integer = ReqParams("id"),
                docID As Integer = ReqParams("doc"),
                mark As Integer = ReqParams("mark")

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", docID))
        params.Add(New SqlParameter("@kycID", id))
        params.Add(New SqlParameter("@verified", mark))
        params.Add(New SqlParameter("@typeID", -1))

        Dim CN As SqlConnection = SessionBasket.CN
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveKYCdoc", params.ToArray)

        SessionBasket.KYC(id) = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function StatusChange(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim id As Integer = ReqParams("id"),
                status As Customer.eActiveStatus = CInt(ReqParams("status"))

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", id))
        params.Add(New SqlParameter("@versionStamp", DBNull.Value))
        params.Add(New SqlParameter("@activeStatus", status))

        Dim CN As SqlConnection = SessionBasket.CN
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function
    Public Shared Function TierChange(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim id As Integer = ReqParams("id"),
                tier As Integer = ReqParams("tier")

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", id))
        params.Add(New SqlParameter("@versionStamp", DBNull.Value))
        params.Add(New SqlParameter("@tierID", tier))

        Dim CN As SqlConnection = SessionBasket.CN
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function
    Public Shared Function RuleSave(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim id As Integer = ReqParams("id"),
                ruleIDs As String = ReqParams("ruleID"),
                value As Integer = ReqParams("value"),
                type As String = ReqParams("type")

        For Each ruleID As Integer In Split(ruleIDs, ",").Select(Function(x) Val(x))
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerId", id))
            params.Add(New SqlParameter("@ruleId", ruleID))
            If type = "rule" Then
                If value = 0 Then
                    params.Add(New SqlParameter("@whitelistBy", SessionBasket.CurrentVisitor.User.ID))
                Else
                    params.Add(New SqlParameter("@whitelistBy", -1))
                End If
            ElseIf type = "alert" Then
                params.Add(New SqlParameter("@reviewBy", SessionBasket.CurrentVisitor.User.ID))
            End If

            Dim CN As SqlConnection = SessionBasket.CN
            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomerMonitorRule", params.ToArray)
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        If type = "alert" Then
            Dim DS As DataSet = SessionBasket.MonitorAlerts(id)
            For Each ruleID As Integer In Split(ruleIDs, ",").Select(Function(x) Val(x))
                Dim R As DataRow = DS.Tables("Rule").Select("ruleid = " & ruleID)(0)
                Dim rows As DataRow() = R.GetChildRows("Transactions")

                R("reviewDate") = Now
                R("reviewBy") = SessionBasket.CurrentVisitor.User.ID

                res.Content = New StringContent(AlertRow(id, R, rows))
            Next
            SessionBasket.MonitorAlerts(id) = DS

        End If
        Return res
    End Function

    Public Shared Function GetPhoneNumberDetails(CountryCode As String, MobileNumber As String, ThemeUrl As String) As PhoneDetail
        Try
            Dim Theme As Theme = SessionBasket.CurrentTheme(ThemeUrl)
            Dim countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & CountryCode & "'")(0)

            Dim accountSid = Theme.smsAccount ' "AC82416426413e621bc89a9e09803767c5"
            Dim authToken = Theme.smsToken ' "b4131cb1d6039780a674e7ad01de679f"
            Dim sourcePhone = Theme.smsPhone '"+16466920040"
            Dim destinationPhone = "+" & countryR("countryPhoneCode") & MobileNumber

            TwilioClient.Init(accountSid, authToken)

            Dim type As New List(Of String)
            type.Add("carrier")

            Dim phoneNumber = PhoneNumberResource.Fetch(pathPhoneNumber:=New Twilio.Types.PhoneNumber(destinationPhone),
                                                        type:=type)

            Dim output As New PhoneDetail With {
                .CarrierName = phoneNumber.Carrier("name")?.ToLower,
                .Type = phoneNumber.Carrier("type")?.ToLower,
                .ErrorCode = phoneNumber.Carrier("error_code")
                }


            If output.ErrorCode = "60601" Then
                output.ErrorText = "Canada Phone number could not be validated at this time. Contact us for further assistance"
            ElseIf output.ErrorCode <> "" Then
                output.ErrorText = "Phone number could not be validated. Try again later or contact us for further assistance"
            End If
            If output.Type = "voip" AndAlso output.CarrierName <> "" Then
                output.CarrierName = "voip; " & output.CarrierName
            ElseIf output.Type <> "mobile" Then
                output.ErrorText = "Not a valid mobile phone number. Please put a valid number and try again"
            End If
            If output.CarrierName = "" Then
                output.ErrorText = "Burner numbers are not allowed"
            End If

            Return output

        Catch ex As Exception
            If ex.ToString.Contains("was not found") Then
                Return New PhoneDetail With {.ErrorText = "Not valid phone number"}
            Else
                IO.File.AppendAllText("c:\log\notificationError.txt", Now & " Error getting phone number details: Phone: " & MobileNumber & vbCrLf & ex.ToString & vbCrLf)
                Return New PhoneDetail With {.ErrorText = ex.Message}
            End If
        End Try

    End Function

    <Serializable>
    Public Class PhoneDetail
        Public Property Type As String
        Public Property CarrierName As String
        Public Property ErrorCode As String
        Public Property ErrorText As String
    End Class
End Class
