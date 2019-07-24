Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto
Imports VaultClient

Public MustInherit Class HandlerBase
    Public Shared Async Function RunAsync(Of T As {HandlerBase, New})() As Task
        Dim period As Long = (Stopwatch.Frequency * 15L)
        Dim type As String = GetType(T).FullName
        Try
            Dim attrArray As WorkingPeriodAttribute() = GetType(T).GetCustomAttributes(GetType(WorkingPeriodAttribute), True)
            If attrArray IsNot Nothing AndAlso attrArray.Length > 0 Then
                period = attrArray(0).Period
            End If
            Dim timestamp = Stopwatch.GetTimestamp()
            Dim last As Long = 0
            If Not LastRun.TryGetValue(type, last) OrElse (last + period) <= timestamp OrElse (last > 0 AndAlso timestamp < 0) Then
                'conditions: first run will not find the record, next run with set period or if timestamp jumped over positive/negative barrier of long value

                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim ds As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0)})
                ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))

                Dim tasks = ds.Tables(0).Select.Select(Function(x) RunAsync(Of T)(x))
                Await Task.WhenAll(tasks)
                LastRun(type) = Stopwatch.GetTimestamp()
            End If
        Catch ex As Exception
            Logger.Log(GetType(T).Name, ex)
            LastRun(type) = Stopwatch.GetTimestamp() - period / 2
        End Try
    End Function

    Protected Shared ReadOnly Property LastRun As New Dictionary(Of String, Long)

    Private Shared Async Function RunAsync(Of T As {HandlerBase, New})(R As DataRow) As Task
        Try
            Dim instance As New T()
            instance.Init(R)

            Await instance.RunAsync()
        Catch ex As Exception
            Logger.Log(GetType(T).Name, ex)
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
            PrivateKey = GetPrivateKey(PrivateKeyID)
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
            apiSecretKey = GetPrivateKey(GlobalStaffing.Common.ConvertString(R("secretKeyID")))
        Catch ex As Security.Cryptography.CryptographicException
            If ex.Message.IndexOf("Key does not exist") >= 0 Then
                Throw New Exception("Wrong data in secretKeyID column of customer table for record with customerID=" & CustomerID.ToString())
            End If
            Throw New Exception("Unexpected error.", ex)
        End Try
        TempWallet = GlobalStaffing.Common.ConvertString(R("tempWallet"))
        Try
            TempWalletPrivateKey = GetPrivateKey(GlobalStaffing.Common.ConvertString(R("tempWalletPrivateKeyID")))
        Catch ex As Security.Cryptography.CryptographicException
            If ex.Message.IndexOf("Key does not exist") >= 0 Then
                Throw New Exception("Wrong data in tempWalletPrivateKeyID column of customer table for record with customerID=" & CustomerID.ToString())
            End If
            Throw New Exception("Unexpected error.", ex)
        End Try
        TempWalletLastBlock = GlobalStaffing.Common.ConvertLong(R("tempWalletLastBlock"))
        SignerName = GlobalStaffing.Common.ConvertString(R("SignerName"))
        SignerEmail = GlobalStaffing.Common.ConvertString(R("SignerEmail"))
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

    Private Function GetPrivateKey(privateKeyID As String) As String
        'Return privateKeyID
        If String.IsNullOrEmpty(privateKeyID) = False Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            Return vault.GetString(0, New StorageKey(privateKeyID))
        Else
            Return ""
        End If
    End Function

End Class
