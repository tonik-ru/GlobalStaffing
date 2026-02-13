Imports System.Numerics

Public Class BlockchainDetail
    Public Sub New()

    End Sub

    Public Property coinCode As String
    Public Property txID As String
    Public Property blockNum As BigInteger
    Public Property amount As BigInteger
    Public Property gasLimit As BigInteger
    Public Property gasUsed As BigInteger
    Public Property gasPrice As BigInteger
    Public Property Confirmations As BigInteger
    Public Property Nonce As BigInteger
    Public Property From As String
    Public Property [To] As String
    Public Property ConfirmStatus As Integer
    Public Property ContractAddress As String
    Public Property btcOutputs As BtcOutput()
    Public Property Network As String
    Public Property GasCoinCode As String
    'Public Property GasAmount As Decimal
    Public Property LogIndex As Integer

    Public ReadOnly Property gasUsedEth As Decimal
        Get
            Return CDec(gasUsed * gasPrice) / 1000000000000000000D '1e+18
        End Get
    End Property

    Public ReadOnly Property gasUsedBtc As Decimal
        Get
            Return CDec(gasUsed) / 100000000D
        End Get
    End Property

    'Public ReadOnly Property gasUsedTrx As Decimal
    '    Get
    '        Return CDec(gasPrice) / CDec(Math.Pow(10, 6))
    '    End Get
    'End Property


    Public Class BtcOutput
        Public Property Address As String
        Public Property Amount As BigInteger
    End Class
End Class
