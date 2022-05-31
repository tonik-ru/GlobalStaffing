Imports System.Threading.Tasks
Imports System.Web.Hosting

Public Class Notifications
    Public Shared Function SendIncomeNotification(ThemeURL As String, CustomerID As Integer, Sender As String, Amount As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme(ThemeURL)
        Dim Details As DataSet = SessionBasket.NotificationDetails(CustomerID)

        Dim rawEmails As String = SessionBasket.EmailNotifications(CustomerID, eNotificationType.Income)
        If rawEmails <> "" Then
            Dim body As String = "<h4>Payment in amount of " & Amount & " was received</h4>
                            <ul>
                                <li><b>Amount:</b> " & Amount & "</li>
                                <li><b>From:</b> " & Sender & "</li>
                                <li><b>Time stamp:</b> " & Now & "</li>
                            </ul>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"


            Parallel.ForEach(Split(rawEmails, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(email)
                                        Await Task.Run(Function()
                                                           Dim rows = Details.Tables("email").Select("emailAddress = '" & email & "'")
                                                           Dim subject As String
                                                           If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                               subject = "Payment received into your " & Theme.Name & " account"
                                                           Else
                                                               subject = "Payment received into your " & rows(0)("name") & " account"
                                                           End If

                                                           Return Theme.SendEmail(email, subject, body, "")
                                                       End Function).ConfigureAwait(False)
                                    End Sub)
        End If


        Dim rawPhones As String = SessionBasket.SMSNotifications(CustomerID, eNotificationType.Payment)
        If rawPhones <> "" Then
            Parallel.ForEach(Split(rawPhones, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(phone)
                                        Await Task.Run(Function()
                                                           Dim rows = Details.Tables("sms").Select("phone = '" & phone & "'")
                                                           Dim text As String
                                                           If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                               text = "Payment in amount of " & Amount & " was received into your " & Theme.Name & " from " & Sender
                                                           Else
                                                               text = "Payment in amount of " & Amount & " was received into your " & rows(0)("name") & " from " & Sender
                                                           End If

                                                           Return Theme.SendSMS(phone, text)
                                                       End Function).ConfigureAwait(False)
                                    End Sub)
        End If

        Return True
    End Function

    Public Shared Function SendPaymentStatusNotification(ThemeURL As String, CustomerID As Integer, TransactionType As eTransactionType, ProfileID As Integer?, FromGroupID As Integer?, ToGroupID As Integer?, Amount As String, Status As eTransactionStatus) As Boolean
        If TransactionType = eTransactionType.ServiceReplenish Then
            If Status = eTransactionStatus.Complete Then
                Return GlobalStaffing.Notifications.SendPaymentCompleteNotification(ThemeURL, CustomerID, "Fee Escrow Replenishment", FormatCurrency(Amount))
            ElseIf Status = eTransactionStatus.Cancelled Then
                Return GlobalStaffing.Notifications.SendPaymentCancelNotification(ThemeURL, CustomerID, "Fee Escrow Replenishment", FormatCurrency(Amount))
            Else
                Throw New Exception("not supported status notification")
            End If
        ElseIf TransactionType = eTransactionType.Transfer Then
            Dim fromName = SessionBasket.Apps(CustomerID).Select("groupID = " & If(FromGroupID.HasValue, FromGroupID, 0))(0)("name").ToString
            Dim toName = SessionBasket.Apps(CustomerID).Select("groupID = " & If(ToGroupID.HasValue, ToGroupID, 0))(0)("name").ToString

            If Status = eTransactionStatus.Complete Then
                Return GlobalStaffing.Notifications.SendPaymentCompleteNotification(ThemeURL, CustomerID, "From [" & fromName & "] To [" & toName & "]", FormatCurrency(Amount))
            ElseIf Status = eTransactionStatus.Cancelled Then
                Return GlobalStaffing.Notifications.SendPaymentCancelNotification(ThemeURL, CustomerID, "From [" & fromName & "] To [" & toName & "]", FormatCurrency(Amount))
            Else
                Throw New Exception("not supported status notification")
            End If
        Else
            Dim rows = SessionBasket.ProfilesForCustomerAsync(CustomerID).GetAwaiter.GetResult().Tables(0).Select("id = " & If(ProfileID.HasValue, ProfileID, 0))
            If rows.Count > 0 Then
                If Status = eTransactionStatus.Complete Then
                    Return GlobalStaffing.Notifications.SendPaymentCompleteNotification(ThemeURL, CustomerID, rows(0)("name").ToString, FormatCurrency(Amount))
                ElseIf Status = eTransactionStatus.Cancelled Then
                    Return GlobalStaffing.Notifications.SendPaymentCancelNotification(ThemeURL, CustomerID, rows(0)("name").ToString, FormatCurrency(Amount))
                Else
                    Throw New Exception("not supported status notification")
                End If
            End If
        End If

        Return True
    End Function
    Public Shared Function SendPaymentCompleteNotification(ThemeURL As String, CustomerID As Integer, Destimation As String, Amount As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme(ThemeURL)
        Dim Details As DataSet = SessionBasket.NotificationDetails(CustomerID)

        Dim rawEmails As String = SessionBasket.EmailNotifications(CustomerID, eNotificationType.PaymentComplete)
        If rawEmails <> "" Then
            Dim body As String = "<h4>Payment to " & Destimation & " in amount of " & Amount & " was  sent successfully</h4>
                            <ul>
                                <li><b>Amount:</b> " & Amount & "</li>
                                <li><b>Destination:</b> " & Destimation & "</li>
                                <li><b>Time stamp:</b> " & Now & "</li>
                            </ul>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"


            Parallel.ForEach(Split(rawEmails, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(email)
                                        Await Task.Run(Function()
                                                           Dim rows = Details.Tables("email").Select("emailAddress = '" & email & "'")
                                                           Dim subject As String
                                                           If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                               subject = "Payment sent successfully from your " & Theme.Name & " account"
                                                           Else
                                                               subject = "Payment sent successfully from your " & rows(0)("name") & " account"
                                                           End If

                                                           Return Theme.SendEmail(email, subject, body, "")
                                                       End Function).ConfigureAwait(False)
                                    End Sub)
        End If


        Dim rawPhones As String = SessionBasket.SMSNotifications(CustomerID, eNotificationType.PaymentComplete)
        If rawPhones <> "" Then
            Parallel.ForEach(Split(rawPhones, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(phone)
                                        Await Task.Run(Function()
                                                           Dim rows = Details.Tables("sms").Select("phone = '" & phone & "'")
                                                           Dim text As String
                                                           If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                               text = "Payment to " & Destimation & " in amount of " & Amount & " was sent successfully from your " & Theme.Name & " account"
                                                           Else
                                                               text = "Payment to " & Destimation & " in amount of " & Amount & " was sent successfully from your " & rows(0)("name") & " account"
                                                           End If

                                                           Return Theme.SendSMS(phone, text)
                                                       End Function).ConfigureAwait(False)
                                    End Sub)
        End If

        Return True
    End Function

    Public Shared Function SendPaymentCancelNotification(ThemeURL As String, CustomerID As Integer, Destimation As String, Amount As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme(ThemeURL)
        Dim Details As DataSet = SessionBasket.NotificationDetails(CustomerID)

        Dim rawEmails As String = SessionBasket.EmailNotifications(CustomerID, eNotificationType.PaymentComplete)
        If rawEmails <> "" Then
            Dim body As String = "<h4>Payment to " & Destimation & " in amount of " & Amount & " was  cancelled</h4>
                            <ul>
                                <li><b>Amount:</b> " & Amount & "</li>
                                <li><b>Destination:</b> " & Destimation & "</li>
                                <li><b>Time stamp:</b> " & Now & "</li>
                            </ul>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"


            Parallel.ForEach(Split(rawEmails, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(email)
                                        Await Task.Run(Function()
                                                           Dim rows = Details.Tables("email").Select("emailAddress = '" & email & "'")
                                                           Dim subject As String
                                                           If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                               subject = "Payment cancelled in your " & Theme.Name & " account"
                                                           Else
                                                               subject = "Payment cancelled in your " & rows(0)("name") & " account"
                                                           End If

                                                           Return Theme.SendEmail(email, subject, body, "")
                                                       End Function).ConfigureAwait(False)
                                    End Sub)
        End If


        Dim rawPhones As String = SessionBasket.SMSNotifications(CustomerID, eNotificationType.PaymentComplete)
        If rawPhones <> "" Then
            Parallel.ForEach(Split(rawPhones, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(phone)
                                        Await Task.Run(Function()
                                                           Dim rows = Details.Tables("sms").Select("phone = '" & phone & "'")
                                                           Dim text As String
                                                           If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                               text = "Payment to " & Destimation & " in amount of " & Amount & " was cancelled in your " & Theme.Name & " account"
                                                           Else
                                                               text = "Payment to " & Destimation & " in amount of " & Amount & " was cancelled in your " & rows(0)("name") & " account"
                                                           End If

                                                           Return Theme.SendSMS(phone, text)
                                                       End Function).ConfigureAwait(False)
                                    End Sub)
        End If

        Return True
    End Function

    Public Shared Function SendPaymentNotification(Destination As String, Amount As String, TransactionID As Integer, ThemeURL As String, ApprovalRule As TransactionsApprovalRule) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme(ThemeURL)
        Dim ipAddress = SessionBasket.CurrentVisitor.IPAddress
        Dim username = SessionBasket.CurrentVisitor.User.Username
        Dim customerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID

        Dim Details As DataSet = SessionBasket.NotificationDetails(customerID)

        If ApprovalRule IsNot Nothing Then
            Dim mobileNumber As String = ApprovalRule.NextMobile
            If mobileNumber <> "" Then
                If String.IsNullOrEmpty(SessionBasket.SMSRequest(mobileNumber)) Then
                    Dim rows = Details.Tables("sms").Select("phone = '" & mobileNumber & "'")
                    Dim text As String
                    If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                        text = "Do you approve " & Amount & " transaction to " & Destination & " made by " & username & " from your " & Theme.Name & " account?  Reply within 10 min: Yes / No"
                    Else
                        text = "Do you approve " & Amount & " transaction to " & Destination & " made by " & username & " from your " & rows(0)("name") & " account?  Reply within 10 min: Yes / No"
                    End If

                    SessionBasket.SMSRequest(mobileNumber) = "transactionHold~" & Theme.URL & "~" & TransactionID & "~" & ApprovalRule.NextUserID & "~" & text

                    Theme.SendSMS(mobileNumber, text)
                End If
                SessionBasket.GetTransactionApprovals(ApprovalRule.NextUserID) = Nothing
            End If

            Return True
        End If

        Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(ipAddress)

        Dim rawEmails As String = SessionBasket.EmailNotifications(customerID, eNotificationType.Payment)
        If rawEmails <> "" Then
            Dim body As String = "<h4>Payment in amount of " & Amount & " was issued</h4>
                            <ul>
                                <li><b>Destination:</b> " & Destination & "</li>
                                <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                <li><b>IP address:</b> " & ipAddress & "</li>
                            </ul>
                            <p>If you don't recognize this activity, we recommend that you <a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>change your password</a> immediately to secure your account.</p>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"

            For Each email As String In Split(rawEmails, ",")
                HostingEnvironment.QueueBackgroundWorkItem(Function()
                                                               Dim rows = Details.Tables("email").Select("emailAddress = '" & email & "'")
                                                               Dim subject As String
                                                               If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                                   subject = "Payment was issued from " & Theme.Name & " account"
                                                               Else
                                                                   subject = "Payment was issued from " & rows(0)("name") & " account"
                                                               End If

                                                               Return Theme.SendEmail(email, subject, body, "")
                                                           End Function)
            Next
        End If

        Dim rawPhones As String = SessionBasket.SMSNotifications(customerID, eNotificationType.Payment)
        If rawPhones <> "" Then
            For Each phone In Split(rawPhones, ",")
                HostingEnvironment.QueueBackgroundWorkItem(Function()
                                                               Dim rows = Details.Tables("sms").Select("phone = '" & phone & "'")
                                                               Dim text As String
                                                               If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                                   text = "Payment was issued from " & Theme.Name & " account to " & Destination & ". Amount: " & Amount & ". Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & ipAddress
                                                               Else
                                                                   text = "Payment was issued from " & rows(0)("name") & " account to " & Destination & ". Amount: " & Amount & ". Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & ipAddress
                                                               End If

                                                               Return Theme.SendSMS(phone, text)
                                                           End Function)
            Next
        End If

        Return True
    End Function

    Public Shared Function SendNewEntityNotification(EntityType As String, Name As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme("")
        Dim ipAddress = SessionBasket.CurrentVisitor.IPAddress
        Dim username = SessionBasket.CurrentVisitor.User.Username
        Dim customerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID

        Dim Details As DataSet = SessionBasket.NotificationDetails(customerID)
        Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(ipAddress)

        Dim rawEmails As String = SessionBasket.EmailNotifications(customerID, eNotificationType.NewEntity)
        If rawEmails <> "" Then
            Dim body As String = "<h4>New" & EntityType & " was create</h4>
                            <ul>
                                <li><b>Name:</b> " & Name & "</li>
                                <li><b>Created By:</b> " & username & " (estimated)</li>
                                <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                <li><b>IP address:</b> " & ipAddress & "</li>
                            </ul>
                            <p>If you don't recognize this activity, we recommend that you <a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>change your password</a> immediately to secure your account.</p>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"

            For Each email As String In Split(rawEmails, ",")
                HostingEnvironment.QueueBackgroundWorkItem(Function()
                                                               Dim rows = Details.Tables("email").Select("emailAddress = '" & email & "'")
                                                               Dim subject As String
                                                               If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                                   subject = "New " & EntityType & " was created in your " & Theme.Name & " account"
                                                               Else
                                                                   subject = "New " & EntityType & " was created in your " & rows(0)("name") & " account"
                                                               End If

                                                               Return Theme.SendEmail(email, subject, body, "")
                                                           End Function)
            Next
        End If

        Dim rawPhones As String = SessionBasket.SMSNotifications(customerID, eNotificationType.Payment)
        If rawPhones <> "" Then
            For Each phone In Split(rawPhones, ",")
                HostingEnvironment.QueueBackgroundWorkItem(Function()
                                                               Dim rows = Details.Tables("sms").Select("phone = '" & phone & "'")
                                                               Dim text As String
                                                               If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                                   text = "New " & EntityType & " [" & Name & "] was created in your " & Theme.Name & " account by " & username & ". Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & ipAddress
                                                               Else
                                                                   text = "New " & EntityType & " [" & Name & "] was created in your " & rows(0)("name") & " account by " & username & ". Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & ipAddress
                                                               End If

                                                               Return Theme.SendSMS(phone, text)
                                                           End Function)
            Next
        End If

        Return True
    End Function

    Public Shared Function SendUserNotification(Type As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme("")
        Dim U = SessionBasket.CurrentVisitor.User

        Dim accountName As String
        If SessionBasket.CurrentVisitor.Customers IsNot Nothing AndAlso SessionBasket.CurrentVisitor.Customers.Count > 1 AndAlso SessionBasket.CurrentVisitor.ActiveCustomer IsNot Nothing Then
            accountName = SessionBasket.CurrentVisitor.ActiveCustomer.Name
        Else
            accountName = Theme.Name
        End If

        If U.EmailVerified Then
            Dim subject As String = ""
            Dim body As String = ""

            Select Case Type
                Case "password"
                    subject = accountName & " password changed"
                    body = "<h4>Your " & accountName & " account password has been changed! </h4>"
                Case "pin"
                    subject = accountName & " pin changed"
                    body = "<h4>Your " & accountName & " account pin has been changed! </h4>"
                Case "2fa"
                    subject = accountName & " two-factor authentication changed"
                    body = "<h4>Your " & accountName & " account two-factor authentication has been changed! </h4>"
            End Select
            body = body &
                                    "<p>If you did not initiate this change, please contact our support team immediately.</p>
                                    <br>
                                    <p>
                                    </p><center>
                                        <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                        </center>
                                    <p></p>
                                    " & If(U.emailSecurityCode <> "", "<p>Email Security Code: " & U.emailSecurityCode & "</p>", "")


            Theme.SendEmail(U.Email, subject, body, "")
        End If

        If U.MobileVerified Then
            Dim text As String = ""
            Select Case Type
                Case "password"
                    text = accountName & " password changed"
                Case "pin"
                    text = accountName & " pin changed"
                Case "2fa"
                    text = accountName & " two-factor authentication changed"
            End Select

            Dim countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & U.MobileCountryCode & "'")(0)
            Theme.SendSMS("+" & countryR("countryPhoneCode") & U.Mobile, text)
        End If

        Return True
    End Function

    Public Shared Function SendUserKYCNotification(KycID As Integer, Type As String) As Boolean
        Dim KYC = SessionBasket.KYC(KycID)

        If KYC.themeURL = "" Then
            Return False
        End If

        Dim Theme As Theme = SessionBasket.CurrentTheme(KYC.themeURL)
        Dim accountName As String
        If KYC.CustomerID > 0 Then
            accountName = KYC.LegalName
        Else
            accountName = KYC.FirstName & " " & KYC.LastName
        End If

        If KYC.EmailVerified Then
            Dim subject As String = ""
            Dim body As String = ""

            Select Case Type
                Case "approve"
                    subject = accountName & " verification complete for " & Theme.Name & " account"
                    body = "<h4>" & accountName & " identity verification for " & Theme.Name & " has been completed </h4>"
                Case "reject"
                    subject = accountName & " verification was rejected"
                    body = "<h4>" & accountName & " identity verification for " & Theme.Name & " has been rejected. Please resubmit needed documents </h4>"
                Case "block"
                    subject = accountName & " verification was rejected"
                    body = "<h4>" & accountName & " identity verification for " & Theme.Name & " has been rejected. Your account has been blocked. </h4>"
                Case "reset"
                    subject = accountName & " verification process was reset"
                    body = "<h4>" & accountName & " identity verification for " & Theme.Name & " was reset. Please retry verification process. </h4>"
            End Select
            body = body &
                                    "<p>If you did not initiate this change, please contact our support team immediately.</p>
                                    <br>
                                    <p>
                                    </p><center>
                                        <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                        </center>
                                    <p></p>"


            Theme.SendEmail(KYC.EmailAddress, subject, body, "")
        End If

        If KYC.MobileVerified Then
            Dim text As String = ""
            Select Case Type
                Case "approve"
                    text = accountName & " verification complete"
                Case "reject"
                    text = accountName & " verification was rejected"
                Case "block"
                    text = accountName & " verification was rejected. Account has been blocked"
                Case "reset"
                    text = accountName & " verification process was reset. Please retry verification process"
            End Select

            Dim countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & KYC.MobileCountryCode & "'")(0)
            Theme.SendSMS("+" & countryR("countryPhoneCode") & KYC.Mobile, text)
        End If

        Return True
    End Function

    Public Shared Function SendCardChargeNotification(ThemeURL As String, CustomerID As Integer, Destination As String, Amount As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme(ThemeURL)
        Dim Details As DataSet = SessionBasket.NotificationDetails(CustomerID)

        Dim rawEmails As String = SessionBasket.EmailNotifications(CustomerID, eNotificationType.PaymentComplete)
        If rawEmails <> "" Then
            Dim body As String = "<h4>Card Change in the amount of " & Amount & " was charged by " & Destination & "</h4>
                            <ul>
                                <li><b>Amount:</b> " & Amount & "</li>
                                <li><b>Merchant:</b> " & Destination & "</li>
                                <li><b>Time stamp:</b> " & Now & "</li>
                            </ul>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"


            Parallel.ForEach(Split(rawEmails, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(email)
                                        Await Task.Run(Function()
                                                           Dim rows = Details.Tables("email").Select("emailAddress = '" & email & "'")
                                                           Dim subject As String
                                                           If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                               subject = "Card was charged from your " & Theme.Name & " account"
                                                           Else
                                                               subject = "Card " & rows(0)("name") & " was charged"
                                                           End If

                                                           Return Theme.SendEmail(email, subject, body, "")
                                                       End Function).ConfigureAwait(False)
                                    End Sub)
        End If


        Dim rawPhones As String = SessionBasket.SMSNotifications(CustomerID, eNotificationType.PaymentComplete)
        If rawPhones <> "" Then
            Parallel.ForEach(Split(rawPhones, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(phone)
                                        Await Task.Run(Function()
                                                           Dim rows = Details.Tables("sms").Select("phone = '" & phone & "'")
                                                           Dim text As String
                                                           If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                               text = "Card was charged by " & Destination & " in amount of " & Amount & " from your " & Theme.Name & " account"
                                                           Else
                                                               text = "Card was charged by " & Destination & " in amount of " & Amount & " from your " & rows(0)("name") & " account"
                                                           End If

                                                           Return Theme.SendSMS(phone, text)
                                                       End Function).ConfigureAwait(False)
                                    End Sub)
        End If

        Return True
    End Function
    Public Shared Function SendCardDeclineNotification(ThemeURL As String, CustomerID As Integer, Destination As String, Amount As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme(ThemeURL)
        Dim Details As DataSet = SessionBasket.NotificationDetails(CustomerID)

        Dim rawEmails As String = SessionBasket.EmailNotifications(CustomerID, eNotificationType.PaymentComplete)
        If rawEmails <> "" Then
            Dim body As String = "<h4>Card Change in the amount of " & Amount & " was declined by " & Destination & "</h4>
                            <ul>
                                <li><b>Amount:</b> " & Amount & "</li>
                                <li><b>Merchant:</b> " & Destination & "</li>
                                <li><b>Time stamp:</b> " & Now & "</li>
                            </ul>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"


            Parallel.ForEach(Split(rawEmails, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(email)
                                        Await Task.Run(Function()
                                                           Dim rows = Details.Tables("email").Select("emailAddress = '" & email & "'")
                                                           Dim subject As String
                                                           If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                               subject = "Card was declined from your " & Theme.Name & " account"
                                                           Else
                                                               subject = "Card " & rows(0)("name") & " was declined"
                                                           End If

                                                           Return Theme.SendEmail(email, subject, body, "")
                                                       End Function).ConfigureAwait(False)
                                    End Sub)
        End If


        Dim rawPhones As String = SessionBasket.SMSNotifications(CustomerID, eNotificationType.PaymentComplete)
        If rawPhones <> "" Then
            Parallel.ForEach(Split(rawPhones, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(phone)
                                        Await Task.Run(Function()
                                                           Dim rows = Details.Tables("sms").Select("phone = '" & phone & "'")
                                                           Dim text As String
                                                           If rows.Count = 0 OrElse rows(0)("accounts") <= 1 Then
                                                               text = "Card was declined by " & Destination & " in amount of " & Amount & " from your " & Theme.Name & " account"
                                                           Else
                                                               text = "Card was declined by " & Destination & " in amount of " & Amount & " from your " & rows(0)("name") & " account"
                                                           End If

                                                           Return Theme.SendSMS(phone, text)
                                                       End Function).ConfigureAwait(False)
                                    End Sub)
        End If

        Return True
    End Function
End Class
