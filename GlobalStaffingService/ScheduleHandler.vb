Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto
Imports GlobalStaffingService

<WorkingPeriod(15.0)>
Public Class ScheduleHandler
    Inherits HandlerBase

    Shared Property ethcoin As New CryptoCoin With {.CoinCode = "eth", .Decimals = 18, .ContractAddress = ""}
    Private Property Profiles As List(Of Profile)

    Protected Overrides Async Function RunAsync() As Task
        Try
            ' Commented out for presentation
            ' Uncomment when continue developing
            '
            '
            '
            '
            'Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetSchedules", {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            'If DT.Rows.Count > 0 Then
            '    Dim dtProfiles = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetProfiles", {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            '    Profiles = dtProfiles.Select.Select(Function(x) New Profile(x)).ToList
            '    Dim sList = DT.Select.Select(Function(x) New Schedule(x)).ToList
            '    Dim tasks = sList.Select(Function(x) ProcessScheduleAsync(x))
            '    Await Task.WhenAll(tasks).ConfigureAwait(False)
            'End If
        Catch ex As Exception
            Logger.Log("ScheduleHandler.RunAsync", ex)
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
