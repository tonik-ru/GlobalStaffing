import * as paillierBigint from 'paillier-bigint';
import { BigInteger } from './bigInt';
import { keyToXmlString, powerModBigInt, calculateModularInverse, ECtoHex, plaintextAdd, processByteBlock } from './misc';
import { NICorrectKeyProofService } from './niCorrectKeyProofService';
import { CompositDLogProofService } from './compositDLogProofService';
import { HashTools } from './hashTools';
import { FeldmanVssService } from './feldmanVssService';
import { DLogProofService } from './dLogProofService';
import {PaillierParameters} from './paillierParameters';
import { ec as EC } from 'elliptic';
import * as bigintConversion from 'bigint-conversion';
import * as bigintSerializer from 'bigint-serialiser'; //https://github.com/michaelficarra/bigint-serialiser
import { get } from 'svelte/store';
import { sharesList, MpcWallet, signVerify2List } from '../services';
import { sleep } from '$lib/services/utilities/general';
import BN from 'bn.js';
import { uint8ArrayToBigint, hexToBN, BNtoBigInt, BNtoHex } from '$lib/services/utilities/converter';
import { modPow } from './PDLwSlackProofService';

const BI = new BigInteger();
const DLog = new DLogProofService();
const HT = new HashTools();
const PaillierParams = new PaillierParameters();

export class PartyIService {
	baseCurve = new EC('secp256k1');

