Imports System.Runtime.Serialization
Imports GlobalStaffing.InvestAccess

Public Class Invest
    Protected Shared InvestAccessors As Dictionary(Of Integer, IInvestAccessor)
    Protected Function ResolveAccessor(providerID As Integer) As IInvestAccessor
        Dim accessor As IInvestAccessor = Nothing
        InvestAccessors.TryGetValue(providerID, accessor)
        If accessor Is Nothing Then Throw New InvestAccessorNotFoundException(providerID)
        Return accessor
    End Function

End Class

<Serializable>
Public Class InvestAccessorNotFoundException
    Inherits Exception

    Public Sub New(Optional providerID As Integer = 0)
        MyBase.New($"Invest accessor not found providerID:{providerID}")
    End Sub

    Public Sub New(message As String, innerException As Exception)
        MyBase.New(message, innerException)
    End Sub

    Protected Sub New(info As SerializationInfo, context As StreamingContext)
        MyBase.New(info, context)
    End Sub
End Class
