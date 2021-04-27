<Serializable>
Public Class BitPayCard
    Public Property name As String
    Public Property amount As New List(Of Integer)
    Public Property cardImage As String
    Public Property currency As String
    Public Property defaultClaimCodeType As String
    Public Property description As String
    Public Property emailRequired As Boolean
    Public Property icon As String
    Public Property logo As String
    Public Property logoBackgroundColor As String
    Public Property minAmount As Integer
    Public Property maxAmount As Integer
    Public Property redeemInstructions As String
    Public Property redeemUrl As String
    Public Property terms As String
    Public Property type As String
    Public Property website As String
    Public Property Countries As List(Of String)
    Public Property Categories As List(Of String)
    Public Overrides Function ToString() As String
        Return name
    End Function
    Public Property ProfileType As eDestinationProfileType
End Class
