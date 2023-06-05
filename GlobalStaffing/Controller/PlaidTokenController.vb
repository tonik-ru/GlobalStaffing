Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Http
Imports PlaidApiClient.Models

Public Class PlaidTokenController
    Inherits ApiController


    Public Class RetrieveTokenRequest
        Public Property public_token As String
        Public Property institution_id As String
        Public Property institution_name As String
        Public Property accounts As List(Of PlaidApiClient.Models.Account)
        Public Property companyName As String
        Public Property customerID As Integer
        Public Property userID As String
        Public Property name As String
        Public Property replaceID As String
    End Class
    Public Class CreateLinkTokenResult
        Public Property link_token As String
    End Class

    Public Shared PLAID_PUBLIC_KEY As String = ConfigurationManager.AppSettings.Item("plaidPublicKey")
    Public Shared client_id As String = ConfigurationManager.AppSettings.Item("plaidClientID")
    Public Shared PlaidEnv As PlaidApiClient.Environment = Val(ConfigurationManager.AppSettings.Item("plaidEnv"))

    Public Shared Function Secret() As String
        Select Case PlaidEnv
            Case PlaidApiClient.Environment.Development
                Return ConfigurationManager.AppSettings.Item("plaidSecretDev")
            Case PlaidApiClient.Environment.Production
                Return ConfigurationManager.AppSettings.Item("plaidSecretProduction")
            Case PlaidApiClient.Environment.Sandbox
                Return ConfigurationManager.AppSettings.Item("plaidSecretSandbox")
            Case Else
                Return ""
        End Select
    End Function
    Public Shared ReadOnly Property PLAID_ENV As String
        Get
            Select Case PlaidEnv
                Case PlaidApiClient.Environment.Development
                    Return "development"
                Case PlaidApiClient.Environment.Production
                    Return "production"
                Case PlaidApiClient.Environment.Sandbox
                    Return "sandbox"
            End Select
            Return If(PlaidEnv = PlaidApiClient.Environment.Sandbox, "sandbox", "development")
        End Get
    End Property

    'private string chaseToken = "access-sandbox-c6dc178c-cd45-4f14-8934-bde28a75943d";


    <HttpPost> <ActionName("RetrieveToken")>
    Public Sub RetrieveToken(req As RetrieveTokenRequest)
        Dim apiClient = New PlaidApiClient.ApiClient(PlaidEnv, client_id, Secret, PLAID_PUBLIC_KEY)
        Dim res As ExchangeTokenResponse = Nothing
        Try
            res = apiClient.ExchangeToken(req.public_token)

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            If String.IsNullOrEmpty(req.replaceID) = False AndAlso req.replaceID.StartsWith("link-replace") Then
                req.name = ""
                params.Add(New SqlParameter("@id", 0))
                params.Add(New SqlParameter("@updateID", req.replaceID.Replace("link-replace", "")))
            Else
                params.Add(New SqlParameter("@id", -1))
            End If
            params.Add(New SqlParameter("@customerID", req.customerID))
            params.Add(New SqlParameter("@name", req.name))
            params.Add(New SqlParameter("@updateBy", req.userID))
            params.Add(New SqlParameter("@institutionID", req.institution_id))
            params.Add(New SqlParameter("@institutionName", req.institution_name))
            params.Add(New SqlParameter("@itemID", res.item_id))
            params.Add(New SqlParameter("@accessToken", res.access_token))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSavePlaidToken", params.ToArray)
            Dim id As Integer = DT.Rows(0).Item("id")
            Dim accID As Integer = DT.Rows(0).Item("accID")
            Dim appID As Integer = DT.Rows(0).Item("appID")
            Dim groupID As Integer = DT.Rows(0).Item("groupID")

            For Each A In req.accounts
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@tokenID", id))
                params.Add(New SqlParameter("@accountID", A.account_id))
                params.Add(New SqlParameter("@name", A.name))
                params.Add(New SqlParameter("@officialName", A.official_name))
                params.Add(New SqlParameter("@mask", A.mask))
                params.Add(New SqlParameter("@subType", A.subtype))

                DB.ExecuteDT(CN, "spSavePlaidAccount", params.ToArray)
            Next

            SessionBasket.Plaids(req.customerID) = Nothing
            SessionBasket.Apps(req.customerID) = Nothing

            Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
            If ActiveCustomer IsNot Nothing AndAlso ActiveCustomer.ID = req.customerID Then
                Dim W As New Account
                W.ID = accID
                W.Type = eAccountType.Bank
                W.Name = req.name
                W.Favorite = True
                W.CheckBalance = True
                W.Coins.Add(New AccountCoin With {.coinCode = "USD"})
                W.AppID = appID
                W.PlaidID = id

                ActiveCustomer.Accounts.Add(W)
                SessionBasket.Visitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor
            End If


        Catch ex As Exception
            Dim info As String = "clientID: " & client_id & " / public_token: " & req.public_token
            If res IsNot Nothing Then
                info &= " / request_id: " & res.request_id & " / item_id: " & res.item_id & " / access_token:" & res.access_token
            End If
            IO.File.AppendAllText("c:\log\plaidtokenError.txt", Now.ToString & " - " & info & vbCrLf & ex.ToString & vbCrLf & "-----" & vbCrLf)
            Throw New HttpResponseException(Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex))
        End Try

    End Sub

    <Controller.Auth.SessionAuth> <HttpPost> <ActionName("CreateLinkToken")>
    Public Function CreateLinkToken() As CreateLinkTokenResult
        Dim customerID As String
        Dim customerName As String
        If SessionBasket.CurrentVisitor.ActiveCustomer IsNot Nothing Then
            customerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID
            customerName = SessionBasket.CurrentVisitor.ActiveCustomer.Name
        Else
            customerID = Web.HttpContext.Current.Request.QueryString("cID")
            customerName = Web.HttpContext.Current.Request.QueryString("cName")
        End If

        Dim apiClient = New PlaidApiClient.ApiClient(PlaidEnv, client_id, Secret, PLAID_PUBLIC_KEY)
        Dim res = apiClient.CreateLinkToken(customerName, "en", New String() {"US"}, New PlaidApiClient.Models.LinkTokenUser With {.client_user_id = "ID" & customerID}, New String() {"transactions", "auth"})
        Return New CreateLinkTokenResult With {.link_token = res.link_token}
    End Function


    <HttpGet>
    Public Function ListAccounts(token As String) As String
        Dim apiClient = New PlaidApiClient.ApiClient(PlaidEnv, client_id, Secret, PLAID_PUBLIC_KEY)
        Dim accounts = apiClient.ListAccounts(token)
        'Dim balances = apiClient.GetBalances(token)
        'Dim inst = apiClient.GetInstitutionById(accounts.item.institution_id)

        Dim js As New Script.Serialization.JavaScriptSerializer()
        Return js.Serialize(accounts)
        'Return Newtonsoft.Json.JsonConvert.SerializeObject(accounts)
    End Function
End Class


