Namespace Models
    Public Class MintNftRequestData
        Public Property ExternalId As String
        Public Property NftContract As eNftContractType
        Public Property ContractDate As DateTime
        Public Property ContractNumber As String
        Public Property WaitForResult As Boolean
        Public Property SerialNumbers As List(Of MintTaskSerialNumber)
        Public Property TokenDistributions As List(Of MintTaskTokenDistribution)
    End Class

    Public Class MintTaskSerialNumber
        Public Property SerialNumber As String
    End Class

    Public Class MintTaskTokenDistribution
        Public Property Address As String
        Public Property Shares As Integer
    End Class

    Public Enum eNftContractType
        viaBTC = 1
        eZil = 2
        Antpool = 3
        F2Pool = 5
        emcd = 6
        Miningcore = 7
    End Enum

End Namespace