Option Strict On

Imports GlobalStaffingCrypto.BlockchainAccess.Model

Namespace Services
    Public Interface IWyreWalletService
        Function FindWalletByAddress(address As String, coinCode As String) As Task(Of CustomerCryptoWalletInfo)
        Function FindWalletByAddress(address As String) As Task(Of CustomerCryptoWalletInfo)
        Function GetAllSrnsByAddress() As Task(Of Dictionary(Of String, String))
    End Interface
End Namespace