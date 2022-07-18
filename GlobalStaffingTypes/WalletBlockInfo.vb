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


Public Class WalletFullBlockInfo
    Public Property Blockchain As String
    Public Property StorageLastBlock As ULong
    Public Property RefundWalletLastBlock As ULong
    Public Property TempWalletLastBlock As ULong
    Public Property ArchiveLastBlock As ULong
    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Blockchain = r.Field(Of String)("Blockchain")
        StorageLastBlock = Common.ConvertULong(r("StorageLastBlock"))
        RefundWalletLastBlock = Common.ConvertULong(r("RefundWalletLastBlock"))
        TempWalletLastBlock = Common.ConvertULong(r("TempWalletLastBlock"))
        ArchiveLastBlock = Common.ConvertULong(r("archiveLastBlock"))
    End Sub
End Class