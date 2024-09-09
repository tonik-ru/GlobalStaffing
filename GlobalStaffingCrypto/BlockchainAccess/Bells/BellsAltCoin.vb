Imports NBitcoin
Imports NBitcoin.Altcoins.DogeCash
Imports NBitcoin.DataEncoders

Namespace BlockchainAccess.Bells
    Public Class BellsAltCoin
        Public Class Bellscoin
            Inherits NetworkSetBase

            Private Shared _instance As Bellscoin = New Bellscoin()
            Public Shared ReadOnly Property Instance As Bellscoin
                Get
                    Return _instance
                End Get
            End Property

            Public Overrides ReadOnly Property CryptoCode As String
                Get
                    Return "BEL"
                End Get
            End Property

            Protected Overrides Function CreateMainnet() As NetworkBuilder
                Dim builder = New NetworkBuilder()
                builder.SetConsensus(New Consensus With
                    {
                    .SupportSegwit = False,
                    .ConsensusFactory = New ConsensusFactory()
                    }) _
                .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {25}) _
                .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {30}) _
                .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {153}) _
                .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H2, &HFA, &HC3, &H98}) _
                .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H2, &HFA, &HC3, &H98}) _
                .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("bel")) _
                .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("bel")) _
                .SetPort(19919) _
                .SetRPCPort(19918) _
                .SetName("bells-main") _
                .AddAlias("bells-mainnet") _
                .AddAlias("bellscoin-mainnet") _
                .AddAlias("bellscoin-main") _
                .SetUriScheme("bel")

                builder.SetMagic(CUInt(4190024921))
                builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000")
                Return builder
            End Function

            Protected Overrides Function CreateTestnet() As NetworkBuilder
                Dim builder = New NetworkBuilder()
                builder.SetConsensus(New Consensus With
                    {
                    .SupportSegwit = False,
                    .ConsensusFactory = New ConsensusFactory()
                    }) _
                .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {25}) _
                .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {30}) _
                .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {153}) _
                .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H2, &HFA, &HC3, &H98}) _
                .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H2, &HFA, &HC3, &H98}) _
                .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("bel")) _
                .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("bel")) _
                .SetPort(19919) _
                .SetRPCPort(19918) _
                .SetName("bells-test") _
                .AddAlias("bells-testbet") _
                .SetUriScheme("bel")

                builder.SetMagic(CUInt(4190024921))
                builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000")
                Return builder
            End Function

            Protected Overrides Function CreateRegtest() As NetworkBuilder
                Dim builder = New NetworkBuilder()
                builder.SetConsensus(New Consensus With
                    {
                    .SupportSegwit = False,
                    .ConsensusFactory = New ConsensusFactory()
                    }) _
                .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, New Byte() {25}) _
                .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, New Byte() {30}) _
                .SetBase58Bytes(Base58Type.SECRET_KEY, New Byte() {153}) _
                .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, New Byte() {&H2, &HFA, &HC3, &H98}) _
                .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, New Byte() {&H2, &HFA, &HC3, &H98}) _
                .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("bel")) _
                .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("bel")) _
                .SetPort(19919) _
                .SetRPCPort(19918) _
                .SetName("bells-regtest") _
                .AddAlias("bells-reg") _
                .SetUriScheme("bel")

                builder.SetMagic(CUInt(4190024921))
                builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000")
                Return builder
            End Function
        End Class
    End Class
End Namespace