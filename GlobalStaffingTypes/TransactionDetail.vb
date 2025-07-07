Imports System.Numerics
Imports Nethereum.Hex.HexTypes
Imports Nethereum.Hex.HexConvertors.Extensions
Imports GlobalStaffingCrypto

Public Class TransactionDetail
    Public Property id As Integer
    Public Property transactionID As Integer
    Public Property intermediateID As Integer
    Public Property reserveID As Integer
    Public Property investID As Integer
    Public Property dt As DateTime
    Public Property txID As String
    Public Property rawTx As String
    Public Property fromWallet As String
    Public Property toWallet As String
    Public Property fromCoinCode As String
    Public Property fromAmount As Decimal
    Public Property gasLimit As BigInteger
    Public Property gasPrice As BigInteger
    Public Property nonce As BigInteger
    Public Property isGas As Boolean
    Public Property groupID As String
    Public Property customerID As Integer
    Public Property transactionSpeed As Integer
    Public Property privateKeyID As String
    Public Property signerKeyID As String
    Public Property lastError As String
    Public Property Status As Boolean?
    Public Property FiatCode As String
    Public Property GasUsed As Decimal
    Public Property GasFiat As Decimal
    Public Property Network As String
    Public Property BlockNumber As ULong
    Public Property ThemeId As Integer
    Public Property AllowDecrease As Boolean
    Public Property SignStatus As eSignTransactionStatus
    Public Property ExchangeState As ExchangeTaskState
    Public Sub New()
    End Sub
    Public Sub New(CustomerID As Integer, transactionSpeed As eTransferSpeed, R As DataRow)
        Me.New(R)
        Me.customerID = CustomerID
        Me.transactionSpeed = transactionSpeed
    End Sub
    Public Sub New(R As DataRow)
        id = R("id")
        FiatCode = R("fiatCode").ToString
        transactionID = Val(R("transactionID").ToString)
        intermediateID = Val(R("intermediateID").ToString)
        reserveID = Val(R("reserveID").ToString)
        investID = Val(R("investID").ToString)
        dt = R("dt")
        txID = R("txID").ToString()
        rawTx = R("rawTx").ToString()
        fromWallet = R("fromWallet").ToString()
        toWallet = R("toWallet").ToString()
        fromCoinCode = R("fromCoinCode").ToString
        fromAmount = R("fromAmount")
        gasLimit = CDec(R("gasLimit"))
        gasPrice = CDec(R("gasPrice"))
        nonce = CDec(R("nonce"))
        isGas = Common.ConvertBoolean(R("isGas"))
        groupID = R("groupID").ToString
        If R.Table.Columns.Contains("customerID") Then
            customerID = Common.ConvertInteger(R("customerID"))
            transactionSpeed = Common.ConvertInteger(R("transactionSpeeed"))
        End If
        privateKeyID = Common.ConvertString(R("pkID"))
        signerKeyID = Common.ConvertString(R("skID"))
        lastError = Common.ConvertString(R("lastError"))
        If Not R.IsNull("status") Then
            Status = (Common.ConvertInteger(R("status")) = 2)
        End If
        GasUsed = Common.ConvertDecimal(R("gasUsed"))
        GasFiat = Common.ConvertDecimal(R("gasFiat"))
        Network = Common.ConvertString(R("network"))
        BlockNumber = Common.ConvertULong(R("blockNumber"))
        If R.Table.Columns.Contains("themeId") Then
            ThemeId = Common.ConvertInteger(R("themeId"))
        End If
        AllowDecrease = Common.ConvertBoolean(R("allowDecrease"))
        SignStatus = Common.ConvertByte(R("signStatus"))
        If R.Table.Columns.Contains("exchangeState") Then
            ExchangeState = CType(Common.ConvertByte(R("exchangeState")), GlobalStaffingCrypto.ExchangeTaskState)
        End If
        EnsureHexPrefixes()
    End Sub

    Public Overrides Function ToString() As String
        Return Me.id & " - " & fromWallet & " - " & nonce.ToString
    End Function

    Private Sub EnsureHexPrefixes()
        Dim networksWithHexPrefix = {"ETH", "BB"}
        If networksWithHexPrefix.Any(Function(x) String.Compare(x, Network, True) = 0) AndAlso Len(txID) > 0 Then
            txID = txID.EnsureHexPrefix
            rawTx = rawTx.EnsureHexPrefix
            fromWallet = fromWallet.EnsureHexPrefix
            toWallet = toWallet.EnsureHexPrefix
        End If
    End Sub
End Class
