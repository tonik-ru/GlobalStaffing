Imports NBitcoin
Imports NBitcoin.DataEncoders

Namespace BlockchainAccess.AltNetworks
    Public Class Shibacoin
        Inherits NetworkSetBase

        Private Shared _instance As Shibacoin = New Shibacoin()
        Public Shared ReadOnly Property Instance As Shibacoin
            Get
                Return _instance
            End Get
        End Property

        Public Overrides ReadOnly Property CryptoCode As String
            Get
                Return "SHIC"
            End Get
        End Property

        Protected Overrides Function CreateMainnet() As NetworkBuilder
            Dim builder = New NetworkBuilder()
            builder.SetConsensus(New Consensus With
                    {
                    .SupportSegwit = False,
                    .ConsensusFactory = New ConsensusFactory()
                    }) _
                .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {&H3F}) _
                .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {&H16}) _
                .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {&H9E}) _
                .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H2, &HFA, &HDA, &HFE}) _
                .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H2, &HFA, &HC4, &H95}) _
                .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("shiba")) _
                .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("shiba")) _
                .SetPort(9771) _
                .SetRPCPort(9240) _
                .SetName("shiba-main") _
                .AddAlias("shiba-mainnet") _
                .AddAlias("shibacoin-mainnet") _
                .AddAlias("shibacoin-main") _
                .SetUriScheme("jkc")

            builder.SetMagic(CUInt(4223710939))
            'need to find real genesis data!
            builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000")
            Return builder
        End Function

        'NOT IMPLEMENTED
        Protected Overrides Function CreateTestnet() As NetworkBuilder
            Dim builder = New NetworkBuilder()
            builder.SetConsensus(New Consensus With
                    {
                    .SupportSegwit = False,
                    .ConsensusFactory = New ConsensusFactory()
                    }) _
                .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {&H71}) _
                .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {&HC4}) _
                .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {&HF1}) _
                .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H4, &H35, &H88, &HCB}) _
                .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H4, &H35, &H81, &H95}) _
                .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("shiba")) _
                .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("shiba")) _
                .SetPort(19919) _
                .SetRPCPort(19918) _
                .SetName("shiba-test") _
                .AddAlias("shiba-testbet") _
                .SetUriScheme("shiba")

            builder.SetMagic(CUInt(4223710939))
            builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000")
            Return builder
        End Function

        'NOT IMPLEMENTED
        Protected Overrides Function CreateRegtest() As NetworkBuilder
            Dim builder = New NetworkBuilder()
            builder.SetConsensus(New Consensus With
                    {
                    .SupportSegwit = False,
                    .ConsensusFactory = New ConsensusFactory()
                    }) _
                .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {&H6F}) _
                .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {&HC4}) _
                .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {&HEF}) _
                .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H4, &H35, &H84, &HCD}) _
                .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H4, &H35, &H82, &H97}) _
                .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("shiba")) _
                .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("shiba")) _
                .SetPort(19919) _
                .SetRPCPort(19918) _
                .SetName("shiba-regtest") _
                .AddAlias("shiba-reg") _
                .SetUriScheme("shiba")

            builder.SetMagic(CUInt(4190024921))
            builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000")
            Return builder
        End Function
    End Class
End Namespace