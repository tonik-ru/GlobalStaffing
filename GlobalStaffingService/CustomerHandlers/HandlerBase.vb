Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

Public MustInherit Class HandlerBase

    Public Shared Async Function RunAsync(Of T As {HandlerBase, New})() As Task
        Await RunAsync(GetType(T)).ConfigureAwait(False)
    End Function

    Public Shared Async Function RunAsync(T As Type) As Task
        Dim period As Long = (Stopwatch.Frequency * 15L)
        Dim startTime As TimeSpan? = Nothing
        Dim type As String = T.FullName
        Try
            Dim strtTimeArray As DailyStartTimeAttribute() = T.GetCustomAttributes(GetType(DailyStartTimeAttribute), True)
            If strtTimeArray?.Length > 0 Then
                startTime = strtTimeArray(0).startTime
            Else
                Dim attrArray As WorkingPeriodAttribute() = T.GetCustomAttributes(GetType(WorkingPeriodAttribute), True)
                If attrArray IsNot Nothing AndAlso attrArray.Length > 0 Then
                    period = attrArray(0).Period
                End If
            End If
            Dim timestamp = Stopwatch.GetTimestamp()
            Dim last As Long = 0
            Dim lastDate As Date
            If (startTime.HasValue AndAlso Now.TimeOfDay >= startTime.Value AndAlso (Not LastDateRun.TryGetValue(type, lastDate) OrElse lastDate < Today)) _
                OrElse (Not startTime.HasValue AndAlso (Not LastRun.TryGetValue(type, last) OrElse (last + period) <= timestamp OrElse (last > 0 AndAlso timestamp < 0))) Then

                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim ds As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0)}).ConfigureAwait(False)
                ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))

                Dim tasks = ds.Tables(0).Select.Select(Function(x) RunAsync(T, x))
                Await Task.WhenAll(tasks).ConfigureAwait(False)
                LastRun(type) = Stopwatch.GetTimestamp()
                If startTime.HasValue Then LastDateRun(type) = Now
            End If
        Catch ex As Exception
            Logger.Log(T.Name, ex)
            LastRun(type) = Stopwatch.GetTimestamp() - period / 2
        End Try
    End Function

    Protected Shared ReadOnly Property LastRun As New Dictionary(Of String, Long)
    Protected Shared ReadOnly Property LastDateRun As New Dictionary(Of String, Date)

    Private Shared Async Function RunAsync(Of T As {HandlerBase, New})(R As DataRow) As Task
        Await RunAsync(GetType(T), R).ConfigureAwait(False)
    End Function
    Private Shared Async Function RunAsync(T As Type, R As DataRow) As Task
        Try
            Dim instance As HandlerBase = Activator.CreateInstance(T)
            instance.Init(R)

            Await instance.RunAsync().ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log(T.Name, ex)
        End Try
    End Function
    Protected Sub New()

    End Sub

    Protected Sub Init(R As DataRow)

        CustomerID = GlobalStaffing.Common.ConvertInteger(R("id"))
        'Name = GlobalStaffing.Common.ConvertString(R("name"))
        IncomingAddress = GlobalStaffing.Common.ConvertString(R("entryWallet"))
        PrivateKeyID = GlobalStaffing.Common.ConvertString(R("privateKeyID"))
        Try
            PrivateKey = Service1.GetVaultString(PrivateKeyID)
        Catch ex As Security.Cryptography.CryptographicException
            If ex.Message.IndexOf("Key does not exist") >= 0 Then
                Throw New Exception("Wrong data in privateKeyID column of customer table for record with customerID=" & CustomerID.ToString())
            End If
            Throw New Exception("Unexpected error.", ex)
        End Try
        ServiceAddress = GlobalStaffing.Common.ConvertString(R("serviceWallet"))
        ServiceFee = GlobalStaffing.Common.ConvertDecimal(R("serviceFee"))
        TaxFee = GlobalStaffing.Common.ConvertDecimal(R("taxFee"))
        FiatCode = GlobalStaffing.Common.ConvertString(R("fiatCode"))
        StartDate = GlobalStaffing.Common.ConvertDate(R("startDate"))
        LastBlock = GlobalStaffing.Common.ConvertLong(R("lastBlock"))
        apiKey = GlobalStaffing.Common.ConvertString(R("apiKey"))
        Try
            apiSecretKey = Service1.GetVaultString(GlobalStaffing.Common.ConvertString(R("secretKeyID")))
        Catch ex As Security.Cryptography.CryptographicException
            If ex.Message.IndexOf("Key does not exist") >= 0 Then
                Throw New Exception("Wrong data in secretKeyID column of customer table for record with customerID=" & CustomerID.ToString())
            End If
            Throw New Exception("Unexpected error.", ex)
        End Try
        TempWallet = GlobalStaffing.Common.ConvertString(R("tempWallet"))
        Try
            TempWalletPrivateKey = Service1.GetVaultString(GlobalStaffing.Common.ConvertString(R("tempWalletPrivateKeyID")))
        Catch ex As Security.Cryptography.CryptographicException
            If ex.Message.IndexOf("Key does not exist") >= 0 Then
                Throw New Exception("Wrong data in tempWalletPrivateKeyID column of customer table for record with customerID=" & CustomerID.ToString())
            End If
            Throw New Exception("Unexpected error.", ex)
        End Try
        TempWalletLastBlock = GlobalStaffing.Common.ConvertLong(R("tempWalletLastBlock"))
        SignerName = GlobalStaffing.Common.ConvertString(R("SignerName"))
        SignerEmail = GlobalStaffing.Common.ConvertString(R("SignerEmail"))
        Proxy = GlobalStaffing.Common.ConvertString(R("proxy"))
        ExchangeApiKey = GlobalStaffing.Common.ConvertString(R("exchangeApiKey"))
        Try
            ExchangeSecretKey = Service1.GetVaultString(GlobalStaffing.Common.ConvertString(R("exchangeSecretKeyID")))
        Catch ex As Security.Cryptography.CryptographicException
            If ex.Message.IndexOf("Key does not exist") >= 0 Then
                Throw New Exception("Wrong data in exchangeSecretKeyID column of customer table for record with customerID=" & CustomerID.ToString())
            End If
            Throw New Exception("Unexpected error.", ex)
        End Try
        ExchangeProxy = GlobalStaffing.Common.ConvertString(R("exchangeProxy"))
        RefundWallet = GlobalStaffing.Common.ConvertString(R("refundpWallet"))
        Try
            RefundWalletPrivateKey = Service1.GetVaultString(GlobalStaffing.Common.ConvertString(R("refundWalletPrivateKeyID")))
        Catch ex As Security.Cryptography.CryptographicException
            If ex.Message.IndexOf("Key does not exist") >= 0 Then
                Throw New Exception("Wrong data in refundWalletPrivateKeyID column of customer table for record with customerID=" & CustomerID.ToString())
            End If
            Throw New Exception("Unexpected error.", ex)
        End Try
        RefundWalletLastBlock = GlobalStaffing.Common.ConvertLong(R("refundWalletLastBlock"))
        Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals")))}).ToList()
        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

    End Sub

    Protected MustOverride Async Function RunAsync() As Task

    Property CustomerID As Integer
    'Property Name As String
    Property IncomingAddress As String
    Property PrivateKeyID As String
    Property PrivateKey As String
    Property TempWallet As String
    Property TempWalletPrivateKey As String
    Property TempWalletLastBlock As ULong
    Property ServiceAddress As String
    Property ServiceFee As Decimal
    Property TaxFee As Decimal
    Property FiatCode As String
    Property StartDate As Date
    Property LastBlock As ULong
    Property apiKey As String
    Property apiSecretKey As String
    Property SignerName As String
    Property SignerEmail As String
    Property Coins As List(Of CryptoCoin)
    Property CN As SqlConnection
    Property Proxy As String
    Property ExchangeApiKey As String
    Property ExchangeSecretKey As String
    Property ExchangeProxy As String
    Property RefundWallet As String
    Property RefundWalletPrivateKey As String
    Property RefundWalletLastBlock As ULong

End Class
