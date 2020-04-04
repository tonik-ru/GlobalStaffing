<Serializable>
Public Class ReservePool
    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        ID = Common.ConvertInteger(R("id"))
        name = Common.ConvertString(R("name"))
        Dim rows = R.GetChildRows("Wallets")
        If rows IsNot Nothing AndAlso rows.Length > 0 Then
            Wallets.AddRange(rows.Select(Function(x) New ReserveWallet(x)))
        End If
    End Sub

    Public Property ID As Integer
    Public Property name As String
    <NonSerialized()> <Xml.Serialization.XmlIgnore()> Public Wallets As New List(Of ReserveWallet)
End Class
