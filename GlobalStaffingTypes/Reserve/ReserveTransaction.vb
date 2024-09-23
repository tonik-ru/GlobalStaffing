Imports System.Data.SqlClient

<Serializable>
Public Class ReserveTransaction
    Public Sub New()
        id = -1
    End Sub

    Public Sub New(R As DataRow)
        id = Common.ConvertInteger(R("id"))
        customerID = Common.ConvertInteger(R("customerID"))
        reserveWalletID = Common.ConvertInteger(R("reserveWalletID"))
        parentTransactionID = Common.ConvertInteger(R("parentTransactionID"))
        fromWallet = Common.ConvertString(R("fromWallet"))
        toWallet = Common.ConvertString(R("toWallet"))
        coinCode = Common.ConvertString(R("coinCode"))
        amount = Common.ConvertDecimal(R("amount"))
        txID = Common.ConvertString(R("txID"))
        confirmStatus = Common.ConvertInteger(R("confirmStatus"))
        confirmDate = Common.ConvertDate(R("confirmDate"))
        burnTaskID = Common.ConvertInteger(R("burnTaskID"))
    End Sub

    Public Property id As Integer
    Public Property customerID As Integer
    Public Property reserveWalletID As Integer
    Public Property parentTransactionID As Integer
    Public Property fromWallet As String
    Public Property toWallet As String
    Public Property coinCode As String
    Public Property amount As Decimal
    Public Property txID As String
    Public Property confirmStatus As eTransactionStatus
    Public Property confirmDate As Date
    Public Property burnTaskID As Integer

    Public Async Function SaveAsync(CN As SqlConnection) As Task(Of Boolean)
        If amount <= 0 Then Throw New ZeroAmountException($"{If(amount < 0, "Negative", "Zero")} amount of reserve transaction is not allowed")
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", id))
        If customerID > 0 Then pList.Add(New SqlParameter("@customerID", customerID))
        If reserveWalletID > 0 Then pList.Add(New SqlParameter("@reserveWalletID", reserveWalletID))
        If parentTransactionID > 0 Then pList.Add(New SqlParameter("@parentTransactionID", parentTransactionID))
        If Not String.IsNullOrEmpty(fromWallet) Then pList.Add(New SqlParameter("@fromWallet", fromWallet))
        If Not String.IsNullOrEmpty(toWallet) Then pList.Add(New SqlParameter("@toWallet", toWallet))
        If Not String.IsNullOrEmpty(coinCode) Then pList.Add(New SqlParameter("@coinCode", coinCode))
        pList.Add(New SqlParameter("@amount", amount))
        If Not String.IsNullOrEmpty(txID) Then pList.Add(New SqlParameter("@txID", txID))
        If confirmStatus > eTransactionStatus.Unknown Then pList.Add(New SqlParameter("@confirmStatus", confirmStatus))
        If burnTaskID > 0 Then pList.Add(New SqlParameter("@burnTaskID", burnTaskID))
        Dim dt = Await DB.ExecuteDTAsync(CN, "spSaveReserveTransaction", pList.ToArray()).ConfigureAwait(False)
        If dt.Rows.Count > 0 Then
            id = dt.Rows(0)("id")
            Return True
        Else
            Return False
        End If
    End Function
End Class
