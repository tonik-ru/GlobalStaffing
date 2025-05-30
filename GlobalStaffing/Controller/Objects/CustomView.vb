Imports System.Xml.Serialization

'<Serializable()>
Public Class CustomView
    Public Property id As Integer
    Public Property name As String
    Public Property viewType As eViewType
    Public Property data As List(Of CustomViewDetail)
    Public Property createDate As DateTime
    Public Property customerID As Integer

    Public Enum eViewType
        None = 0
        MiningWorkers = 1
        DashboardAccounts = 2
    End Enum

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        Me.id = R("id")
        Me.name = R("name").ToString
        Me.viewType = R("viewType")
        Me.createDate = R("createDate")
        Me.customerID = Common.ConvertInteger(R("customerID"))

        If R("viewData").ToString <> "" Then
            Dim serializer As New XmlSerializer(GetType(List(Of CustomViewDetail)))
            Using temp = New IO.StringReader(R("viewData").ToString)
                data = CType(serializer.Deserialize(temp), List(Of CustomViewDetail))
            End Using
        Else
            'sample
            data = New List(Of CustomViewDetail)
            data.Add(New CustomViewDetail With {.type = CustomViewDetail.eDetailType.Column, .target = "brand", .sort = 1, .visible = False})
            data.Add(New CustomViewDetail With {.type = CustomViewDetail.eDetailType.Column, .target = "address", .value1 = "asc"})
            data.Add(New CustomViewDetail With {.type = CustomViewDetail.eDetailType.Filter, .target = "status", .value1 = "1"})
            data.Add(New CustomViewDetail With {.type = CustomViewDetail.eDetailType.Tag, .target = "repair", .value1 = "3"})
        End If
    End Sub
End Class

'<Serializable()>
Public Class CustomViewDetail
    Public Property type As eDetailType
    Public Property target As String
    Public Property value1 As String
    Public Property value2 As String
    Public Property sort As Integer
    Public Property visible As Boolean


    Public Enum eDetailType
        None = 0
        Column = 1
        Filter = 2
        Tag = 3
    End Enum
End Class
