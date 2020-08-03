Imports System.Threading.Tasks
Imports System.Web.Hosting

Public Class Notifications
    Public Shared Function SendIncomeNotification(ThemeURL As String, CustomerID As Integer, Sender As String, Amount As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme(ThemeURL)

        Dim rawEmails As String = SessionBasket.EmailNotifications(CustomerID, eNotificationType.Income)
        If rawEmails <> "" Then
            Dim subject As String = "Payment received into your " & Theme.Name & " account"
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
                                        Await Task.Run(Function() Theme.SendEmail(email, subject, body, "")).ConfigureAwait(False)
                                    End Sub)
        End If


        Dim rawPhones As String = SessionBasket.SMSNotifications(CustomerID, eNotificationType.Payment)
        If rawPhones <> "" Then
            Dim text As String = "Payment in amount of " & Amount & " was received into your " & Theme.Name & " from " & Sender

            Parallel.ForEach(Split(rawPhones, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(phone)
                                        Await Task.Run(Function() Theme.SendSMS(phone, text)).ConfigureAwait(False)
                                    End Sub)
        End If

        Return True
    End Function

    Public Shared Function SendPaymentCompleteNotification(ThemeURL As String, CustomerID As Integer, Destimation As String, Amount As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme(ThemeURL)
        Dim rawEmails As String = SessionBasket.EmailNotifications(CustomerID, eNotificationType.PaymentComplete)
        If rawEmails <> "" Then
            Dim subject As String = "Payment sent successfully from your " & Theme.Name & " account"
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
                                        Await Task.Run(Function() Theme.SendEmail(email, subject, body, "")).ConfigureAwait(False)
                                    End Sub)
        End If


        Dim rawPhones As String = SessionBasket.SMSNotifications(CustomerID, eNotificationType.PaymentComplete)
        If rawPhones <> "" Then
            Dim text As String = "Payment to " & Destimation & " in amount of " & Amount & " was sent successfully from your " & Theme.Name & " account"

            Parallel.ForEach(Split(rawPhones, ","),
                                    New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                    Async Sub(phone)
                                        Await Task.Run(Function() Theme.SendSMS(phone, text)).ConfigureAwait(False)
                                    End Sub)
        End If

        Return True
    End Function

    Public Shared Function SendPaymentNotification(Destination As String, Amount As String, TransactionID As Integer) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme("")

        If SessionBasket.CurrentVisitor.ActiveCustomer.ConfirmPaymentSMS Then
            Dim mobileNumber As String = SessionBasket.SMSNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.MasterUserCriticalAlert)

            Dim text = "Do you approve " & Amount & " transaction to " & Destination & " made by " & SessionBasket.CurrentVisitor.User.Username & " from your " & Theme.Name & " account?  Reply within 10 min: Yes / No"
            SessionBasket.SMSRequest(mobileNumber) = "transactionHold~" & TransactionID

            Theme.SendSMS(mobileNumber, text)
            Return True
        End If

        Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(SessionBasket.CurrentVisitor.IPAddress)

        Dim rawEmails As String = SessionBasket.EmailNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.Payment)
        If rawEmails <> "" Then
            Dim subject As String = "Payment was issued from " & Theme.Name & " account"
            Dim body As String = "<h4>Payment in amount of " & Amount & " was issued</h4>
                            <ul>
                                <li><b>Destination:</b> " & Destination & "</li>
                                <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                <li><b>IP address:</b> " & SessionBasket.CurrentVisitor.IPAddress & "</li>
                            </ul>
                            <p>If you don't recognize this activity, we recommend that you <a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>change your password</a> immediately to secure your account.</p>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"

            For Each email As String In Split(rawEmails, ",")
                HostingEnvironment.QueueBackgroundWorkItem(Function() Theme.SendEmail(email, subject, body, ""))
            Next
        End If

        Dim rawPhones As String = SessionBasket.SMSNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.Payment)
        If rawPhones <> "" Then
            Dim text As String = "Payment was issued from " & Theme.Name & " account to " & Destination & ". Amount: " & Amount & ". Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & SessionBasket.CurrentVisitor.IPAddress
            For Each phone In Split(rawPhones, ",")
                HostingEnvironment.QueueBackgroundWorkItem(Function() Theme.SendSMS(phone, text))
            Next
        End If

        Return True
    End Function

    Public Shared Function SendNewEntityNotification(EntityType As String, Name As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme("")
        Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(SessionBasket.CurrentVisitor.IPAddress)

        Dim rawEmails As String = SessionBasket.EmailNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.NewEntity)
        If rawEmails <> "" Then
            Dim subject As String = "New " & EntityType & " was created in your " & Theme.Name & " account"
            Dim body As String = "<h4>New" & EntityType & " was create</h4>
                            <ul>
                                <li><b>Name:</b> " & Name & "</li>
                                <li><b>Created By:</b> " & SessionBasket.CurrentVisitor.User.Username & " (estimated)</li>
                                <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                <li><b>IP address:</b> " & SessionBasket.CurrentVisitor.IPAddress & "</li>
                            </ul>
                            <p>If you don't recognize this activity, we recommend that you <a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>change your password</a> immediately to secure your account.</p>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"

            For Each email As String In Split(rawEmails, ",")
                HostingEnvironment.QueueBackgroundWorkItem(Function() Theme.SendEmail(email, subject, body, ""))
            Next
        End If

        Dim rawPhones As String = SessionBasket.SMSNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.Payment)
        If rawPhones <> "" Then
            Dim text As String = "New " & EntityType & " [" & Name & "] was created in your " & Theme.Name & " account by " & SessionBasket.CurrentVisitor.User.Username & ". Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & SessionBasket.CurrentVisitor.IPAddress
            For Each phone In Split(rawPhones, ",")
                HostingEnvironment.QueueBackgroundWorkItem(Function() Theme.SendSMS(phone, text))
            Next
        End If

        Return True
    End Function

    Public Shared Function SendUserNotification(Type As String) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme("")
        Dim U = SessionBasket.CurrentVisitor.User

        If U.EmailVerified Then
            Dim subject As String = ""
            Dim body As String = ""

            Select Case Type
                Case "password"
                    subject = Theme.Name & " password changed"
                    body = "<h4>Your " & Theme.Name & " account password has been changed! </h4>"
                Case "pin"
                    subject = Theme.Name & " pin changed"
                    body = "<h4>Your " & Theme.Name & " account pin has been changed! </h4>"
                Case "2fa"
                    subject = Theme.Name & " two-factor authontication changed"
                    body = "<h4>Your " & Theme.Name & " account two-factor authontication has been changed! </h4>"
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
                    text = Theme.Name & " password changed"
                Case "pin"
                    text = Theme.Name & " pin changed"
                Case "2fa"
                    text = Theme.Name & " two-factor authontication changed"
            End Select

            Dim countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & U.MobileCountryCode & "'")(0)
            Theme.SendSMS("+" & countryR("countryPhoneCode") & U.Mobile, text)
        End If

        Return True
    End Function
End Class
