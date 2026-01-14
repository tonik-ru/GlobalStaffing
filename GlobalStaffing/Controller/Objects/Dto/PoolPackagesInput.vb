Imports Org.BouncyCastle.Bcpg.OpenPgp

Public Class PoolPackagesInput
    Public Property fromDt As DateTime
    Public Property toDt As DateTime
    Public Property clientID As Integer

    Public Property watcherInfo As watcherData
End Class

Public Class watcherData
    Public Property viewKey As String
    Public Property poolID As String
    Public Property userID As String

    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property clientID As Integer
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property managerID As Integer
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property nftID As Integer
End Class