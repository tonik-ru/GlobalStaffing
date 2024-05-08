using Org.BouncyCastle.Asn1.Sec;
using Org.BouncyCastle.Asn1.X9;
using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Math.EC;
using Org.BouncyCastle.Security;
using System;
using Tron.Net.Common;

namespace Tron.Net.Crypto
{
    public class ECKey
    {
        private const string CurveName = "secp256k1";

        private static readonly ECDomainParameters Curve;
        private static readonly SecureRandom SecureRandom;
        private static readonly X9ECParameters Params;

        public ECPoint Pub { get; }
        private readonly ECPrivateKeyParameters _privateKey;
        public string PrivateKeyString {  get { return _privateKey.D.ToByteArrayUnsigned().ToHexString(); } }

        static ECKey()
        {

            Params = SecNamedCurves.GetByName(CurveName);
            Curve = new ECDomainParameters(Params.Curve, Params.G, Params.N, Params.H);
            SecureRandom = new SecureRandom();
        }

        public ECKey()
        {
            var parameters = new ECDomainParameters(Params.Curve, Params.G, Params.N, Params.H);
            var generator = new ECKeyPairGenerator();
            generator.Init(new ECKeyGenerationParameters(parameters, SecureRandom));
            var pair = generator.GenerateKeyPair();
            Pub = ((ECPublicKeyParameters)pair.Public).Q;
            _privateKey = (ECPrivateKeyParameters)pair.Private;
        }


        public ECKey(BigInteger privateKey, ECPoint publicPoint)
        {
            _privateKey = new ECPrivateKeyParameters(new BigInteger(privateKey.ToString()), Curve);
            Pub = publicPoint;

        }

        public static ECKey FromPrivate(BigInteger privKey)
        {
            return new ECKey(privKey, Curve.G.Multiply(privKey));
        }

        public static ECKey FromPrivate(byte[] privKeyBytes)
        {
            return FromPrivate(new BigInteger(1, privKeyBytes));
        }

        public static ECKey FromPrivateHexString(string privateKeyStr)
        {
            var bytes = privateKeyStr.FromHexToByteArray();
            return FromPrivate(new BigInteger(1, bytes));
        }

        public string SignHash(string hexData)
        {
            var bytes = Utils.FromHexToByteArray(hexData);
            var signer = new ECDsaSigner(new HMacDsaKCalculator(new Sha256Digest()));
            signer.Init(true, _privateKey);
            var res2 = signer.GenerateSignature(bytes);

            int recid = -1;
            for (int rec = 0; rec < 4; rec++)
            {
                try
                {
                    ECPoint Q = ECDSA_SIG_recover_key_GFp(res2, Utils.FromHexToByteArray(hexData), rec, true);
                    if (Utils.ToHexString(Pub.GetEncoded()).Equals(Utils.ToHexString(Q.GetEncoded())))
                    {
                        recid = rec;
                        break;
                    }
                }
                catch (Exception)
                {
                    continue;
                }
            }
            if (recid < 0) throw new Exception("Did not find proper recid");
            var v = (byte)((27 + recid) % 27);
            var r = $"{PrependToLength(res2[0].ToByteArrayUnsigned(), 32).ToHexString()}{PrependToLength(res2[1].ToByteArrayUnsigned(), 32).ToHexString()}{v:x2}";
            return r;
        }

        public ECPoint ECDSA_SIG_recover_key_GFp(BigInteger[] sig, byte[] hash, int recid, bool check)
        {
            X9ECParameters ecParams = Org.BouncyCastle.Asn1.Sec.SecNamedCurves.GetByName("secp256k1");
            int i = recid / 2;

            BigInteger order = ecParams.N;
            BigInteger field = (ecParams.Curve as FpCurve).Q;
            BigInteger x = order.Multiply(new BigInteger(i.ToString())).Add(sig[0]);
            if (x.CompareTo(field) >= 0) throw new Exception("X too large");

            byte[] compressedPoint = new Byte[x.ToByteArrayUnsigned().Length + 1];
            compressedPoint[0] = (byte)(0x02 + (recid % 2));
            Buffer.BlockCopy(x.ToByteArrayUnsigned(), 0, compressedPoint, 1, compressedPoint.Length - 1);
            ECPoint R = ecParams.Curve.DecodePoint(compressedPoint);

            if (check)
            {
                ECPoint O = R.Multiply(order);
                if (!O.IsInfinity) throw new Exception("Check failed");
            }

            int n = (ecParams.Curve as FpCurve).Q.ToByteArrayUnsigned().Length * 8;
            BigInteger e = new BigInteger(1, hash);
            if (8 * hash.Length > n)
            {
                e = e.ShiftRight(8 - (n & 7));
            }
            e = BigInteger.Zero.Subtract(e).Mod(order);
            BigInteger rr = sig[0].ModInverse(order);
            BigInteger sor = sig[1].Multiply(rr).Mod(order);
            BigInteger eor = e.Multiply(rr).Mod(order);
            ECPoint Q = ecParams.G.Multiply(eor).Add(R.Multiply(sor));

            return Q;
        }

        private byte[] PrependToLength(byte[] data, int length)
        {
            if (data.Length >= length)
                return data;

            var res = new byte[length];
            Array.Copy(data, 0, res, length - data.Length, data.Length);
            return res;
        }
    }
}
