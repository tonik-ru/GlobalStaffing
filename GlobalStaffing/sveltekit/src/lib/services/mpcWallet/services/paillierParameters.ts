
import BN from 'bn.js';
// import * as xmljs from 'xml-js';
import * as bigintConversion from 'bigint-conversion';
import {base64ToUint8Array, bigintToUint8Array, uint8ArrayToBigint} from '$lib/services/utilities/converter';

export class PaillierParameters {
    async fromXml(xml: string): Promise<MpcWallet.Services.PaillierParameters> {
        const xml2js = await import('xml-js');
        // const parser = new xml2js.Parser();
        // const result: any = await parser.parseStringPromise(xml);
        const result:any = xml2js.xml2js(xml, {compact:true});
        const keyValue = result.PaillierKeyValue;
       

        if (!keyValue.N) {
            throw new Error("Provided XML does not have a public key value N");
        }

        return {
            N: base64ToUint8Array(keyValue.N._text),
            G: base64ToUint8Array(keyValue.G._text),
            PlaintextDecPlace: keyValue.PlaintextDecPlace ? parseInt(keyValue.PlaintextDecPlace._text) : 12,
            MaxPlaintextBits: keyValue.MaxPlaintextBits ? parseInt(keyValue.MaxPlaintextBits._text) : 128,
            Lambda: keyValue.Lambda ? base64ToUint8Array(keyValue.Lambda._text) : undefined,
            Mu: keyValue.Mu ? base64ToUint8Array(keyValue.Mu._text) : undefined,
            P: keyValue.P ? base64ToUint8Array(keyValue.P._text) : undefined,
            Q: keyValue.Q ? base64ToUint8Array(keyValue.Q._text) : undefined,
        };
    }

    // async toXml(params: MpcWallet.Services.PaillierParameters, includePrivateParameters: boolean): Promise<string> {
    //     // const xml2js = await import('xml2js');
    //     // const builder = new xml2js.Builder();
    //     const obj = {
    //         PaillierKeyValue: {
    //             N: [bigintConversion.bigintToBase64(params.N)],
    //             G: [bigintConversion.bigintToBase64(params.G)],
    //             PlaintextDecPlace: [params.PlaintextDecPlace.toString()],
    //             MaxPlaintextBits: [params.MaxPlaintextBits.toString()],
    //             ...(includePrivateParameters && {
    //                 Lambda: [bigintConversion.bigintToBase64(params.Lambda!)],
    //                 Mu: [bigintConversion.bigintToBase64(params.Mu!)],
    //                 P: [bigintConversion.bigintToBase64(params.P!)],
    //                 Q: [bigintConversion.bigintToBase64(params.Q!)],
    //             })
    //         }
    //     };
    //     // return builder.buildObject(obj);
    // }
}

