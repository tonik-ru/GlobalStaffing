import * as paillierBigint from 'paillier-bigint';
import { BigInteger } from './bigInt';
import { keyToXmlString, powerModBigInt, calculateModularInverse, ECtoHex, plaintextAdd } from './misc';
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
import { sharesList, MpcWallet } from '../services';
import { sleep } from '$lib/services/utilities/general';
import BN from 'bn.js';
import { uint8ArrayToBigint, hexToBN, BNtoBigInt } from '$lib/services/utilities/converter';

const BI = new BigInteger();
const DLog = new DLogProofService();
const HT = new HashTools();
const PaillierParams = new PaillierParameters();

export class PartyIService {
	baseCurve = new EC('secp256k1');

	createKeys = async (index: number): Promise<MpcWallet.Model.Keys> => {
		var u = BI.bigIntegerRandom(256); //new BigInteger(256, _secureRandom);
		const ec: EC = new EC('secp256k1');
		const G = ec.g;
		const pointY = G.mul(bigintConversion.bigintToHex(u));

		const normalizedY = bigintConversion.bufToHex(pointY.encodeCompressed());

		const pk = await paillierBigint.generateRandomKeys(2048); //new Paillier(2048, 2048);

		//var pkp = pk.ExportParameters(true);
		const h1h2 = await this.generate_h1_h2_n_tilde();

		const testPositive = BI.gcd(h1h2.h1, h1h2.N_tilde) === BigInt(1);
		// console.log('testPositive', testPositive);
		if (!testPositive) {
			return await this.createKeys(index);
		}

		const res: MpcWallet.Model.Keys = {
			u_i: bigintConversion.bigintToHex(u),
			y_i: normalizedY,
			dk: keyToXmlString(pk, true), //pk.ToXmlString(true)
			ek: keyToXmlString(pk, false),
			party_index: index,
			n_tilde: bigintConversion.bigintToHex(h1h2.N_tilde),
			h1: bigintConversion.bigintToHex(h1h2.h1),
			h2: bigintConversion.bigintToHex(h1h2.h2),
			xhi: bigintConversion.bigintToHex(h1h2.xhi)
		};
		return res;
	};

	generate_h1_h2_n_tilde = async () => {

		const pk = await paillierBigint.generateRandomKeys(2048);
		const bitSizeOfN = pk.publicKey.n.toString(2).length;
		const N = BI.bigIntegerRandom(bitSizeOfN, bigintSerializer.encode(pk.publicKey.n));
		const bitSizeOflambda = pk.privateKey.lambda.toString(2).length;
		const phi = BI.bigIntegerRandom(bitSizeOflambda, bigintSerializer.encode(pk.privateKey.lambda));
		const h1 = await BI.genRandomBigIntInRange(BigInt(1), phi); //BigInteger.One.GenRandomBits(BigInteger.One, phi, _rng);
		const s = BigInt(2) ** BigInt(256); // var s = BigInteger.Two.Pow(256);
		const xhi = await BI.genRandomBigIntInRange(BigInt(1), s); //BigInteger.One.GenRandomBits(BigInteger.One, s, _rng);
		const h1_inv = calculateModularInverse(String(h1), String(N)); //h1.ModInverse(N);
		const h2 = powerModBigInt(h1_inv, xhi, N); //h1_inv.ModPow(xhi, N);

		return { h1: h1, h2: h2, N_tilde: N, xhi: xhi };

		/* REFERENCE OF PALIILIER KEY VALUE WHAT'S PRIVATE AND WHAT'S PUBLIC
         StringBuilder stringBuilder = new StringBuilder();
 stringBuilder.Append("<PaillierKeyValue>");
 stringBuilder.Append("<N>" + Convert.ToBase64String(N) + "</N>");
 stringBuilder.Append("<G>" + Convert.ToBase64String(G) + "</G>");
 stringBuilder.Append("<MaxPlaintextBits>" + MaxPlaintextBits + "</MaxPlaintextBits>");
 stringBuilder.Append("<PlaintextDecPlace>" + PlaintextDecPlace + "</PlaintextDecPlace>");
 if (includePrivateParameters)
 {
     stringBuilder.Append("<Lambda>" + Convert.ToBase64String(Lambda) + "</Lambda>");
     stringBuilder.Append("<Mu>" + Convert.ToBase64String(Mu) + "</Mu>");
     stringBuilder.Append("<P>" + Convert.ToBase64String(P) + "</P>");
     stringBuilder.Append("<Q>" + Convert.ToBase64String(Q) + "</Q>");
 }

 stringBuilder.Append("</PaillierKeyValue>");
 return stringBuilder.ToString(); */
	};

