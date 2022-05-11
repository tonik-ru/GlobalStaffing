Public Class SaveAccountInput
    Public Property data As Account.AccountView3
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property App As App 'saveApp
End Class