	createKeys = async (index: number): Promise<MpcWallet.Model.Keys> => {
		
		// TODO: UNCOMMENT
		var u = BI.bigIntegerRandom(256);
		// var u = 96262112685273794741845386776640107606941397279126271147921952525246205689068n;
		const ec: EC = new EC('secp256k1');
		const G = ec.g;
		const uBN = new BN(u)
		const pointY = G.mul(uBN);

		// TODO: UNCOMMENT
		// const pk = await PaillierParams.fromXml("<PaillierKeyValue><N>AKVlqSN9Ls3Ywar3mnkvftxm3s9tWQngTVSMt8JNt0Jied7+k3XWFuKPv2u09orkNsuO/J567QEB1oL1U7zS5M5gR8xF+RihBG3/ZGNivh5m2IEca1cA74cKAOEdpUdKpJ1bScm1D9QD+TKRw1lI1G2UDaB6wBqbkj6rRXq7BKrPxF7Z9XGJO9cYL9QLvh/T+LoWOEFY/bBGXX5XdEog7B6s3jJ01wZlAtnbmGT+1lC1Db2E4CMcnz5WMOOyFjG2t13ZcbfM7K5Kmgf4XUA6Cmhadqp7PYmM41Hk1oFgC545bkkjlFxfCusRBXoSsARPnccjszaNrj5ug03gGDbdmec=</N><G>AKVlqSN9Ls3Ywar3mnkvftxm3s9tWQngTVSMt8JNt0Jied7+k3XWFuKPv2u09orkNsuO/J567QEB1oL1U7zS5M5gR8xF+RihBG3/ZGNivh5m2IEca1cA74cKAOEdpUdKpJ1bScm1D9QD+TKRw1lI1G2UDaB6wBqbkj6rRXq7BKrPxF7Z9XGJO9cYL9QLvh/T+LoWOEFY/bBGXX5XdEog7B6s3jJ01wZlAtnbmGT+1lC1Db2E4CMcnz5WMOOyFjG2t13ZcbfM7K5Kmgf4XUA6Cmhadqp7PYmM41Hk1oFgC545bkkjlFxfCusRBXoSsARPnccjszaNrj5ug03gGDbdmeg=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>AKVlqSN9Ls3Ywar3mnkvftxm3s9tWQngTVSMt8JNt0Jied7+k3XWFuKPv2u09orkNsuO/J567QEB1oL1U7zS5M5gR8xF+RihBG3/ZGNivh5m2IEca1cA74cKAOEdpUdKpJ1bScm1D9QD+TKRw1lI1G2UDaB6wBqbkj6rRXq7BKrOIacJHeZD1eBKVfOQgWftOKXz91PL7Lcab97Q0rJwGlJP1KcyeaxUCKfldgOnnNJmS41Ea2jXo8X9Wb8pVUUdsUWXb3TFCPBPMyqCtx1kYhsdSHTC4Ebiv4WmUyY9LT0vflP9gUkRUBBQY9xDCj98PLpP9dZTmkKBz7TQKvcFWdg=</Lambda><Mu>M095NFHC/hZQ1fo8vpiLQsn4WMFa1HJqSzZ+Fa/6XG7FRN7Sftf6HeHv7tiNqe/EM+bPzujotOaFs6F/zXTMEm4T6la+AFgNHkjslpvHyxiuoe8DMArNbJTMWD46Ygvx2A10MJ5FAD84j54NrGrANCnK3QUZ12l361NAPN6szY1zabkyERq+Vb5QUvKm0FnlUBOGoukFx9s64j3TzyQrZdoM8gE+o4zEyO1so0G++n/CGZhCJStrZyUc44lRlXrTNZipVnzySHBrteqgVpsdrASSOutDCFea2oz9NIGJ4byV+DfEdEaTffpkV9pjkh6r7ZCUmDjo5A6WAhH04h6LsA==</Mu><P>AKrDtlDOpfWqbG08b4fvHLHjAdsgpYFxX21ROaFu0IyxpNFTHl2gDY/9U2i28x1HmeXdanV7JFT1qHCOm/7qqqQ9W0DoDIL1CDnFu8+qaCqjNp6cxF8d/u2xZly7yVUbGPtiTjHWn1eCOaodZe49q11wba1PpBFA2xzNUVdHvcat</P><Q>APf0Goa8n3BMYWykC7TIyg4xIGXM54+HzIBOTQAo4EUauDg4I/+6A2o0ormqZBw2tNxS1f8/IKaCsGaV7MIB7mHa5sFa+2DI8y0XudZ4bX2qBo+Y8/4kqzYa2CafWYlF8PSS1+E8rmNYhveAabeHKAOcZhAQlgK7EZbLvpX4Gnlj</Q></PaillierKeyValue>");
		const pk = await paillierBigint.generateRandomKeys(2048); //new Paillier(2048, 2048);
		const h1h2 = await this.generate_h1_h2_n_tilde();

		const testPositive = BI.gcd(h1h2.h1, h1h2.N_tilde) === BigInt(1);
		// console.log('testPositive', testPositive);
		if (!testPositive) {
			return await this.createKeys(index);
		}
		
		const res: MpcWallet.Model.Keys = {
			u_i: bigintConversion.bigintToHex(u),
			y_i: ECtoHex(pointY),
			dk: keyToXmlString(pk, true), //pk.ToXmlString(true)
			ek: keyToXmlString(pk, false),
			party_index: index,
			N_tilde: bigintConversion.bigintToHex(h1h2.N_tilde),
			h1: bigintConversion.bigintToHex(h1h2.h1),
			h2: bigintConversion.bigintToHex(h1h2.h2),
			xhi: bigintConversion.bigintToHex(h1h2.xhi)
		};
		
		return res;
	};

