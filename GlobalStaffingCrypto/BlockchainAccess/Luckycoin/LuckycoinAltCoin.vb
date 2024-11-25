Imports NBitcoin
Imports NBitcoin.Altcoins.DogeCash
Imports NBitcoin.DataEncoders

Namespace BlockchainAccess.Luckycoin
    Public Class LuckycoinAltCoin
        Public Class Luckycoin
            Inherits NetworkSetBase

            Private Shared _instance As Luckycoin = New Luckycoin()
            Public Shared ReadOnly Property Instance As Luckycoin
                Get
                    Return _instance
                End Get
            End Property

            Public Overrides ReadOnly Property CryptoCode As String
                Get
                    Return "LKY"
                End Get
            End Property

            Protected Overrides Function CreateMainnet() As NetworkBuilder
                Dim builder = New NetworkBuilder()
                builder.SetConsensus(New Consensus With
                    {
                    .SupportSegwit = False,
                    .ConsensusFactory = New ConsensusFactory()
                    }) _
                .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {&H2F}) _
                .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {&H5}) _
                .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {&HB0}) _
                .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H4, &H88, &HB2, &H1E}) _
                .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H4, &H88, &HAD, &HE4}) _
                .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("lky")) _
                .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("lky")) _
                .SetPort(9917) _
                .SetRPCPort(19918) _
                .SetName("lky-main") _
                .AddAlias("lky-mainnet") _
                .AddAlias("luckycoin-mainnet") _
                .AddAlias("luckycoin-main") _
                .SetUriScheme("lky")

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
                .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {&H2F}) _
                .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {&H5}) _
                .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {&HB0}) _
                .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H4, &H88, &HB2, &H1E}) _
                .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H4, &H88, &HAD, &HE4}) _
                .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("lky")) _
                .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("lky")) _
                .SetPort(19919) _
                .SetRPCPort(19918) _
                .SetName("lky-test") _
                .AddAlias("lky-testbet") _
                .SetUriScheme("lky")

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
                .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {&H2F}) _
                .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {&H5}) _
                .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {&HB0}) _
                .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H4, &H88, &HB2, &H1E}) _
                .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H4, &H88, &HAD, &HE4}) _
                .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("lky")) _
                .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("lky")) _
                .SetPort(19919) _
                .SetRPCPort(19918) _
                .SetName("lky-regtest") _
                .AddAlias("lky-reg") _
                .SetUriScheme("lky")

                builder.SetMagic(CUInt(4190024921))
                builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000")
                Return builder
            End Function
        End Class
    End Class
End Namespace