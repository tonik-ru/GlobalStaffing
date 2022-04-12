Imports GlobalStaffing.DbAccess

Public Class WalletBlockInfo
    Public Property Blockchain As String
    Public Property StorageLastBlock As ULong

    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Blockchain = r.Field(Of String)("Blockchain")
        StorageLastBlock = Common.ConvertULong(r("StorageLastBlock"))
    End Sub

End Class