	phase1_broadcast_phase3_proof_of_correct_key_proof_of_correct_h1h2 = async (keys: MpcWallet.Model.Keys) => {
		const NI = new NICorrectKeyProofService();
		const HT = new HashTools();
		const blind_factor = BI.bigIntegerRandom(256);
		const correct_key_proof = await NI.proof(keys.dk);

		const dlog_statement: MpcWallet.Model.DLogStatement = {
			n: keys.n_tilde,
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

		return r;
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
			const commitmentMatch = (await HT.createCommitmentWithUserDefinedRandomness(decom1Vecs[i].y_i, decom1Vecs[i].blind_factor)) === bc1Vecs[i].com;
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
		
		let existingSharesList:any[] = get(sharesList)
		const mergedList:any[] = mergeUniqueItems(existingSharesList, secretShares);
		sharesList.set(mergedList);

		// THIS IS IMPORTANT TO KEEP IN A WHILE STATE. MULTIPLE ITERATIONS OF SHARE COUNT ARE NOT IN AWAIT STATE AND RUN INDENDENTLY
		// WAIT FOR THE SHARES TO BE BROADCASTED AND CONTINUE ONCE ALL (shareCount * 3) SHARES ARE AVAILABLE  
		while (existingSharesList.length < keyParameters.shareCount * 3) {
			await sleep(500);
			existingSharesList = get(sharesList);
		}

		ys.forEach(async (y, i) => {
			const isValid = await vssService.validateShare(vssSchemes[i], secretShares[i], index, existingSharesList);
			if (!isValid) {
				badIndexes.push(i);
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
		// dkStr = "<PaillierKeyValue><N>AICZP1iIIYnoMq+/vL/VZ7DIJ91UVZUJDiYVofrSMzzMd+adAoIGfKEQv4TQB5XWkIk/9YdgDsN6rYEISc/KIo3nVfkG+4rrW07Yi1JEeBvA7vl6tFCIQDcToA9wpb8WGZ3do02m3e69te6ZgXWjmuJAqQpnsFkFBCQHSKjLUVFk9/hfwPtfLcpCKF7mxC9mGR46KpxDuMxcYJFekh1Sexn2XcqJSQno9Alw8YD0cqTbhSCqYl15vZ/WFt54PRmENR+ECMdmo85Q4dQKAC3bksOMrBNmPArm3qWpSyehZGPW6eMCONE1S75d7YvQCJnaX0pzyFPGLEROLRYrVybBpgs=</N><G>AICZP1iIIYnoMq+/vL/VZ7DIJ91UVZUJDiYVofrSMzzMd+adAoIGfKEQv4TQB5XWkIk/9YdgDsN6rYEISc/KIo3nVfkG+4rrW07Yi1JEeBvA7vl6tFCIQDcToA9wpb8WGZ3do02m3e69te6ZgXWjmuJAqQpnsFkFBCQHSKjLUVFk9/hfwPtfLcpCKF7mxC9mGR46KpxDuMxcYJFekh1Sexn2XcqJSQno9Alw8YD0cqTbhSCqYl15vZ/WFt54PRmENR+ECMdmo85Q4dQKAC3bksOMrBNmPArm3qWpSyehZGPW6eMCONE1S75d7YvQCJnaX0pzyFPGLEROLRYrVybBpgw=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>AICZP1iIIYnoMq+/vL/VZ7DIJ91UVZUJDiYVofrSMzzMd+adAoIGfKEQv4TQB5XWkIk/9YdgDsN6rYEISc/KIo3nVfkG+4rrW07Yi1JEeBvA7vl6tFCIQDcToA9wpb8WGZ3do02m3e69te6ZgXWjmuJAqQpnsFkFBCQHSKjLUVFjjRXCKm85CN13T4OF+aGSHZyMbex90VkwUxhGPUgLMzOYMB5jScwXGAVJ+/6qcP6SXJ67QIjL7wsbDyTn0XZAI9tEXXZrB0pcDL3N44beWh9gp2hdtFafD17kD7x4wcyiFJeoKC6hCmE5d1J66a6dD892iVZSMgUKCu0zW6Clw8g=</Lambda><Mu>QceDIfKVveg/kWSzdpclAAbVdHMD5b7LCKVMleVAo7aWBy+8GNLydkbwJOcCDnsjQxFi3QNNUFf5D1SHJxzkg0kFPYPYNtn2T5myrDXwtuv9urhB/YvC7CfJT9Ew7yhYwoW3lwmesyL4wGc8usVmevKzgbdDxiewsxCwH7+sn6iKVkDSSytW3zrWf8jHrAg1LA88XF90oNkljB7lYTDytQzkiGXKBRwqulSxkEdd7gIumZlFLaVKCNtJx0Rp6yH5XjQaimbWPSAP1faLcWEeJjTT1oKkf77L5DQ1Ks3QZ09G6SCAs6Tf19zPhpDvHFqdO1uhnoJ3OnRvKlCKUo4/Aw==</Mu><P>ALUG56qGxJBMnEi2KUqwnjdWS+WM2gl6x/0wsWa8qJa5tSZxmyweyjt6iFIF8tw+0xnHFWHq2hwtiM6LrIBI0QwoTCGK6sW26DPlzuCh1MIKXNIqcnF8mi7A22aqX3WjN7K3jdiYdOrPLRSqz87nj2nnl9w4ndhohnK7Jr+ltL4X</P><Q>ALXbtewFYZSgLpAlN3/dNcQrYdci6934ZBBIZu4YnrEsqQc6itMfB6CJnqN8VyVndg662b/p07JnMjkt4+tacwUb84nGENbNDKEwbTwFKHaZzzKAlhY3raCF6dTAySzz/SKTzDgKH1aN92GOhVADreWTZWLE1iHWva9t0TvgZyQt</Q></PaillierKeyValue>"
		const xmlToObj = await PaillierParams.fromXml(dkStr);
		// //TEST
		// messageB.c = bigintConversion.bigintToHex(165900143708140210061914164210000795162049377485088525793532019476970813903864914084002527912532027409105876128583071408122454937749378835026979934603543064152120235072849970946434683359716846139725130236168860174066085885676548725525904137747979343756251638927501619254931197997274498719458053360115612826013486814765137799773470714162103974718288544595631078918874496678332736261714501002335867887516394419529751255977217027503619948999107781751731068437363916927186720285462410879820943214350858103928276360820949521411034737950598139976392981493626310039212570608948182068562142444387275690573670142546805279106015487732883276459645636942434095819320178252706171250880574365265255441744140314549755177620810905219080223088034620831545026404604264306927985288045211744108016362915520372889419309307966245752196944952717564577417074430091096325707778743993250506164998747438732607417189938919460851007415682972381371565965363997205454903091467793209202906771078802317018172673256336220841056762524894182562386684344082140428453071991413596064750465618477673652692529505216558072218103401630656789570036287008448071236242455965970747441511703457683172910041756144196894689210697499336623486911600042965284355336028137634375489007591n)
		// const byteArray = new Uint8Array([2, 232, 80, 195, 136, 212, 184, 197, 198, 174, 164, 89, 174, 127, 127, 59,113, 192, 116, 188, 47, 4, 28, 20, 221, 69, 198, 242, 224, 30, 66, 211, 47]);
		// messageB.BProof.PK = bigintConversion.bufToHex(byteArray);
		// const byteArray2 = new Uint8Array([3, 100, 79, 146, 131, 71, 148, 220, 127, 220, 95, 106, 85, 199, 75, 21,162, 4, 25, 46, 64, 100, 225, 132, 212, 219, 109, 90, 249, 234, 180, 178, 36]);
		
		// messageB.BetaTagProof.PK = bigintConversion.bufToHex(byteArray2);
		// a = 82849196714039459139796987023000473491167198920479387129440616934356727402206n;
		
		
		const publicKey: paillierBigint.PublicKey = new paillierBigint.PublicKey(uint8ArrayToBigint(xmlToObj.N), uint8ArrayToBigint(xmlToObj.G));
		const paillier = new paillierBigint.PrivateKey(uint8ArrayToBigint(xmlToObj.Lambda), uint8ArrayToBigint(xmlToObj.Mu), publicKey, uint8ArrayToBigint(xmlToObj.Q));
        const aliceShare = new BN(paillier.decrypt(bigintConversion.hexToBigint(messageB.c)));
		
        const g = this.baseCurve.g;
		
        const alpha = aliceShare.mod(this.baseCurve.curve.n);
        const gAlpha = g.mul(alpha);
		
		debugger
		const pkBN = this.baseCurve.keyFromPublic(messageB.BProof.PK, 'hex').getPublic();
		const addBN = this.baseCurve.keyFromPublic(messageB.BetaTagProof.PK, 'hex').getPublic();
		const aBN = new BN(a);
        const baBtag = pkBN.mul(aBN).add(addBN); // TEST OK !!!!!!
		
		// return {baBtag, gAlpha}

        const dlps = new DLogProofService();
		const test = await dlps.verify(messageB.BProof);
		const test2 = await dlps.verify(messageB.BetaTagProof);
		debugger
        const proofsValid = await dlps.verify(messageB.BProof) &&
            await dlps.verify(messageB.BetaTagProof) &&
            baBtag.eq(gAlpha);

        if (!proofsValid) {
			throw new Error('Failed verify_proofs_get_alpha');
        }

		return { Alpha: alpha, Share: aliceShare };
	}

	createSignKeys = async (privateKeys:MpcWallet.Model.PartyPrivate, vssScheme:MpcWallet.Model.VerifiableSS, index:number, s:number[]): Promise<MpcWallet.Model.SignKeys> => {
		const li = this.map_share_to_new_params(vssScheme.Parameters, index, s);
        const w_i = li.mul(new BN(bigintConversion.hexToBigint(privateKeys.x_i))).mod(this.baseCurve.curve.n);
        const g = this.baseCurve.g;
        const g_w_i = g.mul(w_i);

        const gamma_i = BI.bigIntegerRandom(256); 
        const g_gamma_i = g.mul(bigintConversion.bigintToHex(gamma_i))

        const k_i = BI.bigIntegerRandom(256);  // TEST OK !!!

        return {
            w_i: w_i,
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
		
		
        num = s.reduce((acc, current, i) => {
            if (s[i] !== index) {
                const r1 = acc.mul(points[s[i]]).mod(this.baseCurve.curve.n);
                return r1;
            }
            return acc;
        }, num);

        denum = s.reduce((acc, current, i) => {
            if (s[i] !== index) {
                const xj_sub_xi = points[s[i]].sub(xi).mod(this.baseCurve.curve.n);
                const r1 = acc.mul(xj_sub_xi).mod(this.baseCurve.curve.n);
                return r1;
            }
            return acc;
        }, denum);
		
        const denumInv = denum.invm(this.baseCurve.curve.n);
        const res = num.mul(denumInv).mod(this.baseCurve.curve.n);
        return res; // TEST OK !!!
    }

	phase1_broadcast = async (keys:MpcWallet.Model.SignKeys) => {
		const blind_factor = BI.bigIntegerRandom(256);
		const g = this.baseCurve.g;
		const g_gamma_i:EC = g.mul(ECtoHex(keys.g_gamma_i));
		const com = HT.createCommitmentWithUserDefinedRandomnessEC(g_gamma_i, blind_factor);
		const res:MpcWallet.Model.SignPhase1BroadcastResult = {
			com: {com:com},
			decom: {blindFactor:blind_factor, gGammaI:g_gamma_i}
		};
		return res;
	}

	createMessageA = async (a:bigint, str_alice_ek:string) => {
		const publicKey = await PaillierParams.fromXml(str_alice_ek);
        const n = uint8ArrayToBigint(publicKey.N);
        const g = uint8ArrayToBigint(publicKey.G);
		const publicKeyPaillier = new paillierBigint.PublicKey(n,g);
        const randomness = BI.genRandomBits(1n,n);
    
        const c_a = publicKeyPaillier.encrypt(a, randomness);
		const c_a_hex = bigintConversion.bigintToHex(c_a);

		const res: MpcWallet.Model.MessageAResult = {
            A: { C: c_a_hex },
            Randomness: randomness
        }

        return res; // TEST OK !!!
	}

	createMessageB = async (b:bigint, str_alice_ek:string, c_a:MpcWallet.Model.MessageA) => {
		// b = 103955771589631485358788362494845304412039805407543645438269701149090587929848n;
		// str_alice_ek = "<PaillierKeyValue><N>AICZP1iIIYnoMq+/vL/VZ7DIJ91UVZUJDiYVofrSMzzMd+adAoIGfKEQv4TQB5XWkIk/9YdgDsN6rYEISc/KIo3nVfkG+4rrW07Yi1JEeBvA7vl6tFCIQDcToA9wpb8WGZ3do02m3e69te6ZgXWjmuJAqQpnsFkFBCQHSKjLUVFk9/hfwPtfLcpCKF7mxC9mGR46KpxDuMxcYJFekh1Sexn2XcqJSQno9Alw8YD0cqTbhSCqYl15vZ/WFt54PRmENR+ECMdmo85Q4dQKAC3bksOMrBNmPArm3qWpSyehZGPW6eMCONE1S75d7YvQCJnaX0pzyFPGLEROLRYrVybBpgs=</N><G>AICZP1iIIYnoMq+/vL/VZ7DIJ91UVZUJDiYVofrSMzzMd+adAoIGfKEQv4TQB5XWkIk/9YdgDsN6rYEISc/KIo3nVfkG+4rrW07Yi1JEeBvA7vl6tFCIQDcToA9wpb8WGZ3do02m3e69te6ZgXWjmuJAqQpnsFkFBCQHSKjLUVFk9/hfwPtfLcpCKF7mxC9mGR46KpxDuMxcYJFekh1Sexn2XcqJSQno9Alw8YD0cqTbhSCqYl15vZ/WFt54PRmENR+ECMdmo85Q4dQKAC3bksOMrBNmPArm3qWpSyehZGPW6eMCONE1S75d7YvQCJnaX0pzyFPGLEROLRYrVybBpgw=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace></PaillierKeyValue>";
		// c_a.c = bigintConversion.bigintToHex(119815821210495160534592566972702369877159490225873412456292137814708587684879157431154079956524870849702191250213213005555339661147623697384738823527815210011962632153713972460403955478451115208216638554736027375477112664880619834795389984364588056636400733504498486642459671934707764423492122047841193810995430674614858348382089882840163095636112136413475528279433843559087691154657434448289993959348980703302051714991777330983355998526965204511750829646853323533552590253037939553093346382800532686936350145821220320350640903695339430831005850452072855358312930213399940912469384965097399451893343781562475609560447510703978291337945756109904699942618531215187770759130010631417046033620112150399770159549423524612080919154894254539714795174381619127467864286716399169640462942584911887059015527658623620148310502856743450208193370356682517941793274736599021449939875496844990012170471925519739161798448848720164900286353750414869204457706369209489590834990540436987924474695693157605283444657999134009603111285227493377460088121959574887643948245927051914589954854565714978440575755374943389736627936382385538025082237923784430882813341674901240365369108681774135853784031374342366008644457668872186740966382055490852763111746609n);
		
		const aliceEk = await PaillierParams.fromXml(str_alice_ek);
		const Nbi = uint8ArrayToBigint(aliceEk.N); 
		const aliceEkPublicKey = new paillierBigint.PublicKey(Nbi, uint8ArrayToBigint(aliceEk.G));

        const betaTag = BI.genRandomBits(1n,Nbi);
		const betaTagBN = new BN(betaTag);
        const betaTagFe = betaTagBN.mod(this.baseCurve.curve.n); 
        const randomness = await BI.bigIntegerRandomFromBigInt(Nbi);
        const cBetaTag = aliceEkPublicKey.encrypt(betaTag, randomness); 
		const cBi = bigintConversion.hexToBigint(c_a.C);
        const bCA = aliceEkPublicKey.multiply(cBi, b); 
        const cB = plaintextAdd(bCA, cBetaTag, aliceEkPublicKey._n2);

		const zeroBN = new BN(0);
        const beta = zeroBN.sub(betaTagFe).add(this.baseCurve.curve.n).mod(this.baseCurve.curve.n); // TEST OK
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
			messageB: {
                c: bigintConversion.bigintToHex(cB),
                BProof: dlogProofB,
                BetaTagProof: dlogProofBetaTag
            },
            beta: beta,
            randomness: randomness,
            betaTag: betaTagFe
		}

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