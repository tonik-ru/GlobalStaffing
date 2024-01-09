Public Class NFTHarvestData
    Public Property type As eNFTHarvestDataType
    Public Property accessKey As String
    Public Property userID As String
    Public Property apiKey As String
    Public Property accountName As String
    Public Property minimalPaymentAmount As String
End Class

Public Enum eNFTHarvestDataType
    None = 0
    viaBTC = 1
    eZil = 2
    Antpool = 3
    niceHash = 4
End Enum