Public Class TransactionFee
    Public Property amount As Decimal
    Public Property type As String
    Public Property name As String
    Public Property description As String
    Public Property transAmount As Decimal
    Public Property createDate As DateTime
    Public Property transactionID As Integer

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        type = CType(R("type"), eTransactionType).ToString
        transactionID = Common.ConvertInteger(R("transactionID"))
        amount = R("amount")
        createDate = CDate(R("createDate"))
        If R("amount") > 0 Then
            type = "Credit"
            name = "Fee Replenishment"
            transAmount = 0
        ElseIf R("type") = 9 AndAlso Val(R("fromAmountFiat").ToString) = 0 Then
            type = "Archive"
            name = R("description").ToString
            transAmount = ""
        Else
            If R("Type") <> 9 AndAlso R("toWallet").ToString <> "" AndAlso R("toWallet").ToString.StartsWith("card:") = False AndAlso R("toWallet").ToString.StartsWith("DebitCard:") = False Then
                type &= " ( " & Right(R("toWallet"), 4) & " )"
            End If

            name = R("name").ToString
            description = R("description").ToString
            transAmount = Val(R("fromAmountFiat").ToString)
        End If
    End Sub
End Class
