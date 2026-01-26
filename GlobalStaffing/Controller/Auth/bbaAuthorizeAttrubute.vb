Imports System.Net.Http
Imports System.Web.Http
Imports System.Web.Http.Controllers

Namespace Controller.Auth
    Public Class bbaAuthorizeAttrubute
        Inherits AuthorizeAttribute

        Private errText As String = ""
        Protected Overrides Function IsAuthorized(actionContext As HttpActionContext) As Boolean
            'Dim currentIdentity = actionContext.RequestContext.Principal.Identity
            Dim p = actionContext.RequestContext.Principal
            Dim goodToGo As Boolean = False
            Dim methodName As String = ""
            Dim errText As String = ""

            If p.IsInRole("system") = False Then
                errText = "System is offline"
            End If

            If String.IsNullOrEmpty(errText) Then
                methodName = DirectCast(actionContext.ActionDescriptor, System.Web.Http.Controllers.ReflectedHttpActionDescriptor).ActionName
                Select Case methodName.ToLower
                    Case "estimatetransaction", "createtransaction", "saveaccount", "saveaccountbulk", "saveapp", "savetransferrule", "saveapprovalrules", "savetransaction", "saveschedule", "createcredit", "getcustomersforcredit", "availableexchangeproviders",
                         "mpcstartwalletcreation", "mpcgettransactionsigningdetails", "mpcstarttransactionsigning", "mpcfinishtransactionsigning", "processtransactionapproval", "processtransactionsignature", "processtransactionrecovery",
                         "mpckeyvalidationgetmessage", "mpckeyvalidationstartsigning", "mpckeyvalidationfinishsigning"
                        'strict access
                        If p.IsInRole("customer") AndAlso p.IsInRole("kycCustomer") Then
                            goodToGo = True
                        End If
                    Case "savekyc", "savekycdoc"
                        'bypass kyc
                        If p.IsInRole("customer") Then
                            goodToGo = True
                        End If
                    Case Else
                        goodToGo = True
                End Select
            End If


            If Not goodToGo Then
                If errText = "" Then
                    If p.IsInRole("customer") = False AndAlso p.IsInRole("viewCustomer") = False Then
                        errText = "Account is locked"
                    ElseIf p.IsInRole("kycUser") = False Then
                        errText = "KYC Block"
                    ElseIf p.IsInRole("kycCustomer") = False Then
                        errText = "Account KYC Block"
                    ElseIf p.IsInRole("customer") = False Then
                        errText = "Account is in view only state"
                    Else
                        errText = "unauthorized route"
                    End If
                End If
                Me.errText = errText
                Return False

            Else
                Select Case methodName.ToLower
                    Case "availablebalance", "gasheatmap", "qrimg", "checkproxy", "checkappapi", "getwallet", "availablefees", "availablefee", "getdictionary"
                        'common old - open permissions
                        Return True
                    Case "getcountries", "getstatesbycountry", "gettoken", "refreshtoken", "availablenetworks", "writelog", "sethandshakevalue", "gethandshakevalue"
                        'common new - open permissions
                        Return True
                    Case "gettransactionfees", "gettransactionfeedetails", "savereplenishamount", "replenishfeeaccount"
                        'billing new
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "billingeditfeereplenish", "billingsavefeereplenish", "billingsavefeereplenishamount", "billinggetfeedetails"
                        'billing old
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "walletsort", "walletforcebalancerefresh", "walletpreparefundcard", "walletinitiatefundcard", "walletcalctransferamount", "walletpreparetransfer", "walletstarttransfervalidate",
                         "walletstarttransfer", "walletgetrecent"
                        'wallets old
                        If p.IsInRole("AllowInvoices") OrElse p.IsInRole("AllowInternalInvoices") Then
                            Return True
                        End If
                    Case "accountssearch", "accountsedit", "accountssave", "accountsremove", "accountsbankaccount", "accountswyrebank", "accountsexport", "accountsgetbitpaycode", "accountsgetarchivewallets"
                        'accounts old
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "getaccounts", "getappbalancetimeline", "gettotalbalancetimeline", "refreshspritzuser", "requestspritzuserkey", "gettransferrule", "getgasbalance"
                        'accounts new - open permission
                        Return True
                    Case "getapps", "getplaids", "getbankaccount", "getproxies", "getdebitcards", "saveapp",
                         "mpcstartwalletcreation", "checkexchangewhitelistwallet"
                        If p.IsInRole("AllowAccounts") OrElse p.IsInRole("AllowProfiles") Then
                            Return True
                        End If
                    Case "walletexport"
                        If p.IsInRole("AllowAccounts") Then
                            Return True
                        End If
                    Case "mpcgettransactionsigningdetails", "mpcstarttransactionsigning", "mpcfinishtransactionsigning",
                         "mpckeyvalidationgetmessage", "mpckeyvalidationstartsigning", "mpckeyvalidationfinishsigning"
                        'accounts new
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "saveaccount", "saveaccountbulk", "wyrebankpaymentmethod", "saveaccountsortorder", "mapappnftdeposit"
                        'accounts new
                        If p.IsInRole("AllowAccounts") OrElse p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "savetransferrule"
                        If p.IsInRole("AllowTransferRules") Then
                            Return True
                        End If
                    Case "getwyredeposits", "savewyredeposit"
                        'deposits new
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "depositwyredepositlist", "deposibuildwyredepositbox", "depositsavewyredeposit", "depositssearch", "depositsrenderhtml"
                        'deposits old
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "depositschedulesearch", "depositscheduleedit", "depositschedulesave", "depositscheduleremove", "depositscheduleactiveflag", "depositschedulesingletransfer"
                        'deposit schedule old
                        If p.IsInRole("AllowDepositSchedule") Then
                            Return True
                        End If
                    Case "giftcardgetcard", "giftcardgetfees", "giftcardinititate", "giftcardsearch", "giftcardmark", "giftcaredit", "giftcarsave", "giftcardgetlist", "giftcardgetfilters"
                        'gift cards old
                        If p.IsInRole("AllowProfiles") AndAlso p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "profilesedit", "profilessave", "profilesremove", "profilesqburl", "profilesactiveflag", "profilesavailablenetwork"
                        'profiles old
                        If p.IsInRole("AllowProfiles") Then
                            Return True
                        End If
                    Case "getprofiles", "getprofiletypes", "getspritzbilltypes", "getspritzinstitutions", "getspritzbillaccounts"
                        'profiles new
                        If p.IsInRole("AllowInvoices") OrElse p.IsInRole("AllowInternalInvoices") OrElse p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "saveprofile", "getwalletdetails", "createspritzuser"
                        'profiles new
                        If p.IsInRole("AllowProfiles") Then
                            Return True
                        End If
                    Case "recipientsedit", "recipientssave", "recipientsremove", "recipientsgetqblookup"
                        'recipients old
                        If p.IsInRole("AllowRecipient") Then
                            Return True
                        End If
                    Case "recipientsget"
                        'recipients new
                        If p.IsInRole("AllowRecipient") OrElse p.IsInRole("AllowInvoices") OrElse p.IsInRole("AllowInternalInvoices") OrElse p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "recipientsave", "recipientcustomersearch", "saverecipientcategory", "getrecipientcategories"
                        'recipients new
                        If p.IsInRole("AllowRecipient") Then
                            Return True
                        End If
                    Case "scheduleedit", "schedulesave", "scheduleremove"
                        'schedule old
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "transactionssearch", "transactionsrenderinvoice", "transactionssavenote", "transactionssaveinvoice", "transactionsinvoiceid", "transactionsresetinvoiceid", "transactionscancelinvoiceid",
                         "transactionsmissingtransactions", "transactionsmapmissingtransactions", "transactionstransferstatus", "transactionstransactionstate", "transactionssaveqbstatus", "getuserprofiles"
                        'transactions old
                        If p.IsInRole("AllowInvoices") OrElse p.IsInRole("AllowInternalInvoices") Then
                            Return True
                        End If
                    Case "transactionsgetinvoices", "requestinvoicepayment", "saveselectedinvoicepayment", "gettransactions", "getcustomviews", "savecustomview"
                        'transactions new - open permissions
                        Return True
                    Case "transactionssaveinvoicev2", "savetransaction", "getreciept", "savereceipt",
                         "tasktransferstatus", "saveqbostatus", "findunclaimedtransactionsforinvoice", "maptransactiontoinvoice", "saveschedule"
                        'transactions new
                        If p.IsInRole("AllowInvoices") OrElse p.IsInRole("AllowInternalInvoices") Then
                            Return True
                        End If
                    Case "transferrenderinvoice", "transferrenderlastinvoice", "transfersave", "transferinitiate", "transferinitiatequickpay", "transfertransfereta", "transferestimatetotal", "transferpreparequickpay"
                        'pay old
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "estimatetransaction", "createtransaction", "convertamount", "createcredit", "getcustomersforcredit", "processtransactionapproval", "processtransactionsignature", "processtransactionrecovery"
                        'pay new
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "availableexchangeproviders", "getdestinationwalletorigins"
                        Return True
                    Case "userslogin", "userslogoff", "usersregister", "savecustomerpin", "savecustomergroup", "savekyc", "sessionsettings", "getcaptchakey", "savekycdoc", "usersgetkyc", "userstempinfo", "getannouncement", "saveannouncement", "getuniqueid",
                         "getcredentials", "updatecredentials", "makecredentialoptions", "makecredential", "assertionoptions", "makeassertion"
                        'users new - open permissions
                        Return True
                    Case "changepassword", "resetpin", "reset2fa", "resetquestions", "saveemailsecuritycode", "verifyphoneemail"
                        'users new - check inside logic
                        Return True
                    Case "getusers", "saveuser", "savecustomermaster", "sendinvite", "saveuserprofiles"
                        'users new
                        If p.IsInRole("AllowUsers") Then
                            Return True
                        End If
                    Case "usersclosecustomer"
                        If p.IsInRole("Master") Then Return True
                    Case "unblockuser", "backofficegetusers", "backofficegetuserdetails", "themes", "verifyidentity", "savecustomertier", "savecustomerstatus", "createnewcustomer", "savekycstaus",
                         "getmonitorrules", "getmonitoralerts", "getkycrejectreasons", "savekycrule", "getkycs",
                         "getcustomers", "savecustomers"
                        'kyc new
                        If p.IsInRole("master") AndAlso p.IsInRole("AllowMasterUsers") Then
                            Return True
                        End If

                    Case "usersedit", "userssave", "userspassword", "usersresetpin", "usersreset2fa", "userssavenotifications", "userssaveconfirmpayment", "usersremopve", "userschangemaster", "userschangegroup",
                         "userspincustomer", "usersavailablecompanies", "usersinvalidatedevice", "usersunblock", "usersedituserprofiles", "userssaveuserprofiles", "usersavedevice", "userssendinvite",
                         "usersuserlookup", "userstransactionapprovalrules", "userssavecustomerapprovalrule", "usersgeneratemerchantapi",
                         "userspreparemerchantcard", "userssavemerchantcard"
                        'users old
                        If p.IsInRole("AllowUsers") Then
                            Return True
                        End If
                    Case "gettransactionapprovals", "savetransactionapproval"
                        Return True
                    Case "userssavetransactionapproval"
                        'users old
                        If p.IsInRole("AllowTransfer") OrElse p.IsInRole("AllowUsers") Then
                            Return True
                        End If
                    Case "kycsearch", "kycsavekycstatus", "kycupload", "kycverifystart", "kycvalidate", "kycdetails", "kycmonitoralerts", "kycbuildrequesttierbox", "kycrequesttiersave",
                         "kycdocmark", "kycstatuschange", "kyctierchange", "kycrulesave"
                        'kyc old
                        If p.IsInRole("master") Then
                            Return True
                        End If
                    Case "cashflowsearch", "cashflowsearchsuggest"
                        'cashflow old
                        If p.IsInRole("master") Then
                            Return True
                        End If
                    Case "proxysearch", "proxysaveitem", "proxycheckproxy", "proxyremove", "proxycreatezone", "proxycreateproxy"
                        'proxy old 
                        If p.IsInRole("master") Then
                            Return True
                        End If
                    Case "reservesendfunds"
                        'resever old 
                        If p.IsInRole("master") Then
                            Return True
                        End If
                    Case "settingsgetlookupdata", "getsettingsdata", "geteventlog", "getdevices", "savedevices", "getnotifications", "savenotifications", "getapprovalrules"
                        'settings new - open permissions
                        Return True
                    Case "saveapprovalrules", "generatemerchantapi", "getmerchantsettings", "savemerchantsettings"
                        'settings new 
                        If p.IsInRole("AllowUsers") Then
                            Return True
                        End If
                    Case "savecustomer"
                        'settings new 
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "resetqbcache", "delinkqb", "newqbcategory", "saveaccountinginvoicetoaccountid", "getqburl"
                        'settings new 
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "getswapliquiditiyoffers"
                        'invest
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "getinvestoffers", "getinvesttimeline", "getinvestpositions"
                        'invest
                        If p.IsInRole("AllowInvoices") OrElse p.IsInRole("AllowInternalInvoices") OrElse p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "gettickets", "getticketboards", "addticket", "createwyreuser", "getcustomersbyemail", "gettablecolumns", "availablenftview"
                        Return True
                    Case "savenft", "savenftwithdrawamount", "getnftdocument", "savenftdocument", "getnftstats", "getnfts", "savenftpaymentaccount", "getnftperfornace"
                        Return True
                    Case "getnftassetdetails", "getnftassettags", "getasanaprojectdata", "saveasanatask", "getnftlocations", "getnftlocationheatmap", "blockchainstats", "exportblockchainstats", "exportpoolpackage", "nftinvoicefilters", "nftinvoices", "getnftinvoicerules", "exportpoolearnings", "exportpoolpayout", "exportpoolpayoutchart", "getpoolpayoutorigin"
                        If p.IsInRole("AllowNftAssets") Then
                            Return True
                        End If
                    Case "poolpackages", "getnftstatsbygroup", "getnftasset", "poolearnings", "poolpayout"
                        'mining pool - check inside logic
                        Return True
                    Case "savenftpoolpackage"
                        If p.IsInRole("AllowNftAssetsEdit") AndAlso p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "savenftinvoicerules"
                        If p.IsInRole("AllowTransfer") Then
                            Return True
                        End If
                    Case "savenftasset", "savenftassettag", "savenftassettagorder", "savenftassetbulk", "getnftclients", "savenftclient", "mintnft", "savenftlocations",
                         "addnftassets", "savenftlocation", "exportnftassets", "addnftcoins"
                        If p.IsInRole("AllowNftAssetsEdit") Then
                            Return True
                        End If
                    Case "getcoinbalances", "dustaccounts"
                        If p.IsInRole("owner") Then
                            Return True
                        End If
                    Case "getreports", "runreport"
                        'reports new - check inside logic
                        Return True
                    Case Else
                        errText = "unexpected route"
                End Select


                If String.IsNullOrEmpty(errText) Then
                    errText = "not allowed"
                End If

                Me.errText = errText
                Return False
            End If

        End Function


        Protected Overrides Sub HandleUnauthorizedRequest(actionContext As HttpActionContext)
            Dim methodName = DirectCast(actionContext.ActionDescriptor, System.Web.Http.Controllers.ReflectedHttpActionDescriptor).ActionName
            actionContext.Response = actionContext.Request.CreateErrorResponse(Net.HttpStatusCode.Forbidden, errText)
        End Sub

    End Class
End Namespace