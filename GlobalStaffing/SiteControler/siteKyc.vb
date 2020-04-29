Imports System.Data.SqlClient
Imports System.Net.Http
Imports Twilio
Imports Twilio.Rest.Api.V2010.Account

Public Class siteKyc
    Public Shared Function Edit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params


        Dim id As String = ReqParams("id")
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)

        Dim kyc As KYC = SessionBasket.KYC(id)
        Dim errors As String = ""

        Dim html As New StringBuilder
        Dim readonlyMode As String = " readonly='readonly'"

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>First Name:</label><div class='col-sm-8'><input type='text' id='txtFname' name='txtFname' class='form-control' " & readonlyMode & " value='" & kyc.FirstName & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Last Name:</label><div class='col-sm-8'><input type='text' id='txtLname' name='txtLname' class='form-control' " & readonlyMode & " value='" & kyc.LastName & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>DOB:</label><div class='col-sm-8'><input type='text' id='txtDOB' name='txtDOB' class='form-control' " & readonlyMode & " value='" & kyc.Dob.ToShortDateString & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>SSN:</label><div class='col-sm-8'><input type='text' id='txtSSN' name='txtSSN' class='form-control' " & readonlyMode & " value='" & kyc.SSN & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Mobile:</label><div class='col-sm-8'><input type='text' id='txtMobile' name='txtMobile' class='form-control' " & readonlyMode & " value='" & kyc.Mobile & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Email:</label><div class='col-sm-8'><input type='text' id='txtEmail' name='txtEmail' class='form-control' " & readonlyMode & " value='" & kyc.EmailAddress & "'/></div></div>")

        If kyc.CustomerID > 0 Then
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Business Legal Name:</label><div class='col-sm-8'><input type='text' id='txtLegalName' name='txtLegalName' class='form-control' " & readonlyMode & " value='" & kyc.LegalName & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Company Type:</label><div class='col-sm-9'><select id='cboCompanyType' name='cboCompanyType' class='form-control' " & readonlyMode & ">
                <option value='1' " & If(kyc.CompanyType = 1, "selected", "") & ">General Partnership</option>
                <option value='2' " & If(kyc.CompanyType = 2, "selected", "") & ">For-profit Corporation (Inc)</option>
                <option value='3' " & If(kyc.CompanyType = 3, "selected", "") & ">Limited Company</option>
                <option value='4' " & If(kyc.CompanyType = 4, "selected", "") & ">Limited Liability Company (LLC)</option>
                <option value='5' " & If(kyc.CompanyType = 5, "selected", "") & ">Limited Liability Partnership (LLP)</option>
                <option value='6' " & If(kyc.CompanyType = 6, "selected", "") & ">Limited Partnership (LP)</option>
                <option value='7' " & If(kyc.CompanyType = 7, "selected", "") & ">Non-profit Corporation</option>
                <option value='8' " & If(kyc.CompanyType = 8, "selected", "") & ">Sole Proprietorship</option>
                <option value='9' " & If(kyc.CompanyType = 9, "selected", "") & ">Other</option>
            </select></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Tax ID:</label><div class='col-sm-8'><input type='text' id='txtTaxID' name='txtTaxID' class='form-control' " & readonlyMode & " value='" & kyc.TaxID & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Website:</label><div class='col-sm-8'><input type='text' id='txtWebsite' name='txtWebsite' class='form-control' " & readonlyMode & " value='" & kyc.Website & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Business Established:</label><div class='col-sm-8'><input type='text' id='txtBusinessDate' name='txtBusinessDate' class='form-control' " & readonlyMode & " value='" & kyc.BusinessDate.ToShortDateString & "'/></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Public Company:</label><div class='col-sm-9'><select id='cboPublicBusiness' name='cboPublicBusiness' class='form-control' " & readonlyMode & ">
                <option value='1' " & If(kyc.PublicBusiness = 1, "selected", "") & ">No</option>
                <option value='2' " & If(kyc.PublicBusiness = 2, "selected", "") & ">Yes</option>
            </select></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Beneficial Owners:</label><div class='col-sm-8'><input type='text' id='txtOwner' name='txtOwner' class='form-control' " & readonlyMode & " value='" & Join(kyc.BeneficialOwners.ToArray, ", ") & "'/></div></div>")
        End If

        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Country:</label><div class='col-sm-8'><input type='text' id='cboCountry' name='cboCountry' class='form-control' " & readonlyMode & " value='" & kyc.CountryCode & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Address 1:</label><div class='col-sm-8'><input type='text' id='txtAddress1' name='txtAddress1' class='form-control' " & readonlyMode & " value='" & kyc.Address1 & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Address 2:</label><div class='col-sm-8'><input type='text' id='txtAddress2' name='txtAddress2' class='form-control' " & readonlyMode & " value='" & kyc.Address2 & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>City:</label><div class='col-sm-8'><input type='text' id='txtCity' name='txtCity' class='form-control' " & readonlyMode & " value='" & kyc.City & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>State:</label><div class='col-sm-8'><input type='text' id='cboState' name='cboState' class='form-control' " & readonlyMode & " value='" & kyc.State & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Postal Code:</label><div class='col-sm-8'><input type='text' id='txtPostalCode' name='txtPostalCode' class='form-control' " & readonlyMode & " value='" & kyc.PostalCode & "'/></div></div>")

        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Routing Number:</label><div class='col-sm-8'><input type='text' id='txtRouting' name='txtRouting' class='form-control' " & readonlyMode & " value='" & kyc.BankRoutingNum & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Account Number:</label><div class='col-sm-8'><input type='text' id='txtAccount' name='txtAccount' class='form-control' " & readonlyMode & " value='" & kyc.BankAccountNum & "'/></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Account Type:</label><div class='col-sm-9'><select id='cboAccountType' name='cboAccountType' class='form-control' " & readonlyMode & ">
                <option value='1' " & If(kyc.BankAccounType = 1, "selected", "") & ">Checking</option>
                <option value='2' " & If(kyc.BankAccounType = 2, "selected", "") & ">Saving</option>
            </select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Bank Notes:</label><div class='col-sm-8'><input type='text' id='txtNotes' name='txtNotes' class='form-control' " & readonlyMode & " value='" & kyc.BankNotes & "'/></div></div>")

        html.Append("<div class='form-group row'><Label Class='col-sm-4 col-form-label'>Documents:</label><div class='col-sm-8'>
            <ul>" & Join(kyc.Documents.Select(Function(x) "<li><a href='javascript:void(showDocImage(" & kyc.ID & "," & x.ID & "))'>" & x.typeID.ToString & "</a></li>").ToArray, " ") & "</ul>
        </div></div>")

        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow


        res.Content = New StringContent("<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>")
        Return res
    End Function

    Public Shared Function Save(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim id As Integer = ReqParams("id")
        Dim flag As Integer = ReqParams("flag")
        Dim reason As String = ReqParams("reason")
        Dim removeAll As Boolean = Common.ConvertBoolean(ReqParams("removeAll"))

        Dim kyc As KYC = SessionBasket.KYC(id)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If flag = 1 Then
            kyc.ApproveDate = Now
        ElseIf flag = 2 Then
            kyc.RejectDate = Now
            kyc.ApproveDate = DateTime.MinValue
            kyc.RejectMessage = reason

            If removeAll Then
                For Each Doc As KYCdoc In kyc.Documents
                    Doc.Save(CN, kyc.ID, True)
                Next
            End If
        End If

        kyc.Save(CN)
        SessionBasket.KYC(kyc.ID) = kyc

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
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

    Public Shared Function VerifyStart(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim KYC As KYC = SessionBasket.KYC(ReqParams("id"))
        Dim flag As String = ReqParams("flag")

        Dim verifyCode As String = KYC.GetVerificationCode(False)
        SessionBasket.KYC(ReqParams("id")) = KYC
        Dim res As HttpResponseMessage

        If flag = "email" Then
            Dim Email As System.Net.Mail.MailMessage
            Email = New System.Net.Mail.MailMessage("noreply@shoppingcartelite.com", KYC.EmailAddress)
            Email.Subject = "Verification Code"
            Email.IsBodyHtml = True
            Email.Body = "<p>Your verification Code is " & verifyCode & "</p><p>Above code is valid for 15 minutes</p><p>If you didn't request this code please contact us</p>"
            Email.From = New Net.Mail.MailAddress("noreply@chimpion.io")

            Dim mailClient As New System.Net.Mail.SmtpClient()
            Dim basicAuthenticationInfo As System.Net.NetworkCredential = New System.Net.NetworkCredential("noreply@chimpion.io", "Sce!123Nks!")
            mailClient.Host = "mail.chimpion.io"
            mailClient.Port = 587
            mailClient.UseDefaultCredentials = False
            mailClient.Credentials = basicAuthenticationInfo
            mailClient.DeliveryMethod = Net.Mail.SmtpDeliveryMethod.Network

            mailClient.Send(Email)

            res = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return res
        ElseIf flag = "phone" Then
            Dim accountSid = "AC82416426413e621bc89a9e09803767c5"
            Dim authToken = "b4131cb1d6039780a674e7ad01de679f"
            Dim sourcePhone = "+16466920040"
            Dim destinationPhone = KYC.Mobile

            TwilioClient.Init(accountSid, authToken)

            Dim sms = MessageResource.Create(
                body:="Your verification Code is " & verifyCode & "." & vbCrLf & "Code is valid for 15 minutes",
                from:=New Twilio.Types.PhoneNumber(sourcePhone),
                to:=New Twilio.Types.PhoneNumber(destinationPhone)
            )

            Debug.Print(sms.Sid)

            res = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return res
        End If

        res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        Return res
    End Function

    Public Shared Function VerifyValidate(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim KYC As KYC = SessionBasket.KYC(ReqParams("id"))
        Dim code As String = ReqParams("code")
        Dim flag As String = ReqParams("flag")

        If KYC.VerificationCode = code AndAlso KYC.VerificationDate.AddMinutes(15) > Now Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", KYC.UserID))
            params.Add(New SqlParameter("@customerID", 0))
            params.Add(New SqlParameter("@id", KYC.UserID))

            If flag = "email" Then
                params.Add(New SqlParameter("@emailAddressVerified", 1))
                KYC.EmailVerified = 1
            Else
                params.Add(New SqlParameter("@phoneMobileVerified", 1))
                KYC.MobileVerified = 1
            End If

            SessionBasket.KYC(ReqParams("id")) = KYC

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return res
        Else
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            Return res
        End If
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


End Class
