Public Class CustomerHandlerDataProviderAttribute
    Inherits Attribute

    Public Overridable Function GetData() As Task(Of CustomerHandlerData)
        Return Task.FromResult(New CustomerHandlerData())
    End Function
End Class