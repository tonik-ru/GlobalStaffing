Imports System.ServiceModel.Configuration
Imports Microsoft.Ajax.Utilities
Imports WyreApi.Model

Public Class NftInvoice
    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        Me.id = R("id")
        Me.clientID = R("clientId")
        Me.managerID = R("managerId")
        Me.locationID = R("locationId")
        Me.nftID = R("nftid")
        Me.typeID = R("typeId")
        Me.memo = R("memo").ToString
        Me.createDate = R("createDate")
        Me.approveDate = Common.ConvertDate(R("approveDate"))
        Me.approveBy = R("approveBy").ToString
        Me.startDate = Common.ConvertDate(R("startDate"))
        Me.endDate = Common.ConvertDate(R("endDate"))
        Me.ruleID = Common.ConvertInteger(R("ruleID"))
        Me.payInvoiceID = Common.ConvertInteger(R("invoiceID"))
        Me.settleDate = Common.ConvertDate(R("settleDate"))
        Me.transactionID = Common.ConvertInteger(R("transactionID"))
        Me.transactionDate = Common.ConvertDate(R("transactionDate"))

        If transactionID > 0 OrElse settleDate > #1/1/2000# Then
            status = eStatus.Processed
        ElseIf approveDate > #1/1/2000# Then
            status = eStatus.Approved
        Else
            status = eStatus.Pending
        End If

        Dim allitems = R.GetChildRows("Items").Select(Function(x) New NftInvoiceItem(x)).ToList

        Dim rows As List(Of DataRow) = R.GetChildRows("Items").ToList
        For Each gr In rows.GroupBy(Function(x) x("groupName").ToString)
            Dim g As New NftInvoiceGroup With {.name = gr.Key}
            g.items = gr.ToList.Select(Function(x)
                                           Return New NftInvoiceItem(x)
                                       End Function).ToList
            g.totalQty = g.items.Sum(Function(x) x.qty)
            g.totalFiat = g.items.Sum(Function(x) x.qty * x.amountFiat)

            Me.items.Add(g)
        Next
    End Sub

    Public Property id As Integer
    Public Property clientID As Integer
    Public Property managerID As Integer
    Public Property locationID As Integer
    Public Property nftID As Integer
    Public Property typeID As eType
    Public Property status As eStatus
    Public Property memo As String
    Public Property createDate As DateTime
    Public Property approveDate As DateTime
    Public Property approveBy As String
    Public Property startDate As DateTime
    Public Property endDate As DateTime
    Public Property ruleID As Integer


    Public Property payInvoiceID As Integer
    Public Property settleDate As DateTime
    Public Property transactionID As Integer
    Public Property transactionDate As DateTime

    Enum eType
        ClientInvoice = 0
        Hosting = 1
        Onsite = 2
        Remote = 3
        Admin = 4
    End Enum
    Enum eStatus
        None = 0
        Pending = 1
        Approved = 2
        Processed = 3
    End Enum

    Public Property items As New List(Of NftInvoiceGroup)


    Public Class NftInvoiceGroup
        Public Property name As String
        Public Property totalQty As Integer
        Public Property totalFiat As Decimal

        Public Property items As New List(Of NftInvoiceItem)
    End Class
    Public Class NftInvoiceItem
        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)
            Me.id = R("id")
            Me.description = R("description").ToString
            Me.note = R("note").ToString
            Me.qty = R("qty")
            Me.amountFiat = R("amountFiat")
            Me.startDate = R("startDate")
            Me.endDate = R("endDate")

            Me.kWused = Common.ConvertDecimal(R("indexValue"))
            Me.hashrateUsed = Common.ConvertDecimal(R("indexValue2"))
            Me.kwSpec = Common.ConvertDecimal(R("indexValue3"))
            Me.hashrateSpec = Common.ConvertDecimal(R("indexValue4"))
        End Sub

        Public Property id As Integer
        Public Property description As String
        Public Property note As String
        Public Property qty As Integer
        Public Property amountFiat As Decimal
        Public Property startDate As DateTime
        Public Property endDate As DateTime

        Public Property kWused As Decimal 'indexValue
        Public Property hashrateUsed As Decimal 'indexValue2
        Public Property kwSpec As Decimal 'indexValue3
        Public Property hashrateSpec As Decimal 'indexValue4
    End Class
End Class
