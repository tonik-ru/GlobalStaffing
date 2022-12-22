Public Class CloseCustomerRequest
    Public Property CustomerId As Integer
    Public Property Details As List(Of CustomerClosingNetworkAddress)
End Class

Public Class CustomerClosingNetworkAddress
    Public Property Network As String
    Public Property Address As String
End Class