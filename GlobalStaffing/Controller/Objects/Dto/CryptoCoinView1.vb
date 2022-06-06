Public Class CryptoCoinView1
    Public Property coinCode As String
    Public Property decimals As Integer
    Public Property network As String
    Public Property isCredit As Boolean
    Public Property displayName As String

    Public Sub New()
    End Sub

    Public Sub New(C As CryptoCoin)
        CoinCode = C.CoinCode
        decimals = Math.Max(8, C.Decimals)
        network = C.Network
        isCredit = C.isCredit

        Select Case coinCode.ToUpper
            Case "BBWCR"
                displayName = "Credit"
            Case "BBWCP"
                displayName = "Coupon"
        End Select
    End Sub
End Class
