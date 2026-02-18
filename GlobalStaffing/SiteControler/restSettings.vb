Imports System.Data.SqlClient
Imports System.Net.Http
Imports OfficeOpenXml.ConditionalFormatting
Imports VaultClient

Public Class restSettings
    Public Shared Function GetLookupData(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim output As New GetLookupDataResult

        output.history = New List(Of LookupItem)
        output.history.Add(New LookupItem With {.ID = 0, .Value = "Keep All History"})
        output.history.Add(New LookupItem With {.ID = 7, .Value = "1 Week"})
        output.history.Add(New LookupItem With {.ID = 30, .Value = "1 Month"})
        output.history.Add(New LookupItem With {.ID = 90, .Value = "3 Months"})
        output.history.Add(New LookupItem With {.ID = 180, .Value = "6 Months"})
        output.history.Add(New LookupItem With {.ID = 365, .Value = "1 Year"})

        output.status = New List(Of LookupItem)
        output.history.Add(New LookupItem With {.ID = 1, .Value = "Active"})
        output.history.Add(New LookupItem With {.ID = 2, .Value = "Locked"})
        output.history.Add(New LookupItem With {.ID = 3, .Value = "View Only"})

        output.language = New List(Of LookupItem)
        output.language.Add(New LookupItem With {.ID = "en", .Value = "English"})

        output.tier = New List(Of LookupItem)
        output.tier.Add(New LookupItem With {.ID = 1, .Value = "Tier 1 - Single:100 / Daily:100 / Annual:500"})
        output.tier.Add(New LookupItem With {.ID = 2, .Value = "Tier 2 - Single:1000 / Daily:1000 / Annual:10000"})
        output.tier.Add(New LookupItem With {.ID = 3, .Value = "Tier 3 - Single:1000 / Daily:10000 / Annual:500000"})
        output.tier.Add(New LookupItem With {.ID = 4, .Value = "Tier 4 - Daily:100000 / Annual:5000000"})
        output.tier.Add(New LookupItem With {.ID = 5, .Value = "Tier 5 - Annual:10000000"})

        output.feeRules = New List(Of LookupItem)
        For Each value In [Enum].GetValues(GetType(GlobalStaffing.eMerchantFeeRule))
            output.feeRules.Add(New LookupItem With {.ID = value, .Value = [Enum].GetName(GetType(GlobalStaffing.eMerchantFeeRule), value)})
        Next

        output.questions = restUsers.SecretQuestionList
        output.proxyZones = SessionBasket.ProxyZones(ActiveCustomer.ID).Select("proxyZoneId <> 1").Select(Function(x) New LookupItem With {.ID = x("id"), .Value = x("name").ToString}).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetSettingsData(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetSettingsDataResult
        output.customer = New Customer.CustomerView3(SessionBasket.CurrentVisitor.ActiveCustomer)
        output.user = New User.UserView1(SessionBasket.CurrentVisitor.User)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetEventLog(Request As HttpRequestMessage, req As getEventLogInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        If req Is Nothing Then req = New getEventLogInput

        If SessionBasket.CurrentVisitor.ActiveCustomer.IsMasterCustomer = False OrElse req.userID <= 0 Then
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@userID", SessionBasket.CurrentVisitor.User.ID))
        Else
            params.Add(New SqlParameter("@userID", req.userID))
        End If
        If req.fromDt > #1/1/2000# Then
            params.Add(New SqlParameter("@fromDt", req.fromDt))
        End If
        If req.toDt > #1/1/2000# Then
            params.Add(New SqlParameter("@toDt", req.toDt.AddDays(1)))
        End If
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetEventLog", params.ToArray)

        Dim output As List(Of EventLog) = DT.Select.Select(Function(x) New EventLog(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetDevices(Request As HttpRequestMessage) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DS As DataSet = DB.ExecuteDS(CN, "spGetUserDevice", New SqlParameter() {New SqlParameter("userid", SessionBasket.CurrentVisitor.User.ID)})
        DS.Tables(0).TableName = "Device"
        DS.Tables(1).TableName = "Location"
        DS.Relations.Add(New DataRelation("Location", DS.Tables("Device").Columns("id"), DS.Tables("Location").Columns("id")))

        Dim output As List(Of Device) = DS.Tables("Device").Select.Select(Function(x) New Device(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveDevices(Request As HttpRequestMessage, req As SaveDevicesInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If String.IsNullOrEmpty(req.name) = False Then
            DB.ExecuteDT(CN, "spSaveUserDevice", New SqlParameter() {New SqlParameter("@ids", Join(req.ids, ",")), New SqlParameter("@name", req.name)})
        End If

        If req.invalidate Then
            Dim params As New List(Of SqlParameter)
            If req.userID > 0 Then params.Add(New SqlParameter("@userID", req.userID))
            If req.ids IsNot Nothing AndAlso req.ids.Count > 0 Then params.Add(New SqlParameter("@ids", req.ids))

            DB.ExecuteDT(CN, "spSaveUserDeviceInvalidate", params.ToArray)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GetNotifications(Request As HttpRequestMessage) As HttpResponseMessage
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim output As New Notification
        output.NotifyPaymentEmail = SessionBasket.NotificationActivated(eNotificationType.Payment, eNotificationMethod.Email)
        output.NotifyPaymentSMS = SessionBasket.NotificationActivated(eNotificationType.Payment, eNotificationMethod.SMS)
        output.NotifyPaymentCompleteEmail = SessionBasket.NotificationActivated(eNotificationType.PaymentComplete, eNotificationMethod.Email)
        output.NotifyPaymentCompleteSMS = SessionBasket.NotificationActivated(eNotificationType.PaymentComplete, eNotificationMethod.SMS)
        output.NotifyIncomeEmail = SessionBasket.NotificationActivated(eNotificationType.Income, eNotificationMethod.Email)
        output.NotifyIncomeSMS = SessionBasket.NotificationActivated(eNotificationType.Income, eNotificationMethod.SMS)
        output.NotifyNewPayeeEmail = SessionBasket.NotificationActivated(eNotificationType.NewEntity, eNotificationMethod.Email)
        output.NotifyNewPayeeSMS = SessionBasket.NotificationActivated(eNotificationType.NewEntity, eNotificationMethod.SMS)

        output.ConfirmOutgoing = C.ConfirmPaymentSMS
        output.SigninAlertSMS = C.SigninAlertSMS

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveNotifications(Request As HttpRequestMessage, req As SaveNotificationsInput) As HttpResponseMessage
        Dim U = SessionBasket.CurrentVisitor.User
        Dim C = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim output As New SaveNotificationsResult
        Dim errors As New List(Of DataItem)


        Dim saveUserNotification As Boolean
        Dim saveCustomerNotification As Boolean

        Dim verificationNeeded As Boolean = False
        Dim notification = req.notification

        If notification.NotifyNewPayeeEmail <> SessionBasket.NotificationActivated(eNotificationType.NewEntity, eNotificationMethod.Email) Then
            verificationNeeded = (notification.NotifyNewPayeeEmail = False)
            saveUserNotification = True
        End If
        If notification.NotifyNewPayeeSMS <> SessionBasket.NotificationActivated(eNotificationType.NewEntity, eNotificationMethod.SMS) Then
            verificationNeeded = (notification.NotifyNewPayeeSMS = False)
            saveUserNotification = True
        End If
        If notification.NotifyPaymentEmail <> SessionBasket.NotificationActivated(eNotificationType.Payment, eNotificationMethod.Email) Then
            verificationNeeded = (notification.NotifyPaymentEmail = False)
            saveUserNotification = True
        End If
        If notification.NotifyPaymentSMS <> SessionBasket.NotificationActivated(eNotificationType.Payment, eNotificationMethod.SMS) Then
            verificationNeeded = (notification.NotifyPaymentSMS = False)
            saveUserNotification = True
        End If
        If notification.NotifyPaymentCompleteEmail <> SessionBasket.NotificationActivated(eNotificationType.PaymentComplete, eNotificationMethod.SMS) Then
            saveUserNotification = True
        End If
        If notification.NotifyIncomeEmail <> SessionBasket.NotificationActivated(eNotificationType.Income, eNotificationMethod.SMS) Then
            saveUserNotification = True
        End If

        If notification.SigninAlertSMS <> C.SigninAlertSMS Then
            If C.MasterUserID <> U.ID Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Field available to master user only"})
            Else
                verificationNeeded = (notification.SigninAlertSMS = False)
                saveCustomerNotification = True
            End If
        End If

        If notification.ConfirmOutgoing <> C.ConfirmPaymentSMS Then
            If C.MasterUserID <> U.ID Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Field available to master user only"})
            Else
                verificationNeeded = (notification.ConfirmOutgoing = False)
                saveCustomerNotification = True
            End If
        End If


        If U.Mobile = "" AndAlso (notification.NotifyPaymentSMS OrElse
                                    notification.NotifyPaymentCompleteSMS OrElse
                                    notification.NotifyIncomeSMS OrElse
                                    notification.NotifyNewPayeeSMS) Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Mobile Phone number is required in order to activate SMS Notifications"})
        End If
        If U.Email = "" AndAlso (notification.NotifyPaymentEmail OrElse
                                                                    notification.NotifyPaymentCompleteEmail OrElse
                                                                    notification.NotifyIncomeEmail OrElse
                                                                    notification.NotifyNewPayeeEmail) Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Email Addreess is required in order to activate Email Notifications"})
        End If

        If errors.Count = 0 Then
            If verificationNeeded Then
                Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "SaveNotifications", 0, "Authentication Needed", SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
                output.authentication = auth
            End If

            If verificationNeeded = False OrElse output.authentication.success Then
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

                If saveUserNotification Then
                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@userID", U.ID))
                    params.Add(New SqlParameter("@customerID", C.ID))
                    params.Add(New SqlParameter("@paymentSMS", notification.NotifyPaymentSMS))
                    params.Add(New SqlParameter("@paymentEmail", notification.NotifyPaymentEmail))
                    params.Add(New SqlParameter("@incomeSMS", notification.NotifyIncomeSMS))
                    params.Add(New SqlParameter("@incomeEmail", notification.NotifyIncomeEmail))
                    params.Add(New SqlParameter("@newPayeeSMS", notification.NotifyNewPayeeSMS))
                    params.Add(New SqlParameter("@newPayeeEmail", notification.NotifyNewPayeeEmail))
                    params.Add(New SqlParameter("@paymentCompleteSMS", notification.NotifyPaymentCompleteSMS))
                    params.Add(New SqlParameter("@paymentCompleteEmail", notification.NotifyPaymentCompleteEmail))

                    DB.ExecuteDT(CN, "spSaveCustomerNotifications", params.ToArray)
                    SessionBasket.Notifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing
                End If

                If saveCustomerNotification Then
                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", C.ID))
                    params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
                    params.Add(New SqlParameter("@signinAlertSMS", If(notification.SigninAlertSMS, 1, 0)))
                    params.Add(New SqlParameter("@confirmPaymentSMS", If(notification.ConfirmOutgoing, 1, 0)))


                    C.SigninAlertSMS = notification.SigninAlertSMS
                    C.ConfirmPaymentSMS = notification.ConfirmOutgoing

                    Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
                    C.TimeStamp = DT.Rows(0).Item("timeStamp")

                    SessionBasket.Visitor.IsDirty = True
                    SessionBasket.Visitor = SessionBasket.Visitor
                End If
            End If
        Else
            output.errors = errors
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetApprovalRules(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetApprovalRulesResult

        output.rules = SessionBasket.GetCustomerApprovalRule(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Rows.OfType(Of DataRow).Select(Function(x) New ApprovalRule(x)).ToList
        output.accounts = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Where(Function(x) x.IsTransferAllowed).Select(Function(z) New Account.AccountView1(z)).ToList
        output.profiles = SessionBasket.Profiles.Select("active=1").Select(Function(x) New ProfileView1(x)).ToList
        output.users = SessionBasket.Users.Tables("User").Select.Select(Function(x) New User.UserLookup(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveApprovalRules(Request As HttpRequestMessage, Rule As ApprovalRule) As HttpResponseMessage
        Dim errors As New List(Of DataItem)
        Dim output As New SaveApprovalRulesResult

        If Rule.status = eStatus.Invalid OrElse Rule.status = eStatus.Existing Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Status is not supported"})
        End If

        If (Rule.ApproveBy5 <> 0 AndAlso (Rule.ApproveBy4 = 0 OrElse Rule.ApproveBy3 = 0 OrElse Rule.ApproveBy2a = 0 OrElse Rule.ApproveBy1a = 0)) OrElse
            (Rule.ApproveBy4 <> 0 AndAlso (Rule.ApproveBy3 = 0 OrElse Rule.ApproveBy2a = 0 OrElse Rule.ApproveBy1a = 0)) OrElse
            (Rule.ApproveBy3 <> 0 AndAlso (Rule.ApproveBy2a = 0 OrElse Rule.ApproveBy1a = 0)) OrElse
            (Rule.ApproveBy2a <> 0 AndAlso Rule.ApproveBy1a = 0) Then

            errors.Add(New DataItem With {.ID = "id", .Value = "Approve List cannot have gaps"})
        End If

        If errors.Count = 0 Then
            If Rule.status = eStatus.NewAdded AndAlso Rule.ID = 0 Then
                Rule.ID = -1
            End If
            If Rule.RuleType = ApprovalRule.eRuleType.None Then Rule.RuleType = ApprovalRule.eRuleType.Transaction 'backward compatible

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", Rule.ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@ruleTypeID", Rule.RuleType))
            If Rule.TriggerBy > 0 Then params.Add(New SqlParameter("@triggerBy", Rule.TriggerBy))
            params.Add(New SqlParameter("@approveBy1a", Rule.ApproveBy1a))
            params.Add(New SqlParameter("@approveBy1b", Rule.ApproveBy1b))
            params.Add(New SqlParameter("@approveBy1c", Rule.ApproveBy1c))
            params.Add(New SqlParameter("@approveBy2a", Rule.ApproveBy2a))
            params.Add(New SqlParameter("@approveBy2b", Rule.ApproveBy2b))
            params.Add(New SqlParameter("@approveBy2c", Rule.ApproveBy2c))
            params.Add(New SqlParameter("@approveBy3", Rule.ApproveBy3))
            params.Add(New SqlParameter("@approveBy4", Rule.ApproveBy4))
            params.Add(New SqlParameter("@approveBy5", Rule.ApproveBy5))
            params.Add(New SqlParameter("@fromAccountID", Rule.FromAccountID))
            params.Add(New SqlParameter("@toType", Rule.ToType))
            params.Add(New SqlParameter("@toID", Rule.ToID))
            params.Add(New SqlParameter("@amountFiat", Rule.AmountFiat))
            params.Add(New SqlParameter("@dayInterval", Rule.DayInterval))

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomerApprovalRule", params.ToArray)

            Rule.ID = DT.Rows(0)("id")
            If Rule.status <> eStatus.Deleted Then
                Rule.status = eStatus.Existing
            End If
            output.rule = Rule

            SessionBasket.GetCustomerApprovalRule(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing
        Else
            output.errors = errors
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveCustomer(Request As HttpRequestMessage, req As SaveCustomerInput) As HttpResponseMessage
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim superUser As Boolean = SessionBasket.CurrentVisitor.User.SuperUser

        Dim customer = req.customer

        Dim output As New SaveCustomerResult

        'Dim keyID As String = ""
        'Dim tempKeyID As String = ""
        'Dim refundKeyID As String = ""

        If output.authentication Is Nothing AndAlso req.authentication IsNot Nothing Then
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "SaveCustomer", 0, "Authentication Needed")
            output.authentication = auth
        End If

        If output.authentication Is Nothing OrElse output.authentication.success Then
            If superUser Then
                'If customer.entryWalletPrivateKey <> "" Then
                '    Dim vault As New DataManager(Nothing) With {
                '        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                '        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                '        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


                '    If C.allowReserve AndAlso String.IsNullOrEmpty(C.EntryWallet.PrivateKeyID) = False Then
                '        vault.RemoveData(New StorageKey(C.EntryWallet.PrivateKeyID))
                '    End If

                '    Dim temp As IStorageKey = vault.AddString(customer.entryWalletPrivateKey)
                '    keyID = temp.EncodedKey
                'End If

                'If customer.tempWalletPrivateKey <> "" Then
                '    Dim vault As New DataManager(Nothing) With {
                '        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                '        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                '        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


                '    If String.IsNullOrEmpty(C.TempWalletPrivateKeyID) = False Then
                '        vault.RemoveData(New StorageKey(C.TempWalletPrivateKeyID))
                '    End If

                '    Dim temp As IStorageKey = vault.AddString(customer.tempWalletPrivateKey)
                '    tempKeyID = temp.EncodedKey
                'End If

                'If customer.refundWalletPrivateKey <> "" Then
                '    Dim vault As New DataManager(Nothing) With {
                '        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                '        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                '        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


                '    If String.IsNullOrEmpty(C.RefundWalletPrivateKeyID) = False Then
                '        vault.RemoveData(New StorageKey(C.RefundWalletPrivateKeyID))
                '    End If

                '    Dim temp As IStorageKey = vault.AddString(customer.refundWalletPrivateKey)
                '    refundKeyID = temp.EncodedKey
                'End If

            End If

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", C.ID))
            'params.Add(New SqlParameter("@activeStatus", C.ActiveStatus))
            params.Add(New SqlParameter("@versionStamp", C.TimeStamp))

            If superUser Then
                params.Add(New SqlParameter("@name", customer.name))
                params.Add(New SqlParameter("@tag", customer.tag))
                If customer.tierID > 0 Then params.Add(New SqlParameter("@tierID", customer.tierID))
                params.Add(New SqlParameter("@maxEthGasPrice", customer.maxEthGasPrice))
                'params.Add(New SqlParameter("@entryWallet", customer.entryWallet.Trim))  'TODO: validate wallet type
                params.Add(New SqlParameter("@tempWallet", customer.tempWallet.Trim))  'TODO: validate wallet type
                params.Add(New SqlParameter("@refundWallet", customer.refundWallet.Trim))  'TODO: validate wallet type
                'If keyID <> "" Then
                '    params.Add(New SqlParameter("@privateKeyID", keyID))
                '    C.EntryWallet.PrivateKeyID = keyID
                'End If
                'If tempKeyID <> "" Then
                '    params.Add(New SqlParameter("@tempWalletPrivateKeyID", tempKeyID))
                '    C.TempWalletPrivateKeyID = tempKeyID
                'End If
                'If refundKeyID <> "" Then
                '    params.Add(New SqlParameter("@refundWalletPrivateKeyID", refundKeyID))
                '    C.RefundWalletPrivateKeyID = refundKeyID
                'End If
                params.Add(New SqlParameter("@tempWalletAgreementHook", customer.tempWalletAgreementHook.Trim))
                params.Add(New SqlParameter("@tempWalletRightSignatureAPI", customer.tempWalletRightSignatureAPI.Trim))
                'params.Add(New SqlParameter("@serviceWallet", customer.serviceWallet.Trim))  'TODO: validate wallet type
                'params.Add(New SqlParameter("@feeServiceWallet", customer.feeServiceWallet.Trim))
                params.Add(New SqlParameter("@serviceFee", customer.serviceFee))
                params.Add(New SqlParameter("@taxFee", customer.taxFee))
                params.Add(New SqlParameter("@exchangeFee", customer.exchangeFee))

                params.Add(New SqlParameter("@signerName", customer.signerName.Trim))
                params.Add(New SqlParameter("@signerEmail", customer.signerEmail.Trim))

                params.Add(New SqlParameter("@backupWalletETH", customer.backupWalletETH))
                params.Add(New SqlParameter("@backupWalletBTC", customer.backupWalletBTC))
                params.Add(New SqlParameter("@feeReplenishMin", customer.feeReplenishMin))
                params.Add(New SqlParameter("@feeExchange", customer.feeExchange))
                params.Add(New SqlParameter("@feeExchangeMin", customer.feeExchangeMin))
                params.Add(New SqlParameter("@feeExchangeMax", customer.feeExchangeMax))
                params.Add(New SqlParameter("@feeExchangeType", customer.feeExchangeType))
                params.Add(New SqlParameter("@feeWallet", customer.feeWallet))
                params.Add(New SqlParameter("@feeWalletMax", customer.feeWalletMax))
                params.Add(New SqlParameter("@feeWalletMin", customer.feeWalletMin))
                params.Add(New SqlParameter("@feeWalletType", customer.feeWalletType))
                params.Add(New SqlParameter("@feeAnonymous", customer.feeAnonymous))
                params.Add(New SqlParameter("@feeAnonymousMin", customer.feeAnonymousMin))
                params.Add(New SqlParameter("@feeAnonymousMax", customer.feeAnonymousMax))
                params.Add(New SqlParameter("@feeAnonymousType", customer.feeAnonymousType))
                params.Add(New SqlParameter("@feeCard", customer.feeCard))
                params.Add(New SqlParameter("@feeCardType", customer.feeCardType))
                params.Add(New SqlParameter("@feeWithdrawCB", customer.feeWithdrawCB))
                params.Add(New SqlParameter("@feeWithdrawCBMin", customer.feeWithdrawCBMin))
                params.Add(New SqlParameter("@feeWithdrawCBMax", customer.feeWithdrawCBMax))
                params.Add(New SqlParameter("@feeWithdrawCBType", customer.feeWithdrawCBType))
                params.Add(New SqlParameter("@feeWithdrawSWusdc", customer.feeWithdrawSWusdc))
                params.Add(New SqlParameter("@feeWithdrawSWusdcMin", customer.feeWithdrawSWusdcMin))
                params.Add(New SqlParameter("@feeWithdrawSWusdcMax", customer.feeWithdrawSWusdcMax))
                params.Add(New SqlParameter("@feeWithdrawSWusdcType", customer.feeWithdrawSWusdcType))
                params.Add(New SqlParameter("@feeWithdrawSWoth", customer.feeWithdrawSWoth))
                params.Add(New SqlParameter("@feeWithdrawSWothMin", customer.feeWithdrawSWothMin))
                params.Add(New SqlParameter("@feeWithdrawSWothMax", customer.feeWithdrawSWothMin))
                params.Add(New SqlParameter("@feeWithdrawSWothType", customer.feeWithdrawSWothType))

                If customer.outgoingAgreements Then
                    params.Add(New SqlParameter("@outgoingAgreements", 1))
                Else
                    params.Add(New SqlParameter("@outgoingAgreements", 0))
                End If
            End If

            params.Add(New SqlParameter("@company", customer.company))
            params.Add(New SqlParameter("@address1", customer.address1))
            params.Add(New SqlParameter("@address2", customer.address2))
            params.Add(New SqlParameter("@city", customer.city))
            params.Add(New SqlParameter("@state", customer.state))
            params.Add(New SqlParameter("@zip", customer.zip))
            params.Add(New SqlParameter("@country", customer.country))
            params.Add(New SqlParameter("@phone", customer.phone))
            params.Add(New SqlParameter("@accountingCompanyPublic", customer.accountingCompanyPublic.Replace(" ", "")))
            params.Add(New SqlParameter("@accountingCompanyPrivate", customer.accountingCompanyPrivate.Replace(" ", "")))
            params.Add(New SqlParameter("@accountingProxyPrivateID", customer.accountingProxyPrivateID))
            params.Add(New SqlParameter("@accountingProxyPublicID", customer.accountingProxyPublicID))
            params.Add(New SqlParameter("@accountingInvoiceToAccountID", customer.accountingInvoiceToAccountID))
            params.Add(New SqlParameter("@language", C.DefaultLanguage))
            params.Add(New SqlParameter("@historyDays", C.HistoryDays))
            params.Add(New SqlParameter("@exchangeProviderAppID", customer.exchangeProviderAppID))

            'C.ActiveStatus = customer.activeStatus
            C.Name = customer.name
            C.Tag = customer.tag
            C.MaxEthGasPrice = customer.maxEthGasPrice
            If customer.tierID > 0 Then C.TierID = customer.tierID
            'C.EntryWallet.Address = customer.entryWallet
            C.TempWallet = customer.tempWallet
            C.TempWalletAgreementHook = customer.tempWalletAgreementHook
            C.TempWalletRightSignatureAPI = customer.tempWalletRightSignatureAPI
            C.RefundWallet = customer.refundWallet
            'C.ServiceWallet = customer.serviceWallet
            C.ServiceFee = customer.serviceFee
            C.TaxFee = customer.taxFee
            C.ExchangeFee = customer.exchangeFee
            C.company = customer.company
            C.phone = customer.phone
            C.country = customer.country
            C.address1 = customer.address1
            C.address2 = customer.address2
            C.city = customer.city
            C.state = customer.state
            C.zip = customer.zip
            C.SignerName = customer.signerName
            C.SignerEmail = customer.signerEmail
            C.OutgoingAgreements = customer.outgoingAgreements
            C.BackupWalletETH = customer.backupWalletETH
            C.BackupWalletBTC = customer.backupWalletBTC
            C.AccountingCompanyPublic = customer.accountingCompanyPublic.Replace(" ", "")
            C.AccountingCompanyPrivate = customer.accountingCompanyPrivate.Replace(" ", "")
            C.AccountingProxyPrivateID = customer.accountingProxyPrivateID
            C.AccountingProxyPublicID = customer.accountingProxyPublicID
            C.AccountingInvoiceToAccountID = customer.accountingInvoiceToAccountID

            'C.FeeServiceWallet = Customer.FeeServiceWallet
            C.feeReplenishMin = customer.feeReplenishMin
            C.feeExchange = customer.feeExchange
            C.feeExchangeMin = customer.feeExchangeMin
            C.feeExchangeMax = customer.feeExchangeMax
            C.feeExchangeType = customer.feeExchangeType
            C.feeWallet = customer.feeWallet
            C.feeWalletMax = customer.feeWalletMax
            C.feeWalletMin = customer.feeWalletMin
            C.feeWalletType = customer.feeWalletType
            C.feeAnonymous = customer.feeAnonymous
            C.feeAnonymousMin = customer.feeAnonymousMin
            C.feeAnonymousMax = customer.feeAnonymousMax
            C.feeAnonymousType = customer.feeAnonymousType
            C.feeWithdrawCB = customer.feeWithdrawCB
            C.feeWithdrawCBType = customer.feeWithdrawCBType
            C.feeWithdrawCBMax = customer.feeWithdrawCBMax
            C.feeWithdrawCBMin = customer.feeWithdrawCBMin
            C.feeWithdrawSWusdc = customer.feeWithdrawSWusdc
            C.feeWithdrawSWusdcType = customer.feeWithdrawSWusdcType
            C.feeWithdrawSWusdcMax = customer.feeWithdrawSWusdcMax
            C.feeWithdrawSWusdcMin = customer.feeWithdrawSWusdcMin
            C.feeWithdrawSWoth = customer.feeWithdrawSWoth
            C.feeWithdrawSWothType = customer.feeWithdrawSWothType
            C.feeWithdrawSWothMax = customer.feeWithdrawSWothMax
            C.feeWithdrawSWothMin = customer.feeWithdrawSWothMin
            C.feeCard = customer.feeCard
            C.feeCardType = customer.feeCardType
            C.DefaultLanguage = customer.defaultLanguage
            C.HistoryDays = customer.historyDays
            C.ExchangeProviderAppID = customer.exchangeProviderAppID

            'If chkConfirmOutgoing.Enabled Then
            '    C.ConfirmPaymentSMS = chkConfirmOutgoing.Checked
            '    C.SigninAlertSMS = chkSigninAlertSMS.Checked
            'End If

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
            C.TimeStamp = DT.Rows(0).Item("timeStamp")

            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor

            output.customer = New Customer.CustomerView3(SessionBasket.CurrentVisitor.ActiveCustomer)
        End If


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function GetQBUrl(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetQBUrlResult
        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        If C.AccountingCompanyPublic.Replace(" ", "") <> "" Then
            Dim X As New QbOnline.QbMain
            Dim URL As String = X.GetLoginLinkUri(C.AccountingCompanyPublic.Replace(" ", ""), "")
            output.qbPublicURL = URL
        End If

        If C.AccountingCompanyPrivate.Replace(" ", "") <> "" Then
            Dim X As New QbOnline.QbMain
            Dim URL As String = X.GetLoginLinkUri(C.AccountingCompanyPrivate.Replace(" ", ""), "")
            output.qbPrivateURL = URL
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function ResetQbCache(Request As HttpRequestMessage) As HttpResponseMessage
        SessionBasket.ResetQbCache()

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function DelinkQB(Request As HttpRequestMessage) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        SessionBasket.ResetQbCache()

        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", C.ID))
        Dim dt As DataTable = DB.ExecuteDT(CN, "spClearAccountingToken", params.ToArray)
        C.TimeStamp = dt.Rows(0).Item("timeStamp")
        C.AccountingCompanyPrivate = ""
        C.AccountingProxyPrivateID = 0
        C.AccountingTokenPrivate = ""

        SessionBasket.Addresses = Nothing
        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function NewQBcategory(Request As HttpRequestMessage, req As NewQBcategoryInput) As HttpResponseMessage
        Dim comp As String = ""
        Dim token As String = ""
        Dim proxy As String = ""

        If req.privateCategory Then
            token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
            comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
            proxy = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate

            Dim client As New QbOnline.QbMain
            Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token, proxy)

            'client.CreateCategory(qbClient, QbOnline.QbMain.eAccountType.Income, hActionValue2.Value, QbOnline.QbMain.eAccountClassification.Revenue)
            client.CreateCategory(qbClient, req.accountType, req.name, req.categoryType)
            SessionBasket.ResetQbCache()
        End If

        If req.publicCategory Then
            token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
            comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
            proxy = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic

            Dim client As New QbOnline.QbMain
            Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token, proxy)

            'client.CreateCategory(qbClient, QbOnline.QbMain.eAccountType.Income, hActionValue2.Value, QbOnline.QbMain.eAccountClassification.Revenue)
            client.CreateCategory(qbClient, req.accountType, req.name, req.categoryType)
            SessionBasket.ResetQbCache()
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GenerateMerchantAPI(Request As HttpRequestMessage, req As GenerateMerchantAPIInput) As HttpResponseMessage
        Dim output As New GenerateMerchantAPIResult
        Dim errors As New List(Of DataItem)

        Dim auth = restUsers.AuthenticationNeeded(Request, req.Authentication, "merchantAPI", 0, "Authentication Needed")
        output.authentication = auth

        If output.authentication.success Then
            Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
            If ActiveCustomer.MerchantApiKey = "" Then
                ActiveCustomer.MerchantApiKey = Guid.NewGuid.ToString
            End If

            Dim key As Byte()
            ReDim key(32)
            Dim generator = System.Security.Cryptography.RandomNumberGenerator.Create()
            generator.GetBytes(key)
            ActiveCustomer.MerchantApiSecret = Convert.ToBase64String(key)

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", ActiveCustomer.ID))
            params.Add(New SqlParameter("@MerchantApiKey", ActiveCustomer.MerchantApiKey))
            params.Add(New SqlParameter("@merchantApiSecret", ActiveCustomer.MerchantApiSecret))

            params.Add(New SqlParameter("@versionStamp", ActiveCustomer.TimeStamp))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
            ActiveCustomer.TimeStamp = DT.Rows(0).Item("timeStamp")

            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor

            output.apikey = ActiveCustomer.MerchantApiKey
            output.secretKey = ActiveCustomer.MerchantApiSecret
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveAccountingInvoiceToAccountID(Request As HttpRequestMessage, req As SaveAccountingInvoiceToAccountIDInput) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim U As User = SessionBasket.CurrentVisitor.User
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", C.ID))
        params.Add(New SqlParameter("@activeStatus", C.ActiveStatus))
        params.Add(New SqlParameter("@versionStamp", C.TimeStamp))
        params.Add(New SqlParameter("@accountingInvoiceToAccountID", req.accountID))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)
        C.TimeStamp = DT.Rows(0).Item("timeStamp")
        C.AccountingInvoiceToAccountID = req.accountID

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GetMerchantSettings(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetMerchantSettingsResult
        output.apiKey = SessionBasket.CurrentVisitor.ActiveCustomer.MerchantApiKey
        output.Settings = SessionBasket.MerchantSettings(SessionBasket.CurrentVisitor.ActiveCustomer.ID)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveMerchantSettings(Request As HttpRequestMessage, Settings As MerchantSettings) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Settings.Save(CN)

        SessionBasket.MerchantSettings(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function
End Class