	generate_h1_h2_n_tilde = async () => {
		// TODO: UNCOMMENT
		const pk = await paillierBigint.generateRandomKeys(2048);
		const N = new BN(pk.privateKey.n);
		const h1 = await BI.genRandomBigIntInRange(BigInt(1), pk.privateKey.lambda);
		
		// // TEST
		// const pk = await PaillierParams.fromXml("<PaillierKeyValue><N>AI64M65dxOl3h7LPKYYv7yw6mAodJqbZGUWgPcBls+fA6I3HcrFV/7lrXcF3hyr/a+4zvaSSIO1aBCjMSaHvMgTtXq4kMSnrPDwo3KmXYdxIcCk5EpycOndFoQb5JDmECXCttjgfYBJVUYyaHlptr3y9/PNETwT9bENZaTRi4555QNQXo94Kaeduf5a4Bo9gacN5UzMlt8pLzU3Dxu1A5339D5NBkErlbDLYOPsuMtH5sq5G/vj94mIH1OCBShWvy5WT5Sx1sXWzD+e8AonYdN1OHVhivNN09zjDILONSxL2z6RPUTHf3X3VnNl0y85qBG7R5NCDraumXmcoLii2ess=</N><G>AI64M65dxOl3h7LPKYYv7yw6mAodJqbZGUWgPcBls+fA6I3HcrFV/7lrXcF3hyr/a+4zvaSSIO1aBCjMSaHvMgTtXq4kMSnrPDwo3KmXYdxIcCk5EpycOndFoQb5JDmECXCttjgfYBJVUYyaHlptr3y9/PNETwT9bENZaTRi4555QNQXo94Kaeduf5a4Bo9gacN5UzMlt8pLzU3Dxu1A5339D5NBkErlbDLYOPsuMtH5sq5G/vj94mIH1OCBShWvy5WT5Sx1sXWzD+e8AonYdN1OHVhivNN09zjDILONSxL2z6RPUTHf3X3VnNl0y85qBG7R5NCDraumXmcoLii2esw=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>AI64M65dxOl3h7LPKYYv7yw6mAodJqbZGUWgPcBls+fA6I3HcrFV/7lrXcF3hyr/a+4zvaSSIO1aBCjMSaHvMgTtXq4kMSnrPDwo3KmXYdxIcCk5EpycOndFoQb5JDmECXCttjgfYBJVUYyaHlptr3y9/PNETwT9bENZaTRi4553tGAvXtmnJPgSny0ok7YMeoUx8lP2X+0ZTFYSWixYuzigwHAtWvVWef9hG2qzfL3O7UqCP/sLShGG2e/4Q1jNzBgSIDMQjxTyFMwDlHkfEDL8oorHYNI7cIvm2oKh4vvVsId5OpNC+IU9VwMFupSsYKtrqPqkWw+070rGusR5/6g=</Lambda><Mu>Khs/OMLpusf5DxGCk9kE4+S+Hy1CxUNcfpYSQU4AvFgSY8l5VCuMlJ0UGm6+boSbIBIoTLPSJbXNw6dDsKO59DB99fWudCfcLg9gFeK7T8IBeqboczWaPlDni++Iv0b9zqGNKvukIsfoXMgAOf36LzJ24As00HTvnvAvS92CeIj4GE8tI3wVg0U5DEnu3AzI69CuVgxNEXTZliMPWfc9SOLER2bAv76kSTk6MLhGkHLrnpQJdDuH+e4NPjxYTUgg3CsUAwTemVbRUSB1+My3RF5FjIwQWeinv/MXJBX+1faUil9GjvN/AXZmLewmkaIRHQzYRoq4q0QaYEvPQP0PoA==</Mu><P>APq8/gFeILe0aj0J94rK0zwzyjogZfbVKy9bCYR+uH+3hVxJioTbjvJuQ1OSCxtkdSYB0HHrklYHeH8o2j+5KE+qkT/5338X3Mfsvugt/ok5KH6j4KfFBprRlv7siOrckopVToWoV09XqaPw4srGAdpDS3vtu5+xkwBvWnAwt9uH</P><Q>AJG26kOmQo068aNfl+gOgLMKfSa+yWEIB1Gcp+hCL6yN1vLZibB5///FM8n+b5qvtZ9h9E0SYEJJCHvHrscDua/S8IT/haNI5DMu+YXiuttxKPwpurQ8MuvbRUdEYn06jpTHh5D2RZWg7qHljEZzu8mAGr/oI7LqXm6tBwMzhJ+d</Q></PaillierKeyValue>");
		// const NARRAY = uint8ArrayToBigint(pk.N);
		// const N = new BN(NARRAY);
		// const h1 = 6443058637253167266494726497946918598353847245542255265243460448638174372715938435563634516332674400895688447406670218453914040740031182903987116461844536020640072365993890770643201658941857989352257891534611540981780360485819285912917638001978395303860071626064809063719158394658345592589660010007595958409664788469639433079084933473739234417225264464202849362001901328538520777854120130188426115269215672855328348979950736858139718071372839052147003104544461463404370787837081337104619888086504953361212072736879866111123478171528616699800473445289234774466313892834200870503208966032118200429483583452362034559505n;
		// // TEST

		const h1BN = new BN(h1);
		const s = new BN(2).pow(new BN(256));
		// TODO: UNCOMMENT
		const xhi = await BI.genRandomBigIntInRange(BigInt(1), BNtoBigInt(s));
		// const xhi = 23481773710920424178035711447076292884084348720262571106632134399434626641481n;
		const xhiBN = new BN(xhi);
		const h1_inv = h1BN.invm(N); //calculateModularInverse(String(h1), String(N));
		const h2 = modPow(h1_inv, xhiBN, N); //powerModBigInt(h1_inv, xhi, N);

		return { h1: BNtoBigInt(h1), h2: BNtoBigInt(h2), N_tilde: BNtoBigInt(N), xhi: xhi }; // TEST OK !!!!!
	};

