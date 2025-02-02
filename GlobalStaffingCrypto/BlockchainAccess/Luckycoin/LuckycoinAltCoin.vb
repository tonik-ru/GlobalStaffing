'this code was moved to LuckycoinAlt lib
'because we can't call some overriden methods from vb, but can from c#

'Imports System.Reflection
'Imports NBitcoin
'Imports NBitcoin.Crypto
'Imports NBitcoin.DataEncoders

'Namespace BlockchainAccess.AltNetworks
'    Public Class Luckycoin
'        Inherits NetworkSetBase

'        Private Shared _instance As Luckycoin = New Luckycoin()
'        Public Shared ReadOnly Property Instance As Luckycoin
'            Get
'                Return _instance
'            End Get
'        End Property

'        Public Overrides ReadOnly Property CryptoCode As String
'            Get
'                Return "LKY"
'            End Get
'        End Property

'        Protected Overrides Function CreateMainnet() As NetworkBuilder
'            Dim builder = New NetworkBuilder()
'            builder.SetConsensus(New Consensus With
'                {
'                .SupportSegwit = False,
'                .ConsensusFactory = New ConsensusFactory()
'                }) _
'            .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {&H2F}) _
'            .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {&H5}) _
'            .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {&HB0}) _
'            .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H4, &H88, &HB2, &H1E}) _
'            .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H4, &H88, &HAD, &HE4}) _
'            .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("lky")) _
'            .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("lky")) _
'            .SetPort(9917) _
'            .SetRPCPort(19918) _
'            .SetName("lky-main") _
'            .AddAlias("lky-mainnet") _
'            .AddAlias("luckycoin-mainnet") _
'            .AddAlias("luckycoin-main") _
'            .SetUriScheme("lky")

'            builder.SetMagic(CUInt(4223710939))
'            'need to find real genesis data!
'            builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000")
'            Return builder
'        End Function

'        'NOT IMPLEMENTED
'        Protected Overrides Function CreateTestnet() As NetworkBuilder
'            Dim builder = New NetworkBuilder()
'            builder.SetConsensus(New Consensus With
'                {
'                .SupportSegwit = False,
'                .ConsensusFactory = New ConsensusFactory()
'                }) _
'            .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {&H2F}) _
'            .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {&H5}) _
'            .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {&HB0}) _
'            .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H4, &H88, &HB2, &H1E}) _
'            .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H4, &H88, &HAD, &HE4}) _
'            .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("lky")) _
'            .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("lky")) _
'            .SetPort(19919) _
'            .SetRPCPort(19918) _
'            .SetName("lky-test") _
'            .AddAlias("lky-testbet") _
'            .SetUriScheme("lky")

'            builder.SetMagic(CUInt(4223710939))
'            builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000")
'            Return builder
'        End Function

'        'NOT IMPLEMENTED
'        Protected Overrides Function CreateRegtest() As NetworkBuilder
'            Dim builder = New NetworkBuilder()
'            builder.SetConsensus(New Consensus With
'                {
'                .SupportSegwit = False,
'                .ConsensusFactory = New ConsensusFactory()
'                }) _
'            .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {&H2F}) _
'            .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {&H5}) _
'            .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {&HB0}) _
'            .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H4, &H88, &HB2, &H1E}) _
'            .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H4, &H88, &HAD, &HE4}) _
'            .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("lky")) _
'            .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("lky")) _
'            .SetPort(19919) _
'            .SetRPCPort(19918) _
'            .SetName("lky-regtest") _
'            .AddAlias("lky-reg") _
'            .SetUriScheme("lky")

'            builder.SetMagic(CUInt(4190024921))
'            builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000")
'            Return builder
'        End Function
'    End Class

'    Public Class LuckycoinTransaction
'        Inherits Transaction

'        Public Overrides Sub ReadWrite(stream As BitcoinStream)

'            MyBase.ReadWrite(stream)
'        End Sub

'        'Overrides create

'        Public Overrides Function GetSignatureHash(scriptCode As Script, nIn As Integer, nHashType As SigHash, spentOutput As TxOut, sigversion As HashVersion, precomputedTransactionData As PrecomputedTransactionData) As uint256

'            Return MyBase.GetSignatureHash(scriptCode, nIn, nHashType, spentOutput, sigversion, precomputedTransactionData)

