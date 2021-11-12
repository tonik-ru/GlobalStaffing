Imports System.Web
Imports System.Web.Services

Public Class mergeResource
    Implements System.Web.IHttpHandler

    Public Const Delimiter As String = ","
    Public Const EnableHttpCompression As Boolean = True
    Public cacheDuration As TimeSpan = TimeSpan.FromDays(7)

    Public Enum ResourceType
        None = 0
        TopCSS = 1
        BottomCSS = 2
        TopJS = 3
        BottomJS = 4
    End Enum

    Public Enum ContnetType
        None = 0
        CSS = 1
        JS = 2
    End Enum

    Public Class ContentTypes
        Public Const Css As String = "text/css"
        Public Const Js As String = "application/x-javascript"
        Public Const Err As String = "text/plain"
    End Class




    Sub ProcessRequest(ByVal context As HttpContext) Implements IHttpHandler.ProcessRequest
        Dim Theme As Theme = SessionBasket.CurrentTheme("")
        If Theme Is Nothing Then
            context.Response.ContentType = ContentTypes.Err
            context.Response.StatusCode = 500
            Exit Sub
        End If


        context.Response.ContentEncoding = Encoding.Default

        context.Response.Cache.SetExpires(DateTime.Now.Add(cacheDuration))
        context.Response.Cache.SetMaxAge(cacheDuration)
        context.Response.Cache.SetCacheability(HttpCacheability.Public) 'HttpCacheRevalidation.AllCaches )
        context.Response.Cache.VaryByHeaders("Accept-Encoding") = True

        Dim subjects As New List(Of String)
        Dim type As ContnetType = ContnetType.None
        Dim resourceType As ResourceType
        Dim langCode As String
        Dim version As String
        Try
            version = CInt(context.Request.QueryString("v"))
            resourceType = CType(context.Request.QueryString("type"), ResourceType)
            langCode = context.Request.QueryString("lang")
            If String.IsNullOrEmpty(langCode) Then langCode = "en"

            Select Case resourceType
                Case ResourceType.BottomCSS
                    type = ContnetType.CSS
                    context.Response.ContentType = ContentTypes.Css
                    'subjects.Add(context.Server.MapPath("~\Content\bootstrap_low.css"))
                    'subjects.Add(context.Server.MapPath("~\Content\webapp_low.css"))
                    'subjects.Add(context.Server.MapPath("~\ContentTheme\" & Theme.ID & "\webapp_low-theme.css"))
                    'subjects.Add(context.Server.MapPath("~\Content\webapp_low.css"))
                Case ResourceType.BottomJS
                    type = ContnetType.JS
                    context.Response.ContentType = ContentTypes.Js
                    subjects.Add(context.Server.MapPath("~\Scripts\overlaybox.js"))
                    subjects.Add(context.Server.MapPath("~\Scripts\webapp.js"))
                    'If context.Request.Browser.IsMobileDevice Then
                    '    subjects.Add(context.Server.MapPath("~\Scripts\mFingerControl.js"))
                    'End If
                Case ResourceType.TopCSS
                    type = ContnetType.CSS
                    context.Response.ContentType = ContentTypes.Css
                    'subjects.Add(context.Server.MapPath("~\Content\bootstrap.css"))
                    'subjects.Add(context.Server.MapPath("~\Content\Site.css"))
                    'subjects.Add(context.Server.MapPath("~\Content\webapp.css"))
                    'subjects.Add(context.Server.MapPath("~\ContentTheme\" & Theme.ID & "\webapp-theme.css"))

                Case ResourceType.TopJS
                    type = ContnetType.JS
                    context.Response.ContentType = ContentTypes.Js
            End Select

            version &= "-lng" & langCode

        Catch ex As Exception
            context.Response.ContentType = ContentTypes.Err
            context.Response.StatusCode = 500
            Exit Sub
        End Try

        If type = ContnetType.None OrElse Val(version) = 0 Then
            context.Response.ContentType = ContentTypes.Err
            context.Response.StatusCode = 500
            Exit Sub
        End If

        Dim output As StringBuilder = Nothing
        Dim cacheKey As String = "resouce" & Theme.ID & "-" & context.Request.QueryString("type") & "-v" & version & "-" & context.Request.Browser.IsMobileDevice

        output = context.Application.Item(cacheKey)
        If output Is Nothing Then
            output = New StringBuilder
            If context.Response.ContentType = ContentTypes.Js Then
                If WriteCompressedFiles(context, subjects, output) = False Then
                    context.Response.ContentType = ContentTypes.Err
                    context.Response.StatusCode = 500
                    Exit Sub
                End If
            Else
                For Each file As String In subjects
                    If IO.File.Exists(file) Then
                        If WriteCompressedFile(context, file, output) = False Then
                            context.Response.ContentType = ContentTypes.Err
                            context.Response.StatusCode = 500
                            Exit Sub
                        End If
                    End If
                Next
            End If
            If resourceType = ResourceType.TopJS Then
                Web.HttpContext.Current.Items("dictlanguage") = langCode
                output.Append(LanguageConstants(langCode))
            End If

            context.Application.Item(cacheKey) = output
        End If




        Dim incomingEtag As String = context.Request.Headers("If-None-Match")

        Dim etag As String = "\" & output.GetHashCode.ToString() & "\"

        context.Response.Cache.SetETag(etag)

        If String.Compare(incomingEtag, etag) = 0 Then
            context.Response.Clear()
            context.Response.StatusCode = System.Net.HttpStatusCode.NotModified
            context.Response.SuppressContent = True
        Else
            context.Response.Write(output)
        End If


        ' compress output if enabled
        If EnableHttpCompression Then
            Dim encodingsAccepted As String = context.Request.Headers("Accept-Encoding")
            If Not (String.IsNullOrEmpty(encodingsAccepted)) Then
                encodingsAccepted = encodingsAccepted.ToLowerInvariant()
                If (encodingsAccepted.Contains("deflate")) Then
                    context.Response.AppendHeader("Content-Encoding", "deflate")
                    context.Response.Filter = New System.IO.Compression.DeflateStream(context.Response.Filter, System.IO.Compression.CompressionMode.Compress)
                ElseIf (encodingsAccepted.Contains("gzip")) Then
                    context.Response.AppendHeader("Content-Encoding", "gzip")
                    context.Response.Filter = New System.IO.Compression.GZipStream(context.Response.Filter, System.IO.Compression.CompressionMode.Compress)
                End If
            End If
        End If

    End Sub

    ReadOnly Property IsReusable() As Boolean Implements IHttpHandler.IsReusable
        Get
            Return False
        End Get
    End Property


    Sub LogError(text As String)
        IO.File.AppendAllText("C:\log\mergeResourcError.txt", Now & " - " & text & vbCrLf)
    End Sub

    Public Function WriteCompressedFiles(ByVal context As HttpContext, ByVal fileNames As List(Of String), output As StringBuilder) As Boolean
        Try
            Dim temp As New StringBuilder
            For Each file As String In fileNames
                If IO.File.Exists(file) Then
                    Using reader As IO.StreamReader = New IO.StreamReader(file)
                        temp.Append(reader.ReadToEnd & vbCrLf)
                    End Using
                End If
            Next

            If context.Response.ContentType = ContentTypes.Css Then ' AndAlso fileName.Contains("_min") = False Then
                output.Append(StripWhitespace(temp.ToString, "", "") & vbCrLf)
            ElseIf context.Response.ContentType = ContentTypes.Js Then
                Dim minifier = New Microsoft.Ajax.Utilities.Minifier
                Dim s As New Microsoft.Ajax.Utilities.CodeSettings
                s.MinifyCode = True
                s.TermSemicolons = True
                Dim js As String = temp.ToString
                output.Append(minifier.MinifyJavaScript(js, s))
            Else
                output.Append(temp.ToString)
            End If

            Return True
        Catch ex As Exception
            context.Response.Clear()
            context.Response.ContentType = ContentTypes.Err
            context.Response.StatusCode = 500
            context.Response.Write(ex.Message)
            LogError(Join(fileNames.ToArray, ",") & ex.Message)

            Return False
        End Try
    End Function

    Public Function WriteCompressedFile(ByVal context As HttpContext, ByVal fileName As String, output As StringBuilder) As Boolean

        '  string path = HttpContext.Current.Server.MapPath(file);
        Try
            Dim folder As String = IO.Path.GetDirectoryName(fileName)
            Dim file As String = IO.Path.GetFileName(fileName)
            Using reader As IO.StreamReader = New IO.StreamReader(fileName)
                If context.Response.ContentType = ContentTypes.Css Then ' AndAlso fileName.Contains("_min") = False Then
                    output.Append(StripWhitespace(reader.ReadToEnd, folder, file) & vbCrLf)
                ElseIf context.Response.ContentType = ContentTypes.Js Then
                    Dim minifier = New Microsoft.Ajax.Utilities.Minifier
                    Dim s As New Microsoft.Ajax.Utilities.CodeSettings
                    s.MinifyCode = True
                    s.TermSemicolons = True
                    Dim js As String = reader.ReadToEnd
                    output.Append(minifier.MinifyJavaScript(js, s))
                Else
                    output.Append(reader.ReadToEnd)
                End If
            End Using

            Return True
        Catch ex As Exception
            context.Response.Clear()
            context.Response.ContentType = ContentTypes.Err
            context.Response.StatusCode = 500
            context.Response.Write(ex.Message)
            LogError(fileName & ex.Message)

            Return False
        End Try

    End Function


    Private Function StripWhitespace(body As String, folder As String, file As String) As String
        body = Regex.Replace(body, "[a-zA-Z]+#", "#")
        body = Regex.Replace(body, "[\n\r]+\s*", String.Empty)
        body = Regex.Replace(body, "\s+", " ")
        body = Regex.Replace(body, "\s?([:,;{}])\s?", "$1")
        body = body.Replace(";}", "}")
        body = Regex.Replace(body, "([\s:]0)(px|pt|%|em)", "$1")

        ' Remove comments from CSS
        body = Regex.Replace(body, "/\*[\d\D]*?\*/", String.Empty)

        body = body.Replace("  ", String.Empty)
        body = body.Replace(Environment.NewLine, String.Empty)
        body = body.Replace(vbTab, String.Empty)

        'If file.EndsWith("user2.css") Then
        '    'skip url with http, ", '
        '    body = Regex.Replace(body, "url\(((?!http)(?!\/)(?!\"")(?!\'))", "url(/portals/" & folder & "/$1")
        'End If
        'If file.EndsWith("m-style.css") Then
        '    body = Regex.Replace(body, "url\(([m]\-)", "url(/portals/" & folder & "/../mobile/$1")
        'End If
        'body = Regex.Replace(body, "url\(([hbfsg]\-)", "url(/portals/" & folder & "/$1")


        'body = body.Replace(" {", "{")
        'body = body.Replace(" :", ":")
        'body = body.Replace(": ", ":")
        'body = body.Replace(", ", ",")
        'body = body.Replace("; ", ";")
        'body = body.Replace(";}", "}")

        'sometimes found when retrieving CSS remotely
        'body = body.Replace("?", String.Empty)

        'body = Regex.Replace(body, "(?<=[>])\s{2,}(?=[<])|(?<=[>])\s{2,}(?=&nbsp;)|(?<=&ndsp;)\s{2,}(?=[<])", String.Empty)

        'Remove comments from CSS
        'body = Regex.Replace(body, "/\*[\d\D]*?\*/", String.Empty)

        Return body

    End Function

    Private Function LanguageConstants(LangCode As String) As String
        Dim out As New StringBuilder
        Try
            out.Append("langdict = {};")
            out.Append("iconset = {};")

            'icons
            out.Append("iconset.checkanim = ""<label class='icon-checkanim' for='check'><div class='check-icon'></div></label>""; ")

            'common
            out.Append("langdict.gl_Remove = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Remove") & """; ")
            out.Append("langdict.gl_Cancel = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Cancel") & """; ")
            out.Append("langdict.gl_Save = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Save") & """; ")
            out.Append("langdict.gl_Saving = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Saving") & """; ")
            out.Append("langdict.gl_Confirm = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Confirm") & """; ")
            out.Append("langdict.gl_Close = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Close") & """; ")
            out.Append("langdict.gl_Agree = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Agree") & """; ")
            out.Append("langdict.gl_Disagree = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Disagree") & """; ")
            out.Append("langdict.gl_New = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New") & """; ")
            out.Append("langdict.gl_Edit = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Edit") & """; ")
            out.Append("langdict.gl_Add = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add") & """; ")
            out.Append("langdict.gl_AddNew = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Add New") & """; ")
            out.Append("langdict.gl_Done = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Done") & """; ")
            out.Append("langdict.gl_Create = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Create") & """; ")
            out.Append("langdict.gl_2fa = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Two-Factor Authentication") & """; ")
            out.Append("langdict.gl_2faRestarted = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Two-factor Authentication Restarted") & """; ")
            out.Append("langdict.gl_proceedQuestion = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Are you sure you want to proceed") & """; ")
            out.Append("langdict.gl_notapplicable = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "not applicable") & """; ")
            out.Append("langdict.gl_Settings = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Settings") & """; ")
            out.Append("langdict.gl_Signout = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Sign out") & """; ")
            out.Append("langdict.gl_AllAccounts = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "All Accounts") & """; ")
            out.Append("langdict.gl_RecentAccounts = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Recent Accounts") & """; ")
            out.Append("langdict.gl_ClearAll = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Clear All") & """; ")
            out.Append("langdict.gl_Search = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Search") & """; ")
            out.Append("langdict.gl_Link = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Link") & """; ")
            out.Append("langdict.gl_Accounts = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Accounts") & """; ")
            out.Append("langdict.gl_Leaveaccount = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Leave account") & """; ")
            out.Append("langdict.gl_BalanceUpdated = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Balance Updated") & """; ")
            out.Append("langdict.gl_balancenew = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Your new account balance") & """; ")
            out.Append("langdict.gl_balanceold = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Your old account balance") & """; ")
            out.Append("langdict.gl_Fee = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Fee") & """; ")
            out.Append("langdict.gl_Activate = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Activate") & """; ")
            out.Append("langdict.gl_Deactivate = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Deactivate") & """; ")
            out.Append("langdict.gl_Amount = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Amount") & """; ")
            out.Append("langdict.gl_PayingAmount = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Paying amount") & """; ")
            out.Append("langdict.gl_Token = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Token") & """; ")
            out.Append("langdict.gl_PrivateKey = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Private Key") & """; ")
            out.Append("langdict.gl_NewAccount = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Account") & """; ")
            out.Append("langdict.gl_EditAccount = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Edit Account") & """; ")
            out.Append("langdict.gh_checkingProgress = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "checkingProgress") & """; ")
            out.Append("langdict.gl_From = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "From") & """; ")
            out.Append("langdict.gl_To = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "To") & """; ")
            out.Append("langdict.gl_Download = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Download") & """; ")
            out.Append("langdict.gl_Replenish = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Replenish") & """; ")
            out.Append("langdict.gl_Initiate = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Initiate") & """; ")
            out.Append("langdict.gl_Phone = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Phone") & """; ")
            out.Append("langdict.gl_Email = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Email") & """; ")
            out.Append("langdict.gl_EmailAddess = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Email Addess") & """; ")
            out.Append("langdict.gl_Verification = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Verification") & """; ")
            out.Append("langdict.gl_Code = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Code") & """; ")
            out.Append("langdict.gl_Verify = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Verify") & """; ")
            out.Append("langdict.gl_VERIFIED = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "VERIFIED") & """; ")
            out.Append("langdict.gl_NOTVERIFIED = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "NOT VERIFIED") & """; ")
            out.Append("langdict.gl_Login = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Login") & """; ")
            out.Append("langdict.gl_Refreshing = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Refreshing") & """; ")
            out.Append("langdict.gl_URL = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "URL") & """; ")
            out.Append("langdict.gl_Send = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Send") & """; ")
            out.Append("langdict.gl_Funds = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Funds") & """; ")
            out.Append("langdict.gl_Date = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Date") & """; ")
            out.Append("langdict.gl_Reschedule = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Reschedule") & """; ")
            out.Append("langdict.gl_Item = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Item") & """; ")
            out.Append("langdict.gl_Selected = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Selected") & """; ")
            out.Append("langdict.gl_Note = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Note") & """; ")
            out.Append("langdict.gl_Transfer = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Transfer") & """; ")
            out.Append("langdict.gl_Pending = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Pending") & """; ")
            out.Append("langdict.gl_Request = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Request") & """; ")
            out.Append("langdict.gl_ToAccount = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "To Account") & """; ")


            'choices 
            out.Append("langdict.gl_All = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "All") & """; ")

            'buttons 
            out.Append("langdict.gl_ViewBlockchain = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "View Blockchain") & """; ")

            'placeholders 
            out.Append("langdict.gl_pWalletDynamic = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pWalletDynamic") & """; ")
            out.Append("langdict.gl_pWalletAddress = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pWalletAddress") & """; ")
            out.Append("langdict.gl_pWalletBitpay = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pWalletBitpay") & """; ")
            out.Append("langdict.gl_pChooseState = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pChooseState") & """; ")
            out.Append("langdict.gl_pName = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "pName") & """; ")

            'accounts 
            out.Append("langdict.gl_removeAccount = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "removeAccount") & """; ")
            out.Append("langdict.gl_removeWalletTitle = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "removeWalletTitle") & """; ")
            out.Append("langdict.gl_removeAppTitle = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "removeAppTitle") & """; ")
            out.Append("langdict.gl_removeBankTitle = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "removeBankTitle") & """; ")
            out.Append("langdict.gl_AccountActivity = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Account Activity") & """; ")
            out.Append("langdict.gl_ManageAccounts = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Manage Accounts") & """; ")
            out.Append("langdict.gl_ManageApps = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Manage Apps") & """; ")
            out.Append("langdict.gl_ManageBanks = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Manage Banks") & """; ")
            out.Append("langdict.gl_ManageWallets = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Manage Wallets") & """; ")
            out.Append("langdict.gl_ManageCards = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Manage Cards") & """; ")
            out.Append("langdict.gl_BankName = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Bank Name") & """; ")
            out.Append("langdict.gh_selectedBankName = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "selectedBankName") & """; ")
            out.Append("langdict.gl_createNewAccont = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Create a New Account") & """; ")
            out.Append("langdict.gl_EarnInterestTerms = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Earn Interest Terms") & """; ")
            out.Append("langdict.gl_NewWallet = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Wallet") & """; ")
            out.Append("langdict.gl_NewBankLink = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New Bank Link") & """; ")
            out.Append("langdict.gl_NewApp = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "New App") & """; ")

            'pay
            out.Append("langdict.gl_payeeRemoval = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Payee Removal") & """; ")
            out.Append("langdict.gl_RecipientConfirmation = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Recipient Confirmation") & """; ")
            out.Append("langdict.gl_TransferFailed = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Transfer Failed") & """; ")
            out.Append("langdict.gl_feeChargeConfirm = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Fee Charge Confirmation") & """; ")
            out.Append("langdict.gh_hConfirmChargePT1 = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "hConfirmChargePT1") & """; ")
            out.Append("langdict.gh_hConfirmChargePT2 = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "hConfirmChargePT2") & """; ")
            out.Append("langdict.gl_DestinationWallet = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Destination Wallet") & """; ")
            out.Append("langdict.gl_TransactionCancelled = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Transaction Cancelled") & """; ")
            out.Append("langdict.gl_Invoice = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Invoice") & """; ")
            out.Append("langdict.gh_feesTipTitle = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "feesTipTitle") & """; ")
            out.Append("langdict.gh_feesTipText = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "feesTipText") & """; ")
            out.Append("langdict.gh_feesTipText2 = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "feesTipText2") & """; ")
            out.Append("langdict.gl_Network = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Network") & """; ")
            out.Append("langdict.gl_Discount = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Discount") & """; ")
            out.Append("langdict.gl_YourFee = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "YourFee") & """; ")
            out.Append("langdict.gl_RecipientFee = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "RecipientFee") & """; ")
            out.Append("langdict.gl_lowerFeeAv = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Lower Fees Available") & """; ")
            out.Append("langdict.gl_calculating = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Calculating") & """; ")


            'Billing 
            out.Append("langdict.gl_Billing = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Billing") & """; ")

            'Transactions 
            out.Append("langdict.gl_addNote = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "addNote") & """; ")


            'Misc 
            out.Append("langdict.gl_clipboardSuccess = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "clipboardSuccess") & """; ")
            out.Append("langdict.gl_EditSuccessful = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Edit Successful") & """; ")
            out.Append("langdict.gh_h2faEnter = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "h2faEnter") & """; ")

            'Deposit 
            out.Append("langdict.gh_hScanDepositToFund = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Help, "hScanDepositToFund") & """; ")
            out.Append("langdict.gl_reqWyreDeposit = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Label, "Request Wyre Deposit") & """; ")

            'ERRORS
            out.Append("langdict.ge_Oops = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Err, "Oops") & """; ")
            out.Append("langdict.ge_transferReqFailed = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Err, "Your transfer request couldn't get processed") & """; ")
            out.Append("langdict.ge_NotEnoughFunds = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Err, "Not Enough Funds") & """; ")
            out.Append("langdict.ge_PlaidError = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Err, "Plaid Error") & """; ")
            out.Append("langdict.ge_plaidErrorContactUs = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Err, "plaidErrorContactUs") & """; ")
            out.Append("langdict.ge_walletAddressGetEr = """ & LabelMgr.GetText(GlobalStaffing.LabelMgr.eType.Err, "walletAddressGetEr") & """; ")

            out.AppendLine("")
        Catch ex As Exception
            Debug.Print(ex.ToString)
        End Try

        Return out.ToString

    End Function
End Class