	phase1_broadcast_phase3_proof_of_correct_key_proof_of_correct_h1h2 = async (keys: MpcWallet.Model.Keys) => {
		const NI = new NICorrectKeyProofService();
		const HT = new HashTools();
		// TODO: UNCOMMENT
		// const blind_factor = 63417891987059251582298155347042468155470499924877238861036348909213598706268n;
		const blind_factor = BI.bigIntegerRandom(256);
		const correct_key_proof = await NI.proof(keys.dk);

		const dlog_statement: MpcWallet.Model.DLogStatement = {
			N: keys.N_tilde,
			g: keys.h1,
			ni: keys.h2
		};

		const CDLPS = new CompositDLogProofService();

		const composite_dlog_proof = await CDLPS.prove(dlog_statement, keys.xhi);
		const isValidProof = await CDLPS.verify(composite_dlog_proof, dlog_statement, 'phase1');
		
		if (!isValidProof) {
			throw new Error('Invalid proof');
		}

		const y_i_bigint = bigintConversion.hexToBigint(keys.y_i)
		const com = HT.createCommitmentWithUserDefinedRandomnessBigInt(y_i_bigint, blind_factor);

		const bcm1: MpcWallet.Model.KeyGenBroadcastMessage1 = {
			e: keys.ek,
			dlog_statement: dlog_statement,
			com: com,
			correct_key_proof: correct_key_proof,
			composite_dlog_proof: composite_dlog_proof
		};

		const decom1: MpcWallet.Model.KeyGenDecommitMessage1 = {
			blind_factor: blind_factor,
			y_i: keys.y_i
		};

		const r: MpcWallet.Model.Phase1Result = { broadcastMessage: bcm1, decommitMessage: decom1 };
		return r; // TEST OK !!!!!!
	};

	phase1_verify_com_phase3_verify_correct_key_verify_dlog_phase2_distribute = async (
		partyKeys: MpcWallet.Model.Keys,
		paramsS: MpcWallet.Model.GenerateKeyParams,
		decom1Vecs: MpcWallet.Model.KeyGenDecommitMessage1[],
		bc1Vecs: MpcWallet.Model.KeyGenBroadcastMessage1[]
	) => {
		let badActorsVec: number[] = [];
		const HT = new HashTools();
		const NI = new NICorrectKeyProofService();
		const CDLPS = new CompositDLogProofService();
		const vssService = new FeldmanVssService();

		if (decom1Vecs.length !== paramsS.shareCount || bc1Vecs.length !== paramsS.shareCount) {
			throw new Error(`Incorrect number of items. Required: ${paramsS.shareCount}`);
		}

		for (let i = 0; i < paramsS.shareCount; i++) {
			const commitmentMatch = (await HT.createCommitmentWithUserDefinedRandomnessHex(decom1Vecs[i].y_i, decom1Vecs[i].blind_factor)) === bc1Vecs[i].com;
			const isCorrectKeyProofValid = await NI.verify(bc1Vecs[i].e, bc1Vecs[i].correct_key_proof);
			const isCompositeDLogProofValid = await CDLPS.verify(bc1Vecs[i].composite_dlog_proof, bc1Vecs[i].dlog_statement);

			const isValidParty = commitmentMatch && isCorrectKeyProofValid && isCompositeDLogProofValid;
			if (!isValidParty) {
				badActorsVec.push(i);
			}
		}

		const vssResult = vssService.share(paramsS.threshold, paramsS.shareCount, partyKeys.u_i);

		const res: MpcWallet.Model.Phase1VerifyResult = {
			vssScheme: vssResult.verifiableSS,
			secretShares: vssResult.secretShares,
			partyIndex: partyKeys.party_index,
			allCorrect: badActorsVec.length == 0,
			badActors: badActorsVec
		};

		return res;
	};

