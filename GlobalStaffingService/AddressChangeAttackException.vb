Public Class AddressChangeAttackException
    Inherits Exception
    Private details As String
    Public Sub New(details As String)
        Me.details = details
    End Sub
    Public Overrides ReadOnly Property Message As String
        Get
            Return "PrivateKey doesn't correspond to an address (" + details + "). Possible security breach!"
        End Get
    End Property
End Class
