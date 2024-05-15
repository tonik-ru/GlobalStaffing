
import * as xml2js from 'xml2js';
import BN from 'bn.js';
import * as bigintConversion from 'bigint-conversion';

export class PaillierParameters {
    async fromXml(xml: string): Promise<MpcWallet.Services.PaillierParameters> {
        const parser = new xml2js.Parser();
        const result: any = await parser.parseStringPromise(xml);
        const keyValue = result.PaillierKeyValue;

        if (!keyValue.N) {
            throw new Error("Provided XML does not have a public key value N");
        }

        return {
            N: bigintConversion.base64ToBigint(keyValue.N[0]),
            G: bigintConversion.base64ToBigint(keyValue.G[0]),
            PlaintextDecPlace: keyValue.PlaintextDecPlace ? parseInt(keyValue.PlaintextDecPlace[0]) : 12,
            MaxPlaintextBits: keyValue.MaxPlaintextBits ? parseInt(keyValue.MaxPlaintextBits[0]) : 128,
            Lambda: keyValue.Lambda ? bigintConversion.base64ToBigint(keyValue.Lambda[0]) : undefined,
            Mu: keyValue.Mu ? bigintConversion.base64ToBigint(keyValue.Mu[0]) : undefined,
            P: keyValue.P ? bigintConversion.base64ToBigint(keyValue.P[0]) : undefined,
            Q: keyValue.Q ? bigintConversion.base64ToBigint(keyValue.Q[0]) : undefined,
        };
    }

    toXml(params: MpcWallet.Services.PaillierParameters, includePrivateParameters: boolean): string {
        const builder = new xml2js.Builder();
        const obj = {
            PaillierKeyValue: {
                N: [bigintConversion.bigintToBase64(params.N)],
                G: [bigintConversion.bigintToBase64(params.G)],
                PlaintextDecPlace: [params.PlaintextDecPlace.toString()],
                MaxPlaintextBits: [params.MaxPlaintextBits.toString()],
                ...(includePrivateParameters && {
                    Lambda: [bigintConversion.bigintToBase64(params.Lambda!)],
                    Mu: [bigintConversion.bigintToBase64(params.Mu!)],
                    P: [bigintConversion.bigintToBase64(params.P!)],
                    Q: [bigintConversion.bigintToBase64(params.Q!)],
                })
            }
        };
        return builder.buildObject(obj);
    }
}