	phase2_verify_vss_construct_keypair_phase3_pok_dlog = async (keyParameters:MpcWallet.Model.GenerateKeyParams, ys:ECPoint[], secretShares: bigint[], vssSchemes:MpcWallet.Model.VerifiableSS[], index:number) => {
		
		if (ys.length !== keyParameters.shareCount || secretShares.length !== keyParameters.shareCount || vssSchemes.length !== keyParameters.shareCount) {
			throw new Error("Invalid number of Ys, SecretShares, or VssSchemes");
		}

		const vssService = new FeldmanVssService();
		const badIndexes: number[] = [];
		
		// let existingSharesList:any[] = get(sharesList)
		// const mergedList:any[] = mergeUniqueItems(existingSharesList, secretShares);
		// sharesList.set(mergedList);
		
		// // THIS IS IMPORTANT TO KEEP IN A WHILE STATE. MULTIPLE ITERATIONS OF SHARE COUNT ARE NOT IN AWAIT STATE AND RUN INDENDENTLY
		// // WAIT FOR THE SHARES TO BE BROADCASTED AND CONTINUE ONCE ALL (shareCount * 3) SHARES ARE AVAILABLE  
		// while (existingSharesList.length < keyParameters.shareCount * 3) {
		// 	await sleep(500);
		// 	existingSharesList = get(sharesList);
		// }

		ys.forEach(async (y, i) => {
			debugger
			const isValid = await vssService.validateShare(vssSchemes[i], secretShares[i], index);
			if (!isValid) {
				badIndexes.push(i);
				debugger
			}
		});

		const ec = new EC('secp256k1');

		const head = ys[0];
		const yEC = ys.slice(1).reduce((acc:any, x) => acc.add(x), head);
		const yECComp = yEC.encodeCompressed();
		const y = bigintConversion.bufToHex(yECComp);
		
		const x_ipre:BN = secretShares.reduce((acc, x) => {const acc_bn = new BN(acc); const x_bn = new BN(x);  return acc_bn.add(x_bn).mod(ec.curve.n)}, new BN(0));
		const x_i:bigint = BigInt(x_ipre.mod(ec.curve.n).toString(10));// TEST OK !!!
		const x_i_hex:string = bigintConversion.bigintToHex(x_i);

		const dlog_proof_ = await DLog.prove(x_i);

		const res: MpcWallet.Model.Phase2VerifyResult = {
			sharedKeys: {y:y, x_i:x_i_hex},
			dLogProof: dlog_proof_,
			allCorrect: badIndexes.length === 0,
			badActors: badIndexes
		};

		return res;
	}

	verify_dlog_proofs = async (keyParameters:MpcWallet.Model.KeyParameters, dLogProofs:MpcWallet.Model.DLogProof[], ys:EC[] ) => {
		const bad_actors_vec: number[] = [];
		if (ys.length !== keyParameters.ShareCount || dLogProofs.length !== keyParameters.ShareCount) {
			throw new Error("Invalid number of Ys or DLogProofs");
		}

		for (let i = 0; i < keyParameters.ShareCount; i++) {
			if (!await DLog.verify(dLogProofs[i])) {
				bad_actors_vec.push(i);
			}
		}

		const r = {
			AllCorrect: bad_actors_vec.length === 0,
			BadActors: bad_actors_vec
		}	
		
		return r;
	}

