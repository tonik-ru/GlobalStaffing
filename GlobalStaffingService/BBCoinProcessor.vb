Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports Intuit.Ipp.Data
Imports System.Configuration
Imports System.Data.SqlClient

Public Class BBCoinProcessor
    Protected Shared ReadOnly Property CN() As SqlConnection
        Get
            Return New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        End Get
    End Property

    Public Shared Async Function GetBBCoinBookByID(id As Integer) As Task(Of BBCoinBook)
        Dim pl = ParametersList.Create("id", id)
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pl.ToArray).ConfigureAwait(False)
        Return DT.Select.Select(Function(x) New BBCoinBook(x)).FirstOrDefault
    End Function

    Public Shared Async Function GetBBCoinBookByRequestID(opCode As eBBOpCode, requestID As String) As Task(Of BBCoinBook)
        Dim pl = ParametersList.Create("opCode", opCode) _
            .Add("requestID", requestID)
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pl.ToArray).ConfigureAwait(False)
        Return DT.Select.Select(Function(x) New BBCoinBook(x)).FirstOrDefault
    End Function

    Public Shared Async Function FindBBCoinBook(Optional opCode As eBBOpCode = eBBOpCode.Mint, Optional customerID As Integer = 0, Optional txID As String = Nothing) As Task(Of List(Of BBCoinBook))
        Dim pl = ParametersList.Create("opCode", opCode) _
            .Add("txID", txID)
        If customerID > 0 Then
            pl.Add("customerID", customerID)
        End If

        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pl.ToArray).ConfigureAwait(False)
        Return DT.Select.Select(Function(x) New BBCoinBook(x)).ToList
    End Function

    Public Shared Async Function RequestMintCoin(requestID As String, customerID As Integer, coinCode As String, address As String, amount As Decimal, Optional txID As String = Nothing, Optional parentTransactionID As Integer = 0) As Task(Of Integer)
        Return Await RequestMintBurnCoin(eBBOpCode.Mint, requestID, customerID, coinCode, address, amount, txID, parentTransactionID)
    End Function

    Public Shared Async Function RequestBurnCoin(requestID As String, customerID As Integer, coinCode As String, address As String, amount As Decimal, Optional txID As String = Nothing, Optional parentTransactionID As Integer = 0) As Task(Of Integer)
        Return Await RequestMintBurnCoin(eBBOpCode.Burn, requestID, customerID, coinCode, address, amount, txID, parentTransactionID)
    End Function

    Private Shared Async Function RequestMintBurnCoin(opCode As eBBOpCode, requestID As String, customerID As Integer, coinCode As String, address As String, amount As Decimal, Optional txID As String = Nothing, Optional parentTransactionID As Integer = 0) As Task(Of Integer)
        Dim pl = ParametersList.Create("id", -1L) _
            .Add("requestID", requestID) _
            .Add("opCode", opCode) _
            .Add("customerID", customerID) _
            .Add("coinCode", coinCode) _
            .Add("address", address) _
            .Add("amount", amount) _
            .Add("txID", txID) _
            .Add("confirmStatus", eTransactionStatus.Pending)

        If parentTransactionID > 0 Then
            pl.Add("parentTransactionID", parentTransactionID)
        End If

        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pl.ToArray).ConfigureAwait(False)
        Return CInt(DT.Rows(0)("id"))
    End Function

    Public Shared Function IsFinished(r As DataRow) As Boolean
        Return IsFinished(New BBCoinBook(r))
    End Function

    Public Shared Function IsFinished(bbCoinBook As BBCoinBook) As Boolean
        Return bbCoinBook.ConfirmStatus = eTransactionStatus.Cancelled OrElse bbCoinBook.ConfirmStatus = eTransactionStatus.Complete
    End Function

    Public Shared Function IsSuccessful(bbCoinBook As BBCoinBook) As Boolean
        Return bbCoinBook.ConfirmStatus = eTransactionStatus.Complete
    End Function
End Class


