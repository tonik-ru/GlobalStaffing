Imports GlobalStaffing
Imports GlobalStaffingCrypto.Models

Public Class CryptoExtDataHelper
    Public Shared Function CreateExtData(c As Customer) As ExtData
        Return Nothing
        If c Is Nothing Then Return Nothing
        Return New ExtData With
            {
                .ThemeId = c.themeID
            }
    End Function

    Public Shared Function CreateExtData(id As Integer) As ExtData
        Return New ExtData With
            {
                .VariantId = id
            }
    End Function

    Public Shared Function CreateExtData(td As TransactionDetail) As ExtData
        Return Nothing
        If td Is Nothing Then Return Nothing
        Return New ExtData With
            {
                .ThemeId = td.ThemeId
            }
    End Function

    Public Shared Function CreateExtData(t As Transaction) As ExtData
        Return Nothing
        If t Is Nothing Then Return Nothing
        Return New ExtData With
            {
                .ThemeId = t.ThemeId
            }
    End Function

    Public Shared Function CreateExtData(r As Replenishment) As ExtData
        Return Nothing
        If r Is Nothing Then Return Nothing
        Return New ExtData With
            {
                .ThemeId = r.ThemeId
            }
    End Function

    Public Shared Function CreateExtData(x As CustomerAppInfo) As ExtData
        Return Nothing
        If x Is Nothing Then Return Nothing
        Return New ExtData With
            {
                .ThemeId = x.ThemeId
            }
    End Function
End Class