	verify_proofs_get_alpha = async (messageB: MpcWallet.Model.MessageB, dkStr:string, a:bigint) => {
		
		const xmlToObj = await PaillierParams.fromXml(dkStr);
		const Nbi = uint8ArrayToBigint(xmlToObj.N); 
		const Gbi = uint8ArrayToBigint(xmlToObj.G); 
		const publicKey = new paillierBigint.PublicKey(Nbi, Gbi);
		const aliceShare:BN = processByteBlock(bigintConversion.hexToBigint(messageB.c), uint8ArrayToBigint(xmlToObj.Lambda), publicKey._n2, publicKey.n, uint8ArrayToBigint(xmlToObj.Mu)); // TEST OK
        const g = this.baseCurve.g;
        const alpha:BN = aliceShare.mod(this.baseCurve.curve.n);
        const gAlpha = g.mul(alpha);

		const pkBN = this.baseCurve.keyFromPublic(messageB.BProof.PK, 'hex').getPublic();
		const addBN = this.baseCurve.keyFromPublic(messageB.BetaTagProof.PK, 'hex').getPublic();
		const aBN = new BN(a);
        const baBtag = pkBN.mul(aBN).add(addBN); // TEST OK !!!!!!


        const dlps = new DLogProofService();
		
        const proofsValid = await dlps.verify(messageB.BProof) &&
            await dlps.verify(messageB.BetaTagProof) &&
            baBtag.eq(gAlpha);

        if (!proofsValid) {
			throw new Error('Failed verify_proofs_get_alpha');
        }

		return { Alpha: alpha, Share: aliceShare } satisfies MpcWallet.Model.VerifyAlphaResult;
	}

	createSignKeys = async (privateKeys:MpcWallet.Model.PartyPrivate, vssScheme:MpcWallet.Model.VerifiableSS, index:number, s:number[]): Promise<MpcWallet.Model.SignKeys> => {
		const li = this.map_share_to_new_params(vssScheme.Parameters, index, s);
		const bn = new BN(bigintConversion.hexToBigint(privateKeys.x_i));
        const w_i = li.mul(bn).mod(this.baseCurve.curve.n);
        const g = this.baseCurve.g;
        const g_w_i = g.mul(w_i); 

		// TODO: UNCOMMENT
        // const gamma_i = 44942039345545627878511306924316648900983372540005673587668771126101584422822n //BI.bigIntegerRandom(256); 
        const gamma_i = BI.bigIntegerRandom(256); 
		const gamma_iBN = new BN(gamma_i);
        const g_gamma_i = g.mul(gamma_iBN) // TEST OK !!!! line by line

		// TODO: UNCOMMENT
        // const k_i = 59159587736802710046025682645854212630821802544991329817584262926269173177151n //BI.bigIntegerRandom(256);  // TEST OK !!!
        const k_i = BI.bigIntegerRandom(256);  // TEST OK !!!

        return {
            w_i: BNtoBigInt(w_i),
            g_w_i: g_w_i,
            k_i: k_i,
            gamma_i: gamma_i,
            g_gamma_i: g_gamma_i
        };
	
	}

	map_share_to_new_params(p: MpcWallet.Model.ShamirSecretSharing, index: number, s: number[]): BN {
		const s_len = s.length;
        const points = Array.from({ length: p.ShareCount }, (_, i) => new BN(i + 1));
        const xi = points[index];
		
        let num = new BN(1);
        let denum = new BN(1);
		
		const range = Array.from(Array(s_len).keys());

        num = range.reduce((acc, current, i) => {
            if (s[i] !== index) {
                const r1 = acc.mul(points[s[i]]).mod(this.baseCurve.curve.n);
                return r1;
            }
            return acc;
        }, num);

        denum = range.reduce((acc, current, i) => {
            if (s[i] !== index) {
                const xj_sub_xi = points[s[i]].sub(xi).umod(this.baseCurve.curve.n);
                const r1 = acc.mul(xj_sub_xi).umod(this.baseCurve.curve.n);
                return r1;
            } else {
				return acc;
			}
        }, denum);
		
        const denumInv = denum.invm(this.baseCurve.curve.n);
        const res = num.mul(denumInv).mod(this.baseCurve.curve.n);
        return res; // TEST OK !!!!!!!!!!! LINE BY LINE
    }

