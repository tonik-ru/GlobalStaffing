Imports System.Data.SqlClient
Imports VaultClient

<Serializable>
Public Class KYCdoc
    Public Property IsDirty As Boolean

    Public Property ID As Integer
    Public Property typeID As eType
    Public Property imgID As String
    Public Property Filename As String
    Private img As Byte()
    Public Property Verified As Integer

    Public Sub New()
        ID = -1
        IsDirty = True
    End Sub

    Public Sub New(R As DataRow)
        Me.ID = R("id")
        Me.typeID = R("typeID")
        Me.imgID = R("imgID").ToString
        Me.Filename = R("filename").ToString
        Me.Verified = Common.ConvertBoolean(R("verified"))

        IsDirty = False
    End Sub

    Public Enum eType As Integer
        None = 0
        Passport = 1
        Driver_License = 2
        Identity_Card = 3
        Company_Identification = 4
        Beneficial_Owners = 5
    End Enum

    Public Sub SetImage(source As Byte())
        Dim vault As New DataManager(Nothing) With {
              .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
              .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
              .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

        'Dim temp As IStorageKey = vault.AddData(source)
        'imgID = temp.EncodedKey

        img = source

        IsDirty = True
    End Sub

    Public Sub Save(CN As SqlConnection, KYCid As Integer, Delete As Boolean)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@kycid", KYCid))
        If Not Delete Then params.Add(New SqlParameter("@typeID", typeID))
        params.Add(New SqlParameter("@imgID", imgID))
        params.Add(New SqlParameter("@verified", Verified))
        params.Add(New SqlParameter("@filename", Filename))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveKYCdoc", params.ToArray)
        ID = DT.Rows(0).Item("id")

        If Delete AndAlso imgID <> "" Then
            Dim vault As New DataManager(Nothing) With {
              .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
              .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
              .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            vault.RemoveData(New VaultClient.StorageKey(imgID))
        End If

        IsDirty = False
    End Sub

    Public ReadOnly Property IsImageLoaded As Boolean
        Get
            Return img IsNot Nothing
        End Get
    End Property

    Public Function GetImage() As Byte()
        If img Is Nothing Then
            Dim vault As New DataManager(Nothing) With {
              .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
              .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
              .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            img = vault.GetData(0, New VaultClient.StorageKey(imgID))
        End If

        Return img
    End Function

    Public Function ContentType() As String
        Return ResolveMIMEtype(Filename)
    End Function

    Public Shared Function ResolveMIMEtype(ByVal filename As String) As String
        Select Case IO.Path.GetExtension(filename).Replace(".", "").ToLower
            Case "xls", "csv" 'excel
                Return "application/vnd.ms-excel"
            Case "xlsx" 'excel
                Return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            Case "doc", "rtf" 'word
                Return "application/msword"
            Case "docx" 'word
                Return "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
            Case "ppt"
                Return "application/vnd.ms-powerpoint"
            Case "pptx"
                Return "application/vnd.openxmlformats-officedocument.presentationml.presentation"
            Case "pdf"
                Return "application/pdf"
            Case "jpg", "jpeg"
                Return "image/jpeg"
            Case "gif"
                Return "image/gif"
            Case "png"
                Return "image/png"
            Case "bmp"
                Return "image/bmp"
            Case "tif", "tiff"
                Return "image/tiff"
            Case "ico"
                Return "image/vnd.microsoft.icon"
            Case "zip"
                Return "application/zip"
            Case "htm", "html"
                Return "text/HTML"
            Case "txt"
                Return "text/plain"
            Case "xml"
                Return "text/xml"
            Case Else
                Return "application/octet-stream"
        End Select
    End Function
End Class
