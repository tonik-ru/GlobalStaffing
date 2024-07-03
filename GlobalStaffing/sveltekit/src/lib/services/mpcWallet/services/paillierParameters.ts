
import BN from 'bn.js';
import {base64ToUint8Array, uint8ArrayToBigint} from '$lib/services/utilities/converter';
import { logServer } from '$lib/services/utilities/log';

export class PaillierParameters {
    async fromXml(xml: string): Promise<MpcWallet.Services.PaillierParameters> {
        let obj
        try {
            const xml2js = await import('xml-js');
            const result:any = xml2js.xml2js(xml, {compact:true});
            const keyValue = result.PaillierKeyValue;

            if (!keyValue.N) {
                await logServer("Provided XML does not have a public key value N", "PaillierParameters.fromXml");
                throw new Error("Provided XML does not have a public key value N");
            }
    
            obj = {
                N: base64ToUint8Array(keyValue.N._text),
                G: base64ToUint8Array(keyValue.G._text),
                PlaintextDecPlace: keyValue.PlaintextDecPlace ? parseInt(keyValue.PlaintextDecPlace._text) : 12,
                MaxPlaintextBits: keyValue.MaxPlaintextBits ? parseInt(keyValue.MaxPlaintextBits._text) : 128,
                Lambda: keyValue.Lambda ? base64ToUint8Array(keyValue.Lambda._text) : new Uint8Array(new BN(0).toArray()),
                Mu: keyValue.Mu ? base64ToUint8Array(keyValue.Mu._text) : new Uint8Array(new BN(0).toArray()),
                P: keyValue.P ? base64ToUint8Array(keyValue.P._text) : new Uint8Array(new BN(0).toArray()),
                Q: keyValue.Q ? base64ToUint8Array(keyValue.Q._text) : new Uint8Array(new BN(0).toArray()),
            }
    
            const fullfill = PaillierKeyStruct(obj.MaxPlaintextBits, obj.PlaintextDecPlace, new BN(uint8ArrayToBigint(obj.P)), new BN(uint8ArrayToBigint(obj.Q)),new BN(uint8ArrayToBigint(obj.N)));
        } catch (error) {
            await logServer("Error parsing XML: " + error, "PaillierParameters.fromXml");
            throw new Error("Error parsing XML: " + error);
        }
       
        return obj;
    }
}

const PaillierKeyStruct = (maxptbits:number, ptdecplaces:number, p:BN, q: BN, N: BN) => {
    const g = N.add(new BN(1));
    const bigInteger = p.sub(new BN(1)).mul(q.sub(new BN(1)));
    if(new BN(0).eq(N)) {
        N = p.mul(q);
    }
    const mu = bigInteger.invm(N);
    return {N,g,bigInteger,mu,maxptbits,ptdecplaces,p,q};
}