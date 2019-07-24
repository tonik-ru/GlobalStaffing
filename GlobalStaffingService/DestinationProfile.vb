Imports System.Configuration
Imports VaultClient

Public Class DestinationProfile
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        addressID = GlobalStaffing.Common.ConvertInteger(R("addressID"))
        publicAddressID = GlobalStaffing.Common.ConvertInteger(R("publicAddressID"))
        Type = GlobalStaffing.Common.ConvertInteger(R("type"))
        withdrawApiKey = GlobalStaffing.Common.ConvertString(R("withdrawApiKey"))
        Try
            withdrawSecretKeyID = GetSecretKey(GlobalStaffing.Common.ConvertString(R("withdrawSecretKeyID")))
        Catch ex As Security.Cryptography.CryptographicException
            If ex.Message.IndexOf("Key does not exist") >= 0 Then
                Throw New Exception("Wrong data in withdrawSecretKeyID column of destinationProfile table for record with id=" & ID.ToString())
            End If
            Throw New Exception("Unexpected error.", ex)
        End Try
        withdrawExchangeID = GlobalStaffing.Common.ConvertInteger(R("withdrawExchangeID"))
        withdrawBankID = GlobalStaffing.Common.ConvertInteger(R("withdrawBankID"))
        toAddress = GlobalStaffing.Common.ConvertString(R("destinationWallet"))
        toCoinCode = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        fiatLimit7Day = GlobalStaffing.Common.ConvertDecimal(R("fiatLimit7day"))
        fiatLimit30Day = GlobalStaffing.Common.ConvertDecimal(R("fiatLimit30day"))
        Locked = GlobalStaffing.Common.ConvertBoolean(R("locked"))
    End Sub
    Public Property ID As Integer
    Public Property addressID As Integer
    Public Property publicAddressID As Integer
    Public Property Type As Integer
    Public Property withdrawApiKey As String
    Public Property withdrawSecretKeyID As String
    Public Property withdrawExchangeID As Integer
    Public Property withdrawBankID As String
    Public Property toAddress As String
    Public Property toCoinCode As String
    Public Property createDate As Date
    Public Property fiatLimit7Day As Decimal
    Public Property fiatLimit30Day As Decimal
    Public Property Locked As Boolean

    Private Function GetSecretKey(keyID As String) As String
        'Return privateKeyID
        If String.IsNullOrEmpty(keyID) = False Then
            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}


            Return vault.GetString(0, New StorageKey(keyID))
        Else
            Return ""
        End If
    End Function
End Class
