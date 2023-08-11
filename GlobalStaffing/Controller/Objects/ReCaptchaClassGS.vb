Imports Newtonsoft.Json

Public Class ReCaptchaClassGS
    Public Shared Function Validate(ByVal EncodedResponse As String) As String
        Dim client = New System.Net.WebClient()

        Dim PrivateKey As String = "6LcD6cwUAAAAAHjBZWF6AfXp8bnuat44s5XeT1N4"

        Dim GoogleReply = client.DownloadString(String.Format("https://www.google.com/recaptcha/api/siteverify?secret={0}&response={1}", PrivateKey, EncodedResponse))

        Dim captchaResponse = Newtonsoft.Json.JsonConvert.DeserializeObject(Of ReCaptchaClassGS)(GoogleReply)

        Return captchaResponse.Success
    End Function
    Public Shared Function ValidateV3(PrivateKey As String, ByVal EncodedResponse As String) As String
        Dim client = New System.Net.WebClient()

        'Dim PrivateKey As String = "6LcQeAgdAAAAAEmHMBHimGrt1XjQn_Rx0iHIzFnm"

        Dim GoogleReply = client.DownloadString(String.Format("https://www.google.com/recaptcha/api/siteverify?secret={0}&response={1}", PrivateKey, EncodedResponse))

        Dim captchaResponse = Newtonsoft.Json.JsonConvert.DeserializeObject(Of ReCaptchaClassGS)(GoogleReply)

        Return captchaResponse.Success
    End Function


    <JsonProperty("success")>
    Public Property Success() As String
        Get
            Return m_Success
        End Get
        Set(value As String)
            m_Success = value
        End Set
    End Property
    Private m_Success As String

    <JsonProperty("error-codes")>
    Public Property ErrorCodes() As List(Of String)
        Get
            Return m_ErrorCodes
        End Get
        Set(value As List(Of String))
            m_ErrorCodes = value
        End Set
    End Property

    Private m_ErrorCodes As List(Of String)

End Class