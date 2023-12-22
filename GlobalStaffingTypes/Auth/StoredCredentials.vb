Namespace Auth
    Public Class StoredCredentials
        Public Property Id As String
        Public Property UserId As Integer
        Public Property Name As String
        Public Property PublicKey As String
        Public Property UserHandle As String
        Public Property SignatureCounter As Integer
        Public Property CredType As String
        Public Property RegDate As DateTime
        Public Property AaGuid As Guid
        Public Property RawDescriptor As String
        Public Property LastUsed As DateTime

        Public Sub New()

        End Sub

        Public Sub New(r As DataRow)
            Id = r.Field(Of String)("id").ToString
            UserId = r.Field(Of Integer)("UserId")
            Name = r.Field(Of String)("name").ToString
            PublicKey = r.Field(Of String)("PublicKey").ToString
            UserHandle = r.Field(Of String)("UserHandle").ToString
            CredType = r.Field(Of String)("CredType").ToString
            RegDate = Common.ConvertDate(r.Field(Of DateTime)("RegDate"))
            AaGuid = Guid.Parse(r.Field(Of String)("AaGuid").ToString)
            RawDescriptor = r.Field(Of String)("RawDescriptor").ToString
            LastUsed = Common.ConvertDate(r.Field(Of DateTime)("LastUsed"))
        End Sub
    End Class
End Namespace