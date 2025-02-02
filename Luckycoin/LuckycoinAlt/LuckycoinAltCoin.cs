using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualBasic;
using NBitcoin;
using NBitcoin.Altcoins;
using NBitcoin.Crypto;
using NBitcoin.DataEncoders;
using NBitcoin.Protocol;

namespace LuckycoinAlt.AltNetworks
{

    public class Luckycoin : NetworkSetBase
    {
        private static Luckycoin _instance = new Luckycoin();
        public static Luckycoin Instance
        {
            get
            {
                return _instance;
            }
        }

        public override string CryptoCode
        {
            get
            {
                return "LKY";
            }
        }
        class LuckycoinConsensusFactory : ConsensusFactory
        {
            private LuckycoinConsensusFactory()
            {

            }
            public static LuckycoinConsensusFactory Instance { get; } = new LuckycoinConsensusFactory();

            public override Transaction CreateTransaction()
            {
                return new LuckycoinTransaction(this);
            }
        }

        protected override NetworkBuilder CreateMainnet()
        {
            var builder = new NetworkBuilder();
            builder.SetConsensus(new Consensus()
            {
                SupportSegwit = false,
                ConsensusFactory = LuckycoinConsensusFactory.Instance
            })
            .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, new byte[] { 0x2F })
            .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, new byte[] { 0x5 })
            .SetBase58Bytes(Base58Type.SECRET_KEY, new byte[] { 0xB0 })
            .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, new byte[] { 0x4, 0x88, 0xB2, 0x1E })
            .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, new byte[] { 0x4, 0x88, 0xAD, 0xE4 })
            .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("lky"))
            .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("lky"))
            .SetPort(9917)
            .SetRPCPort(19918)
            .SetName("lky-main")
            .AddAlias("lky-mainnet")
            .AddAlias("luckycoin-mainnet")
            .AddAlias("luckycoin-main")
            .SetUriScheme("lky");

            builder.SetMagic(System.Convert.ToUInt32(4223710939));
            // need to find real genesis data!
            builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000");
            return builder;
        }

        // NOT IMPLEMENTED
        protected override NetworkBuilder CreateTestnet()
        {
            var builder = new NetworkBuilder();
            builder.SetConsensus(new Consensus()
            {
                SupportSegwit = false,
                ConsensusFactory = new ConsensusFactory()
            })
            .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, new byte[] { 0x2F })
            .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, new byte[] { 0x5 })
            .SetBase58Bytes(Base58Type.SECRET_KEY, new byte[] { 0xB0 })
            .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, new byte[] { 0x4, 0x88, 0xB2, 0x1E })
            .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, new byte[] { 0x4, 0x88, 0xAD, 0xE4 })
            .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("lky"))
            .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("lky"))
            .SetPort(19919)
            .SetRPCPort(19918)
            .SetName("lky-test")
            .AddAlias("lky-testbet")
            .SetUriScheme("lky");

            builder.SetMagic(System.Convert.ToUInt32(4223710939));
            builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000");
            return builder;
        }

        // NOT IMPLEMENTED
        protected override NetworkBuilder CreateRegtest()
        {
            var builder = new NetworkBuilder();
            builder.SetConsensus(new Consensus()
            {
                SupportSegwit = false,
                ConsensusFactory = new ConsensusFactory()
            })
            .SetBase58Bytes(Base58Type.PUBKEY_ADDRESS, new byte[] { 0x2F })
            .SetBase58Bytes(Base58Type.SCRIPT_ADDRESS, new byte[] { 0x5 })
            .SetBase58Bytes(Base58Type.SECRET_KEY, new byte[] { 0xB0 })
            .SetBase58Bytes(Base58Type.EXT_PUBLIC_KEY, new byte[] { 0x4, 0x88, 0xB2, 0x1E })
            .SetBase58Bytes(Base58Type.EXT_SECRET_KEY, new byte[] { 0x4, 0x88, 0xAD, 0xE4 })
            .SetBech32(Bech32Type.WITNESS_PUBKEY_ADDRESS, Encoders.Bech32("lky"))
            .SetBech32(Bech32Type.WITNESS_SCRIPT_ADDRESS, Encoders.Bech32("lky"))
            .SetPort(19919)
            .SetRPCPort(19918)
            .SetName("lky-regtest")
            .AddAlias("lky-reg")
            .SetUriScheme("lky");

            builder.SetMagic(System.Convert.ToUInt32(4190024921));
            builder.SetGenesis("0100000000000000000000000000000000000000000000000000000000000000000000003ba3edfd7a7b12b27ac72c3e67768f617fc81bc3888a51323a9fb8aa4b1e5e4adae5494dffff7f20020000000101000000010000000000000000000000000000000000000000000000000000000000000000ffffffff4d04ffff001d0104455468652054696d65732030332f4a616e2f32303039204368616e63656c6c6f72206f6e206272696e6b206f66207365636f6e64206261696c6f757420666f722062616e6b73ffffffff0100f2052a01000000434104678afdb0fe5548271967f1a67130b7105cd6a828e03909a67962e0ea1f61deb649f6bc3f4cef38c4f35504e51ec112de5c384df7ba0b8d578a4c702b6bf11d5fac00000000");
            return builder;
        }
    }

    public class LuckycoinTransaction : Transaction
    {

        public LuckycoinTransaction(ConsensusFactory consensusFactory)
        {
            _Factory = consensusFactory;
        }

        ConsensusFactory _Factory;
        public override ConsensusFactory GetConsensusFactory()
        {
            return _Factory;
        }


        public override uint256 GetSignatureHash(Script scriptCode, int nIn, SigHash nHashType, TxOut spentOutput, HashVersion sigversion, PrecomputedTransactionData precomputedTransactionData)
        {
            //this is a copy paste from orignal GetSignatureHash method
            //we only added stream.ReadWrite(new uint256("0x0000000000000000000000000000004c55434b59434f494e5f5245564956414c"));


            //return base.GetSignatureHash(scriptCode, nIn, nHashType, spentOutput, sigversion, precomputedTransactionData);

            if (sigversion == HashVersion.WitnessV0)
            {
                if (spentOutput?.Value == null || spentOutput.Value == new Money(-1L))
                    throw new ArgumentException("The output being signed with the amount must be provided", nameof(spentOutput));
                uint256 hashPrevouts = uint256.Zero;
                uint256 hashSequence = uint256.Zero;
                uint256 hashOutputs = uint256.Zero;

                if ((nHashType & SigHash.AnyoneCanPay) == 0)
                    hashPrevouts = precomputedTransactionData == null ? GetHashPrevoutsImp(HashVersion.WitnessV0) : precomputedTransactionData.HashPrevouts;

                if ((nHashType & SigHash.AnyoneCanPay) == 0 && (System.Convert.ToInt64(nHashType) & 0x1F) != System.Convert.ToInt64(SigHash.Single) && (System.Convert.ToInt64(nHashType) & 0x1F) != System.Convert.ToInt64(SigHash.None))
                    hashSequence = precomputedTransactionData == null ? GetHashSequenceImp(HashVersion.WitnessV0) : precomputedTransactionData.HashSequence;

                if ((System.Convert.ToInt64(nHashType) & 0x1F) != System.Convert.ToInt64(SigHash.Single) && (System.Convert.ToInt64(nHashType) & 0x1F) != System.Convert.ToInt64(SigHash.None))
                    hashOutputs = precomputedTransactionData == null ? GetHashOutputsImp(HashVersion.WitnessV0) : precomputedTransactionData.HashOutputs;
                else if ((System.Convert.ToInt64(nHashType) & 0x1F) == System.Convert.ToInt64(SigHash.Single) && nIn < this.Outputs.Count)
                {
                    BitcoinStream ss = CreateHashWriter(sigversion);
                    ss.ReadWrite(this.Outputs[nIn]);
                    hashOutputs = GetHash(ss);
                }

                BitcoinStream sss = CreateHashWriter(sigversion);
                sss.ReadWrite(new uint256("0x0000000000000000000000000000004c55434b59434f494e5f5245564956414c"));
                // Version
                sss.ReadWrite(this.Version);
                // Input prevouts/nSequence (none/all, depending on flags)
                sss.ReadWrite(hashPrevouts);
                sss.ReadWrite(hashSequence);
                // The input being signed (replacing the scriptSig with scriptCode + amount)
                // The prevout may already be contained in hashPrevout, and the nSequence
                // may already be contain in hashSequence.
                sss.ReadWrite(Inputs[nIn].PrevOut);
                sss.ReadWrite(scriptCode);
                sss.ReadWrite(spentOutput.Value.Satoshi);
                sss.ReadWrite((uint)Inputs[nIn].Sequence);
                // Outputs (none/one/all, depending on flags)
                sss.ReadWrite(hashOutputs);
                // Locktime
                sss.ReadWriteStruct(LockTime);
                // Sighash type
                sss.ReadWrite((uint)nHashType);

                return GetHash(sss);
            }

            if (sigversion != HashVersion.Original)
                throw new ArgumentException("Expected sigversion Original or WitnessV0. Do you mean GetSignatureHashTaproot?", nameof(sigversion));

            bool fAnyoneCanPay = (nHashType & SigHash.AnyoneCanPay) != 0;
            bool fHashSingle = ((byte)nHashType & 0x1f) == (byte)SigHash.Single;
            bool fHashNone = ((byte)nHashType & 0x1f) == (byte)SigHash.None;

            if (nIn >= Inputs.Count)
            {
                return uint256.One;
            }
            if (fHashSingle)
            {
                if (nIn >= Outputs.Count)
                {
                    return uint256.One;
                }
            }

            var stream = CreateHashWriter(sigversion);
            stream.ReadWrite(new uint256("0x0000000000000000000000000000004c55434b59434f494e5f5245564956414c"));
            stream.ReadWrite(Version);
            uint nInputs = (uint)(fAnyoneCanPay ? 1 : Inputs.Count);
            stream.ReadWriteAsVarInt(ref nInputs);
            for (int nInput = 0; nInput < nInputs; nInput++)
            {
                if (fAnyoneCanPay)
                    nInput = nIn;
                stream.ReadWrite(Inputs[nInput].PrevOut);
                if (nInput != nIn)
                {
                    stream.ReadWrite(Script.Empty);
                }
                else
                {
                    WriteScriptCode(stream, scriptCode);
                }

                if (nInput != nIn && (fHashSingle || fHashNone))
                    stream.ReadWrite((uint)0);
                else
                    stream.ReadWrite((uint)Inputs[nInput].Sequence);
            }

            uint nOutputs = (uint)(fHashNone ? 0 : (fHashSingle ? nIn + 1 : Outputs.Count));
            stream.ReadWriteAsVarInt(ref nOutputs);
            for (int nOutput = 0; nOutput < nOutputs; nOutput++)
            {
                if (fHashSingle && nOutput != nIn)
                {
                    this.Outputs.CreateNewTxOut().ReadWrite(stream);
                }
                else
                {
                    Outputs[nOutput].ReadWrite(stream);
                }
            }

            stream.ReadWriteStruct(LockTime);
            stream.ReadWrite((uint)nHashType);
            return GetHash(stream);


            throw new Exception($"Unknown sigversion {sigversion}");
        }

        //we call methods via reflection, because they are internal
        private static void WriteScriptCode(BitcoinStream stream, Script scriptCode)
        {
            var t = typeof(Transaction);
            var mi = t.GetMethod("WriteScriptCode", BindingFlags.Static | BindingFlags.NonPublic);
            mi.Invoke(null, new object[] { stream, scriptCode });
        }

        private uint256 GetHashPrevoutsImp(HashVersion hashVersion)
        {
            var t = this.GetType();
            var mi = t.GetMethod("GetHashPrevouts", BindingFlags.Instance | BindingFlags.NonPublic);
            return (uint256)mi.Invoke(this, new object[] { hashVersion });
        }

        private uint256 GetHashSequenceImp(HashVersion hashVersion)
        {
            var t = this.GetType();
            var mi = t.GetMethod("GetHashSequence", BindingFlags.Instance | BindingFlags.NonPublic);
            return (uint256)mi.Invoke(this, new object[] { hashVersion });
        }

        private uint256 GetHashOutputsImp(HashVersion hashVersion)
        {
            var t = this.GetType();
            var mi = t.GetMethod("GetHashOutputs", BindingFlags.Instance | BindingFlags.NonPublic);
            return (uint256)mi.Invoke(this, new object[] { hashVersion });
        }

        private static uint256 GetHash(BitcoinStream stream)
        {
            var preimage = ((HashStream)stream.Inner).GetHash();
            stream.Inner.Dispose();
            return preimage;
        }
    }
}