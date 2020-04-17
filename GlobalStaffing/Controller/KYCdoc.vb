Imports System.Data.SqlClient

<Serializable>
Public Class KYCdoc
    Public Property ID As Integer

    Public Property typeID As eType
    Public Property img As Byte()
    Public Property Verified As Integer

    Public Sub New()
        ID = -1
    End Sub

    Public Sub New(R As DataRow)
        Me.ID = R("id")
        Me.typeID = R("typeID")
        Me.Verified = Common.ConvertBoolean(R("verified"))
    End Sub

    Public Enum eType As Integer
        None = 0
        Passport = 1
        Driver_License = 2
        Identity_Card = 3
        Company_Identification = 4
        Beneficial_Owners = 5
    End Enum

    Public Sub Save(CN As SqlConnection, KYCid As Integer, Delete As Boolean)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@kycid", KYCid))
        If Not Delete Then params.Add(New SqlParameter("@typeID", typeID))
        If ID <= 0 Then params.Add(New SqlParameter("@img", img))
        params.Add(New SqlParameter("@verified", Verified))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveKYCdoc", params.ToArray)
        ID = DT.Rows(0).Item("id")
    End Sub
End Class
