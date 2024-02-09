Public Class MonitorRule
    Public Property id As Integer
    Public Property name As String
    Public Property description As String
    Public Property riskScore As Integer

    Public Property kycReview As Boolean
    Public Property lockAccount As Boolean
    Public Property lockUser As Boolean

    Public Property selected As Boolean 'readonly for UI

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        Me.id = R("id")
        Me.name = R("name").ToString
        Me.description = R("description").ToString
        Me.riskScore = Common.ConvertInteger(R("riskScore"))
        Me.kycReview = Common.ConvertBoolean(R("kyc"))
        Me.lockUser = Common.ConvertBoolean(R("lockUser"))
        Me.lockAccount = Common.ConvertBoolean(R("lockAccount"))
    End Sub
End Class
