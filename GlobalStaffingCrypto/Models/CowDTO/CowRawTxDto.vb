Imports System.Numerics
Imports GlobalStaffingCrypto.CowSwapService
Imports Nethereum.Signer

Public Class CowRawTxDto
    Public Property PermitPrepearedOrGranted As Boolean
    Public Property ItIsCowSwap As Boolean
    Public Property PermitSignature As SignatureResult
    Public Property OrderData As CowMsgDto
    Public Property OrderSignature As SignatureResult
    Public Property PermitDeadLine As BigInteger
End Class