	phase1_broadcast = async (keys:MpcWallet.Model.SignKeys) => {
		// TODO: UNCOMMENT
		// const blind_factor = 34513591614978902515199252923774864774091488099712721183214364564308374394535n//BI.bigIntegerRandom(256);
		const blind_factor = BI.bigIntegerRandom(256);
		const g = this.baseCurve.g;
	
		const gBN = new BN(keys.gamma_i);
		const g_gamma_i:EC = g.mul(gBN);
		const com = HT.createCommitmentWithUserDefinedRandomnessEC(g_gamma_i, blind_factor);
		const res:MpcWallet.Model.SignPhase1BroadcastResult = {
			com: {com:com},
			decom: {blindFactor:bigintConversion.bigintToHex(blind_factor), gGammaI:g_gamma_i}
		};
		return res;
	}

	createMessageA = async (a:bigint, str_alice_ek:string) => {
		const publicKey = await PaillierParams.fromXml(str_alice_ek);
        const n = uint8ArrayToBigint(publicKey.N);
        const g = uint8ArrayToBigint(publicKey.G);
		const publicKeyPaillier = new paillierBigint.PublicKey(n,g);
		// TODO: UNCOMMENT
        // const randomness = 2285845371298597820998150529673922935306499787939358055549559217905313614781084108271304495492667577656727715003221123265211774884171700204144731062283883804069054826332076663403044195025865854365206523399240970179708839463534694371499369588593325427380779317985792231075712468279703891868910963620724399906158215061624584104236496567566321224915451858931396632537600529884551585784022111265609960594307173752612934441820670276638823466668202505498893722435981623504849438630067575010880119846073496728377148137081419259441733414285710763887888253595531139140573907919780454014288657944191473360801077302012875684362n //BI.genRandomBits(1n,n);
        const randomness = BI.genRandomBits(1n,n);
    
        const c_a = publicKeyPaillier.encrypt(a, randomness);
		const c_a_hex = bigintConversion.bigintToHex(c_a);

		const res: MpcWallet.Model.MessageAResult = {
            A: { C: c_a_hex },
            Randomness: randomness
        }

        return res; // TEST OK !!! line by line
	}

	createMessageB = async (b:bigint, str_alice_ek:string, c_a:MpcWallet.Model.MessageA) => {
		const aliceEk = await PaillierParams.fromXml(str_alice_ek);
		const Nbi = uint8ArrayToBigint(aliceEk.N); 
		const Gbi = uint8ArrayToBigint(aliceEk.G); 
		const aliceEkPublicKey = new paillierBigint.PublicKey(Nbi, Gbi);

		// TODO: UNCOMMENT
        // const betaTag = 4415478995662817121143838590798865795909226001404657701377921868459485402275738538977004614592632715492739254141591201293599146523658990545256151233197915143614848908857425749087308662219214588764815934522275010533744669812000720303273850003576347756475113841570695463634767202856930286311796154548659289505538810431780454414111987807786904802604780938656459117751190331382833909506917513739085033748415908867822700187104878272944115077450856486296489282929318524461678862323563919440824649828394741847658833694263675088920873301984844932205227401718103051981878655294769865712643156999342500296508720021709869160749n// BI.genRandomBits(1n,Nbi);
        const betaTag = BI.genRandomBits(1n,Nbi);
		const betaTagBN = new BN(betaTag);
        const betaTagFe = betaTagBN.mod(this.baseCurve.curve.n); 
		const betaTagFeBigInt = BNtoBigInt(betaTagFe);
		// TODO: UNCOMMENT
        // const randomness = 3649624102262747270004235832750702862081813727189983879169462736471332609891173159474334100759661222738915175978002368140591556236657148658734212473227637455052187961219112366259388468592230230591451091825179077469395408252822437217046066993412408191931397789542831282627269600580181628185153627097280490044664121953409796724569475317845091963399278171256389296294240853073812748059698387454954416369987138997575413474278841865279020129665468947835767924982642376248233672486840059142894345320879340216673874304303645442541734942075072549636886178489105170091086673727221287622426849962365916831618285977094329153150n//await BI.bigIntegerRandomFromBigInt(Nbi);
        const randomness = await BI.bigIntegerRandomFromBigInt(Nbi);
        const cBetaTag = aliceEkPublicKey.encrypt(betaTag, randomness);

		const cBi = bigintConversion.hexToBigint(c_a.C);
        const bCA = aliceEkPublicKey.multiply(cBi, b);
        const cB = plaintextAdd(bCA, cBetaTag, aliceEkPublicKey._n2);

		const zeroBN = new BN(0);
        const beta = zeroBN.sub(betaTagFe).add(this.baseCurve.curve.n).mod(this.baseCurve.curve.n); // TEST OK
		const betaBigInt = BNtoBigInt(beta)
		const dlps = new DLogProofService();

        // Stub for proof generation and verification
        const dlogProofB = await dlps.prove(b);
        const dlogProofBetaTag = await dlps.prove(BNtoBigInt(betaTagFe));

		const dlogProofBVerify = await dlps.verify(dlogProofB);
		const dlogProofBetaTagVerify = await dlps.verify(dlogProofBetaTag);

        if (!dlogProofBVerify || !dlogProofBetaTagVerify) {
            throw new Error("Invalid proof");
        }
		
		const res:MpcWallet.Model.MessageBResult = {
			MessageB: {
                c: bigintConversion.bigintToHex(cB),
                BProof: dlogProofB,
                BetaTagProof: dlogProofBetaTag
            },
            Beta: bigintConversion.bigintToHex(betaBigInt),
            Randomness: randomness,
            BetaTag: bigintConversion.bigintToHex(betaTagFeBigInt)
		}
        return res;
	}

