Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto
Imports GlobalStaffingService

Public Class ScheduleHandler
    Public Shared Async Function RunAsync() As Task
        Try
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim ds As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0)}).ConfigureAwait(False)
            'ds.Tables(0).TableName = "Customers"
            'ds.Tables(1).TableName = "Coins"
            ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))

            Dim tasks = ds.Tables(0).Select.Select(Function(x) RunAsync(x))
            Await Task.WhenAll(tasks).ConfigureAwait(False)

            'Parallel.ForEach(ds.Tables(0).Select, Sub(R As DataRow) Run(R))

        Catch ex As Exception
            Logger.Log("ScheduleHandler", ex)
        End Try
    End Function

    Private Sub New()

    End Sub

    Shared Property ethcoin As New CryptoCoin With {.CoinCode = "eth", .Decimals = 18, .ContractAddress = ""}
    Property CustomerID As Integer
    'Property Name As String
    Property IncomingAddress As String
    Property PrivateKeyID As String
    Property PrivateKey As String
    Property ServiceAddress As String
    Property ServiceFee As Decimal
    Property TaxFee As Decimal
    Property FiatCode As String
    Property StartDate As Date
    Property Coins As List(Of CryptoCoin)
    Property CN As SqlConnection

    Private Property Profiles As List(Of Profile)


    Public Shared Async Function RunAsync(R As DataRow) As Task
        Try
            Dim instance As New ScheduleHandler

            instance.CustomerID = GlobalStaffing.Common.ConvertInteger(R("id"))
            'instance.Name = GlobalStaffing.Common.ConvertString(R("name"))
            instance.IncomingAddress = GlobalStaffing.Common.ConvertString(R("entryWallet"))
            instance.PrivateKeyID = GlobalStaffing.Common.ConvertString(R("privateKeyID"))
            instance.PrivateKey = GetPrivateKey(instance.PrivateKeyID)
            instance.ServiceAddress = GlobalStaffing.Common.ConvertString(R("serviceWallet"))
            instance.ServiceFee = GlobalStaffing.Common.ConvertDecimal(R("serviceFee"))
            instance.TaxFee = GlobalStaffing.Common.ConvertDecimal(R("taxFee"))
            instance.FiatCode = GlobalStaffing.Common.ConvertString(R("fiatCode"))
            instance.StartDate = GlobalStaffing.Common.ConvertDate(R("startDate"))
            instance.Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = GlobalStaffing.Common.ConvertDecimal(Row("decimals"))}).ToList()
            instance.CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Await instance.ProcessSchedulesAsync().ConfigureAwait(False)

        Catch ex As Exception
            Logger.Log("ScheduleHandler", ex)
        End Try
    End Function

    Private Async Function ProcessSchedulesAsync() As Task
        Try
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetSchedules", {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                Dim dtProfiles = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetProfiles", {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
                Profiles = dtProfiles.Select.Select(Function(x) New Profile(x)).ToList
                Dim sList = DT.Select.Select(Function(x) New Schedule(x)).ToList
                Dim tasks = sList.Select(Function(x) ProcessScheduleAsync(x))
                Await Task.WhenAll(tasks).ConfigureAwait(False)
            End If
        Catch ex As Exception
            Logger.Log("ScheduleHandler.ProcessSchedules", ex)
        End Try
    End Function

    Private Async Function ProcessScheduleAsync(S As Schedule) As Task
        Try
            If S.NextTransaction <= Now Then
                Dim P = Profiles.FirstOrDefault(Function(x) x.ID = S.ProfileID)
                If P IsNot Nothing Then
                    Dim coin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = S.CoinCode)
                    If coin.Decimals < 0 Then
                        Await GlobalStaffingCrypto.Crypto.GetCoinDecimalsAsync(coin)
                    End If
                    Dim bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(IncomingAddress, coin)
                    Dim balance As Decimal = CDec(bal) / CDec(Math.Pow(10, coin.Decimals))
                    Dim ethBalance As Decimal
                    If coin.CoinCode <> "eth" Then
                        bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(IncomingAddress, ethcoin)
                        ethBalance = CDec(bal) / CDec(Math.Pow(10, ethcoin.Decimals))
                    Else
                        ethBalance = balance
                    End If
                    Dim amount = S.Amount
                    Dim estimateFee = CDec((Await GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(P.destination, coin, amount).ConfigureAwait(False)))
                    If coin.CoinCode = "eth" Then
                        amount += estimateFee
                    End If
                    If balance >= amount AndAlso ethBalance >= estimateFee Then

                    End If
                End If
            End If
        Catch ex As Exception
            Logger.Log("ScheduleHandler.ProcessScheduleAsync", ex)
        End Try
    End Function

    Private Shared Function GetPrivateKey(privateKeyID As String) As String
        'TODO Get from Vault
        Return privateKeyID
    End Function

    Friend Class Profile
        Public Sub New(R As DataRow)

        End Sub
        Public Property ID As Integer
        Public Property addressID As Integer
        Public Property TransactionType As Integer
        Public Property apiKey As String
        Public Property secretKey As String
        Public Property destination As String
        Public Property toCoinCode As String
        Public Property createDate As Date
        Public Property fiatLimit7Day As Decimal
        Public Property fiatLimit30Day As Decimal
        Public Property Locked As Boolean
    End Class

    Friend Class Schedule

        Public Sub New(R As DataRow)
            ScheduleID = GlobalStaffing.Common.ConvertInteger(R("id"))
            CreateDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
            ProfileID = GlobalStaffing.Common.ConvertInteger(R("dectinationProfileID"))
            StartDate = GlobalStaffing.Common.ConvertDate(R("startDate"))
            Interval = GlobalStaffing.Common.ConvertInteger(R("interval"))
            CoinCode = GlobalStaffing.Common.ConvertString(R("coinCode"))
            Amount = GlobalStaffing.Common.ConvertDecimal(R("amount"))
            TransactionType = GlobalStaffing.Common.ConvertInteger(R("type"))
            LastTransaction = GlobalStaffing.Common.ConvertDate(R("lastTransaction"))
            NextTransaction = GlobalStaffing.Common.ConvertDate(R("nextTransaction"))
        End Sub

        Public Property ScheduleID As Integer
        Public Property CreateDate As Date
        Public Property ProfileID As Integer
        Public Property StartDate As Date
        Public Property Interval As Integer
        Public Property CoinCode As String
        Public Property Amount As Decimal
        Public Property TransactionType As Integer
        Public Property LastTransaction As Date
        Public Property NextTransaction As Date

    End Class
End Class
