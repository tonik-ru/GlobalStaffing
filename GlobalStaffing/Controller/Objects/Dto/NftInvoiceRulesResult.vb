Public Class NftInvoiceRulesResult
    Public Property rules As List(Of NftInvoiceRule)
End Class

Public Class NftInvoiceRule

    Public Property id As Integer
    Public Property typeID As Integer
    Public Property locationID As Integer
    Public Property sourceAccountID As Integer
    Public Property destinationAccountID As Integer
    Public Property status As eStatus

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        Me.id = R("id")
        Me.typeID = R("typeID")
        Me.locationID = Common.ConvertInteger(R("locationID"))
        Me.sourceAccountID = R("sourceAccountID")
        Me.destinationAccountID = R("destinationAccountID")
        Me.status = eStatus.Existing
    End Sub
End Class