	phase2_delta_i = (signKeys:MpcWallet.Model.SignKeys, alphas:BN[], betas:string[]): BN => {
		const len = alphas.length;
		if (alphas.length !== betas.length) {
			throw new Error('phase2_delta_i. alphas.length != betas.length');
		}
		
		const kIBN = new BN(signKeys.k_i);
		
		const ki_w_i = kIBN.mul(new BN(signKeys.gamma_i)).mod(this.baseCurve.curve.n);

		const indices = Array.from({ length: len }, (_, i) => i);
		const selected = indices.map(i => {
			const betaBN = hexToBN(betas[i]);
			return alphas[i].add(betaBN).mod(this.baseCurve.curve.n)
		});

		const res = selected.reduce((acc, x) => acc.add(x).mod(this.baseCurve.curve.n), ki_w_i);
		return res;
	}

	phase2_sigma_i = (signKeys:MpcWallet.Model.SignKeys, mius:BN[], nis:string[]): BN => {
		const len = mius.length;
		if (mius.length !== nis.length) {
			throw new Error('phase2_sigma_i. mius.length != nis.length');
		}
		
		const kIBN = new BN(signKeys.k_i);
		
		const ki_w_i = kIBN.mul(new BN(signKeys.w_i)).mod(this.baseCurve.curve.n);

		const indices = Array.from({ length: len }, (_, i) => i);
		const selected = indices.map(i => {
			const nisBN = hexToBN(nis[i]);
			return mius[i].add(nisBN).mod(this.baseCurve.curve.n)
		});

		const res = selected.reduce((acc, x) => acc.add(x).mod(this.baseCurve.curve.n), ki_w_i);
		return res;
	}
}

function mergeUniqueItems(target, itemsToAdd) {
    const uniqueItems = new Set(target);
    itemsToAdd.forEach(item => uniqueItems.add(item));
    return Array.from(uniqueItems);
}

// function mergeUniqueDProofItems(target:MpcWallet.Model.DLogProof[], itemsToAdd:MpcWallet.Model.DLogProof[]) {
// 	const list:MpcWallet.Model.DLogProof[] = target;
// 	const targetMap = target.map((item) => item.PK[0]);
// 	for (let item of itemsToAdd) {
// 		list.push(item);
// 		if (!targetMap.includes(item.PK[0]) ) {
// 		}
// 	}
// 	return list;
// }