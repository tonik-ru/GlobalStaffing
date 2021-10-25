Option Strict On
<Serializable>
Public Class AccountingPlan
    Public Property Id As Integer
    Public Property Code As String
    Public Property ParentId As Integer?
    Public Property Name As String

    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("Id")
        Code = r.Field(Of String)("Code")
        ParentId = r.Field(Of Integer?)("ParentId")
        Name = r.Field(Of String)("Name")
    End Sub
End Class