'            If sigversion = HashVersion.WitnessV0 Then
'                If spentOutput?.Value Is Nothing OrElse spentOutput.Value = New Money(-1L) Then Throw New ArgumentException("The output being signed with the amount must be provided", NameOf(spentOutput))
'                Dim hashPrevouts As uint256 = uint256.Zero
'                Dim hashSequence As uint256 = uint256.Zero
'                Dim hashOutputs As uint256 = uint256.Zero

'                If (nHashType And SigHash.AnyoneCanPay) = 0 Then
'                    hashPrevouts = If(precomputedTransactionData Is Nothing, GetHashPrevoutsImp(HashVersion.WitnessV0), precomputedTransactionData.HashPrevouts)
'                End If

'                If (nHashType And SigHash.AnyoneCanPay) = 0 AndAlso (CUInt(nHashType) And &H1F) <> CUInt(SigHash.Single) AndAlso (CUInt(nHashType) And &H1F) <> CUInt(SigHash.None) Then
'                    hashSequence = If(precomputedTransactionData Is Nothing, GetHashSequenceImp(HashVersion.WitnessV0), precomputedTransactionData.HashSequence)
'                End If

'                If (CUInt(nHashType) And &H1F) <> CUInt(SigHash.Single) AndAlso (CUInt(nHashType) And &H1F) <> CUInt(SigHash.None) Then
'                    hashOutputs = If(precomputedTransactionData Is Nothing, GetHashOutputsImp(HashVersion.WitnessV0), precomputedTransactionData.HashOutputs)
'                ElseIf (CUInt(nHashType) And &H1F) = CUInt(SigHash.Single) AndAlso nIn < Me.Outputs.Count Then
'                    Dim ss As BitcoinStream = CreateHashWriter(sigversion)
'                    Dim r1 = Me.Outputs(nIn)
'                    r1.ReadWrite(ss)
'                    'ss.ReadWrite(Of IBitcoinSerializable)(r1)
'                    hashOutputs = GetHashImp(ss)
'                End If

'                Dim sss As BitcoinStream = CreateHashWriter(sigversion)
'                'sss.ReadWrite(Me.Version)
'                'sss.ReadWrite(DirectCast(hashPrevouts, NBitcoin.uint256))
'                'sss.ReadWrite(hashSequence)
'                'sss.ReadWrite(Inputs(nIn).PrevOut)
'                'sss.ReadWrite(scriptCode)
'                'sss.ReadWrite(spentOutput.Value.Satoshi)
'                'sss.ReadWrite(CUInt(Inputs(nIn).Sequence))
'                'sss.ReadWrite(hashOutputs)
'                'sss.ReadWriteStruct(LockTime)
'                'sss.ReadWrite(CUInt(nHashType))
'                Return GetHashImp(sss)
'            End If

'        End Function

'        Private Function GetHashPrevoutsImp(hashVersion As HashVersion) As uint256
'            Dim t = Me.GetType()
'            Dim mi = t.GetMethod("GetHashPrevouts", BindingFlags.Instance Or BindingFlags.NonPublic)
'            Return DirectCast(mi.Invoke(mi, New Object() {hashVersion}), uint256)
'        End Function

'        Private Function GetHashSequenceImp(hashVersion As HashVersion) As uint256
'            Dim t = Me.GetType()
'            Dim mi = t.GetMethod("GetHashSequence", BindingFlags.Instance Or BindingFlags.NonPublic)
'            Return DirectCast(mi.Invoke(mi, New Object() {hashVersion}), uint256)
'        End Function

'        Private Function GetHashOutputsImp(hashVersion As HashVersion) As uint256
'            Dim t = Me.GetType()
'            Dim mi = t.GetMethod("GetHashOutputs", BindingFlags.Instance Or BindingFlags.NonPublic)
'            Return DirectCast(mi.Invoke(mi, New Object() {hashVersion}), uint256)
'        End Function

'        Private Shared Function GetHashImp(stream As BitcoinStream) As uint256
'            Dim preimage = DirectCast(stream.Inner, HashStreamBase).GetHash()
'            stream.Inner.Dispose()
'            Return preimage
'        End Function
'    End Class
'End Namespace