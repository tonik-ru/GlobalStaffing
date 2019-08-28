
Imports System.Configuration
Imports System.Net

<WorkingPeriod(60)>
Public Class GasPriceHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim ser = New System.Web.Script.Serialization.JavaScriptSerializer
            Dim json As String
            Using wc As New WebClient
                json = Await wc.DownloadStringTaskAsync("https://ethgasstation.info/json/ethgasAPI.json")
            End Using
            Dim obj = ser.DeserializeObject(json)
            If TypeOf obj Is Dictionary(Of String, Object) Then
                Dim d = CType(obj, Dictionary(Of String, Object))
                Dim fieldName As String = Nothing
                Dim reader = New AppSettingsReader()
                Try
                    fieldName = reader.GetValue("EthSelectGasPrice", GetType(String))
                Catch ex As Exception

                End Try
                If String.IsNullOrEmpty(fieldName) OrElse d.ContainsKey(fieldName) = False Then fieldName = "average"

                Dim gasPrice = Convert.ToDecimal(d(fieldName)) * 100000000 ' price * 1e9(convert to Gwei) / 10(from api rule) => price * 1e8
                GlobalStaffingCrypto.Eth.RecommendedGasPrice = gasPrice
            End If
        Catch ex As Exception
            Logger.Log("GasPriceHandler.RunAsync", ex)
        End Try
    End Function
End Class
