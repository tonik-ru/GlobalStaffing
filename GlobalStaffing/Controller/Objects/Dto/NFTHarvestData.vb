Public Class NFTHarvestData
    Public Property type As eNFTHarvestDataType
    Public Property accessKey As String
    Public Property userID As String
End Class

Public Enum eNFTHarvestDataType
    None = 0
    viaBTC = 1
End Enum