Imports System.Data.SqlClient
Imports VaultClient

<Serializable>
Public Class KYCdoc
    Public Property IsDirty As Boolean

    Public Property ID As Integer
    Public Property typeID As eType
    Public Property imgID As String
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

        Dim temp As IStorageKey = vault.AddData(source)
        imgID = temp.EncodedKey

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

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveKYCdoc", params.ToArray)
        ID = DT.Rows(0).Item("id")

        IsDirty = False
    End Sub

    Public ReadOnly Property IsImageLoaded As Boolean
        Get
            Return img IsNot Nothing
        End Get
    End Property
End Class
