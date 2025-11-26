Imports System.Numerics

Public Class GetCustomersResult
    Public Property customers As New List(Of CustomerViewCompliance)
End Class

Public Class CustomerViewCompliance
    Public Property id As Integer
    Public Property name As String
    Public Property startDate As String
    Public Property feeReplenishMin As Decimal
    Public Property feeExchangeSpread As Decimal
    Public Property activeStatus As Customer.eActiveStatus
    Public Property tag As String
    Public Property tierID As Integer
    Public Property allowSystemExchange As Boolean
    Public Property allowGasReplenish As Boolean
    Public Property allowHotWallet As Boolean
    Public Property allowReserve As Boolean

    Public status As eStatus


    Public Property themeName As String
    Public Property reserveName As String
    Public Property masterUsername As String
    Public Property versionStamp As Long

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        Me.id = R("id")
        Me.name = R("name").ToString
        Me.startDate = Common.ConvertDate(R("startdate"))
        Me.feeReplenishMin = Common.ConvertDecimal(R("feeReplenishMin"))
        Me.feeExchangeSpread = Common.ConvertDecimal(R("feeExchangeSpread"))
        Me.activeStatus = Common.ConvertInteger(R("activeStatus"))
        Me.tag = R("tag").ToString
        Me.tierID = Common.ConvertInteger(R("tierID"))
        Me.allowSystemExchange = Common.ConvertBoolean(R("allowSystemExchange"))
        Me.allowGasReplenish = Common.ConvertBoolean(R("allowGasReplenish"))
        Me.allowHotWallet = Common.ConvertBoolean(R("allowHotWallet"))
        Me.allowReserve = Common.ConvertBoolean(R("allowReserve"))

        Me.themeName = R("themeName").ToString
        Me.reserveName = R("reserveName").ToString
        Me.masterUsername = R("masterUsername").ToString

        Me.versionStamp = Common.ConvertLong(R("versionStamp"))
        Me.status = eStatus.Existing
    End Sub
End Class