Imports GlobalStaffing
Imports GlobalStaffingCrypto.Models

Public Class CryptoExtDataHelper
    Public Shared Function CreateExtData(c As Customer) As ExtData
        If c Is Nothing Then Return Nothing
        Return New ExtData With
            {
                .ThemeId = c.themeID
            }
    End Function

    Public Shared Function CreateExtData(id As Integer) As ExtData
        Return New ExtData With
            {
                .ThemeId = id
            }
    End Function

    Public Shared Function CreateExtData(td As TransactionDetail) As ExtData
        If td Is Nothing Then Return Nothing
        Return New ExtData With
            {
                .ThemeId = td.ThemeId
            }
    End Function

    Public Shared Function CreateExtData(t As Transaction) As ExtData
        If t Is Nothing Then Return Nothing
        Return New ExtData With
            {
                .ThemeId = t.ThemeId
            }
    End Function

    Public Shared Function CreateExtData(r As Replenishment) As ExtData
        If r Is Nothing Then Return Nothing
        Return New ExtData With
            {
                .ThemeId = r.ThemeId
            }
    End Function

    Public Shared Function CreateExtData(x As CustomerAppInfo) As ExtData
        If x Is Nothing Then Return Nothing
        Return New ExtData With
            {
                .ThemeId = x.ThemeId
            }
    End Function
End Class
