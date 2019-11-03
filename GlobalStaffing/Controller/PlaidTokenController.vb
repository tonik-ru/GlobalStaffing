Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Http

Public Class PlaidTokenController
    Inherits ApiController


    Public Class RetrieveTokenRequest
        Public Property public_token As String
        Public Property institution_id As String
        Public Property institution_name As String
        Public Property accounts As List(Of PlaidApiClient.Models.Account)
        Public Property companyName As String
        Public Property customerID As Integer
        Public Property sendWyreID As String
    End Class

    Public Shared PLAID_PUBLIC_KEY As String = ConfigurationManager.AppSettings.Item("plaidPublicKey")
    Public Shared client_id As String = ConfigurationManager.AppSettings.Item("plaidClientID")
    Public Shared PlaidEnv As PlaidApiClient.Environment = Val(ConfigurationManager.AppSettings.Item("plaidEnv"))

    Public Shared ReadOnly Property Secret As String
        Get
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
        End Get
    End Property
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
        Try
            Dim apiClient = New PlaidApiClient.ApiClient(PlaidEnv, client_id, Secret, PLAID_PUBLIC_KEY)
            Dim res = apiClient.ExchangeToken(req.public_token)

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@sendWyreID", req.sendWyreID))
            params.Add(New SqlParameter("@institutionID", req.institution_id))
            params.Add(New SqlParameter("@institutionName", req.institution_name))
            params.Add(New SqlParameter("@itemID", res.item_id))
            params.Add(New SqlParameter("@accessToken", res.access_token))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSavePlaidToken", params.ToArray)
            Dim id As Integer = DT.Rows(0).Item("id")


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

            SessionBasket.DepositSendWyre(req.customerID) = Nothing

        Catch ex As Exception
            IO.File.AppendAllText("c:\log\plaidtokenError.txt", Now.ToString & " - " & ex.ToString & vbCrLf)
            Throw New HttpResponseException(Request.CreateErrorResponse(Net.HttpStatusCode.Ambiguous, ex))
        End Try

    End Sub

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


