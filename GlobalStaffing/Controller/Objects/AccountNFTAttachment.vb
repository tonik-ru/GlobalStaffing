Imports System.Data.SqlClient

Public Class AccountNFTAttachment
    Public Property id As Integer
    Public Property name As String
    Public Property type As eType
    Public Property filename As String
    Public Property startDate As DateTime
    Public Property endDate As DateTime
    Public Property renewInterval As Integer

    Public Property data As String
    Public Property bytes As Byte()

    Public Property status As eStatus

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        id = R("id")
        name = R("name").ToString
        type = Common.ConvertInteger(R("type"))
        filename = IO.Path.GetFileName(R("filename").ToString)
        status = eStatus.Existing
    End Sub

    Public Function Save(NftID As Integer, AssetID As Integer) As Boolean
        If bytes IsNot Nothing Then
            If type = eType.NftAgreement Then
                Using file = New IO.FileStream(filename, IO.FileMode.Create, IO.FileAccess.Write)
                    Dim ms = New IO.MemoryStream(bytes)
                    ms.CopyTo(file)
                End Using
            Else
                Using ms = New IO.MemoryStream(bytes)
                    Using img = Drawing.Image.FromStream(ms)
                        If IO.File.Exists(filename) Then
                            IO.File.Delete(filename)
                        End If
                        img.Save(filename, Drawing.Imaging.ImageFormat.Jpeg)
                    End Using
                End Using
            End If

            filename = IO.Path.GetFileName(filename)

            bytes = Nothing
        End If

        Dim UserID = Common.ConvertInteger(SessionBasket.CurrentVisitor?.User?.ID)
        If UserID = 0 Then UserID = 1 'system

        If NftID > 0 OrElse AssetID > 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)

            params.Add(New SqlParameter("@id", id))
            params.Add(New SqlParameter("@type", type))
            If UserID > 0 Then params.Add(New SqlParameter("@createBy", UserID))
            If status = eStatus.Deleted Then
                params.Add(New SqlParameter("@deleteBy", UserID))
            End If
            If NftID > 0 Then params.Add(New SqlParameter("@nftID", NftID))
            If AssetID > 0 Then params.Add(New SqlParameter("@assetID", AssetID))
            If name <> "" Then params.Add(New SqlParameter("@name", name))
            If filename <> "" Then params.Add(New SqlParameter("@filename", filename))
            If startDate > #1/1/2000# Then params.Add(New SqlParameter("@startDate", startDate))
            If endDate > #1/1/2000# Then params.Add(New SqlParameter("@endDate", endDate))
            If renewInterval > 0 Then params.Add(New SqlParameter("@renewInterval", renewInterval))

            Dim DT = DB.ExecuteDT(CN, "spSaveNftAttachment", params.ToArray)

            id = DT.Rows(0).Item("id")
        End If
        Return True
    End Function
    Public Function Clone() As AccountNFTAttachment
        Dim x = Me.MemberwiseClone
        x.data = ""
        x.bytes = Nothing

        Return x
    End Function

    Public Enum eType
        General = 0
        NftAgreement = 1
        NFtAgreementAmendment = 2
        NftAgreementReserved1 = 3
        NftAgreementReserved2 = 4
        NftAgreementReserved3 = 5
        NftAgreementReserved4 = 6
        NftAgreementReserved5 = 7
        Shipping = 8
        Facility = 9
        Customer = 10
    End Enum
End Class
