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
		const uBN = new BN(u)
		const pointY = G.mul(uBN);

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
		// dkStr = "<PaillierKeyValue><N>AJLVkVDZqmpM6cLKzlvMPyanlDbX43XXHVvXQ7nhj28hXM3jjF94Rbl+Lg5yVDB+FwCKhDz1XQkXObxzwjIGUCHSdbhfr3EwiUJrmcksQ0wfWYL8iKyTQ6Nyp1+JZ3TnC0k2Ki9ds1h5uxl60g+FIaLUsgpekYKRoZ0uj6woUP4+TqN6G6LzQWqraDT1hByiAu/uebLLKoHaGoIbkf22APDIyZwvAbcDXC5DbM7HvQO36iXBCuCMTW7UFOTC+AKQdfVz1fPh3QLDFveT05FX7reAPiSwzycV/qOMkm5i3a0Xgw2FNX5M1atUcwj8cAAq7cKpUMQ1Csuv+YG7DSQr4hs=</N><G>AJLVkVDZqmpM6cLKzlvMPyanlDbX43XXHVvXQ7nhj28hXM3jjF94Rbl+Lg5yVDB+FwCKhDz1XQkXObxzwjIGUCHSdbhfr3EwiUJrmcksQ0wfWYL8iKyTQ6Nyp1+JZ3TnC0k2Ki9ds1h5uxl60g+FIaLUsgpekYKRoZ0uj6woUP4+TqN6G6LzQWqraDT1hByiAu/uebLLKoHaGoIbkf22APDIyZwvAbcDXC5DbM7HvQO36iXBCuCMTW7UFOTC+AKQdfVz1fPh3QLDFveT05FX7reAPiSwzycV/qOMkm5i3a0Xgw2FNX5M1atUcwj8cAAq7cKpUMQ1Csuv+YG7DSQr4hw=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>AJLVkVDZqmpM6cLKzlvMPyanlDbX43XXHVvXQ7nhj28hXM3jjF94Rbl+Lg5yVDB+FwCKhDz1XQkXObxzwjIGUCHSdbhfr3EwiUJrmcksQ0wfWYL8iKyTQ6Nyp1+JZ3TnC0k2Ki9ds1h5uxl60g+FIaLUsgpekYKRoZ0uj6woUP48xiK1IokUy9CN6Sq0vmWQIN6WcYsU1tqhwMzjqZ0FolMeULw2wiWuhSpjTll2e0oQVa66V1U9N6wl6Xr/AOTKPi2nQPyKxo8BesDKlNCbZFkFCOPAr/DvE4Sz+ZYlVSJl5hgqGH2bGt35Rsb2/799OZwS0p0juRoxNeV0LNPz27A=</Lambda><Mu>ItI4J7f/760qOSEYCeZiMqRYq9xQS7dubo/KDTG1xBaufACjRgdxrh+5jIsrfY94BopHyUxu9xkFhXSyQssUxyKxOVbji547I3BGtgAC1w5TPoKCNOcdMQTlReyOqvi3Jk92ve5i/XyoL8AtSHYWMr/WeYS/h42ddcuuwEvVa+B9HFeIqOxsSjUESD7VnK51L6LwYZJlftVPuQO5eWnzNuY6d1EYx6e17C1/LHCcZckRZpRHrjrdQvUGC9ZUQIZHT7OdtOj3Id3wTLIVgXE7RTwOXPUeHjFK8XwcnmnDAcqJNtqb9Q2dORYcIghUcw7qbJO5iYou+bRAS4cevAV+eg==</Mu><P>AOKqrV9cLNS/csu8MKtKc+0EQOuEUttm3ZtDn0eRGHjhtLUBxfPbU5L4R/I30NJRQux4QdzFRPD9yUng8HLsO0P35w63QtcGkKayagWsI1Kad2JgzI1UT9tXxO1VeGsqhzVffk0uWQcJwsatCrArcoYCln2zPtrtngl3W/zF9ooZ</P><Q>AKXWF5m9saDaqrNOEBpsnfUNFxyjY3hAWr5xmKDPl+W79cPeMku2AUQLmCw9gG9oZKf+xNbGCiTE5OGI04QxivPP5YZAFD9tMPWEXzkUmTfEA9LgI5Hh1w/HE6uCxR1gKmeV3M/SWLPDmGWU+sAVOy4kAABz0nbD4Lok6uOKQXxT</Q></PaillierKeyValue>";
		const xmlToObj = await PaillierParams.fromXml(dkStr);
		// //TEST
		// messageB.c = bigintConversion.bigintToHex(275738728196935117253388979387712113286001953124293236584418731706178390648202495603834165230678714317024985061455222316378287006894491913239493538050645276167610895881855502748446667290682568201315006635392514684602430698702990799430852141071834859402679360797637923226951195222632427989387513606985152715965329545931273460913983257080062735054545340525958480222556690404164896506965002923869693548068406771254611214140785987041398661888131738157684512096904809850315802003437001619136237480935733722237594095005879591730633870673071503531657927155691945242363359353693186198949438860239516522322422378805454738622262811377602178214148111430669785764721181304265201432956807670102559851358852740477832985741784681289940793956876760379435966887903263365848219001775490004360870261835151314415986285689107824605520795527189023897408910994580289322376833781134580836877992888332177929303882308795757135381127588712602714262581429165514445660391883635384717180132690549338776344777930232101692394314219359050061282886640964864248629262065069901147985639895005433025121741959532462419513748798823558768244691791536347336112440604901517408967745681733357424388550340911370596859713668361399476589067447429450154730018534635422732241429269n)
		// const byteArray = new Uint8Array([2, 7, 51, 227, 142, 169, 52, 33, 55, 23,237, 157, 113, 229, 28, 196, 254, 47, 183,253, 239, 78, 85, 125, 52, 253, 89, 115,242, 161, 76, 188, 175]);
		// messageB.BProof.PK = bigintConversion.bufToHex(byteArray);
		// const byteArray2 = new Uint8Array([2, 240, 72, 226, 154, 146, 105, 86, 197, 149,233, 130, 74, 74, 58, 205, 83, 160, 149, 160,118, 122, 180, 203, 4, 27, 220, 34, 190, 126,107, 6, 48]);
		
		// messageB.BetaTagProof.PK = bigintConversion.bufToHex(byteArray2);
		// a = 80361037865283136433981542318582403563312774670778256657119485648675806055378n;
		
		
		// const publicKey: paillierBigint.PublicKey = new paillierBigint.PublicKey(uint8ArrayToBigint(xmlToObj.N), uint8ArrayToBigint(xmlToObj.G));
		const Nbi = uint8ArrayToBigint(xmlToObj.N); 
		const Gbi = uint8ArrayToBigint(xmlToObj.G); 
		const publicKey = new paillierBigint.PublicKey(Nbi, Gbi);
		// const paillier = new paillierBigint.PrivateKey(uint8ArrayToBigint(xmlToObj.Lambda), uint8ArrayToBigint(xmlToObj.Mu), publicKey, uint8ArrayToBigint(xmlToObj.Q));
        // const aliceShare = new BN(publicKey.decrypt(bigintConversion.hexToBigint(messageB.c)));
		const aliceShare = processByteBlock(bigintConversion.hexToBigint(messageB.c), uint8ArrayToBigint(xmlToObj.Lambda), publicKey._n2, publicKey.n, uint8ArrayToBigint(xmlToObj.Mu)); // TEST OK
		
        const g = this.baseCurve.g;
		
        const alpha = aliceShare.mod(this.baseCurve.curve.n);
        const gAlpha = g.mul(alpha);
		
		const pkBN = this.baseCurve.keyFromPublic(messageB.BProof.PK, 'hex').getPublic();
		const addBN = this.baseCurve.keyFromPublic(messageB.BetaTagProof.PK, 'hex').getPublic();
		const aBN = new BN(a);
        const baBtag = pkBN.mul(aBN).add(addBN); // TEST OK !!!!!!
		
		console.log(baBtag.eq(gAlpha))
		debugger
		// return {baBtag, gAlpha}

        const dlps = new DLogProofService();
		const test = await dlps.verify(messageB.BProof);
		const test2 = await dlps.verify(messageB.BetaTagProof);
		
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
		const bn = new BN(bigintConversion.hexToBigint(privateKeys.x_i));
        const w_i = li.mul(bn).mod(this.baseCurve.curve.n);
        const g = this.baseCurve.g;
        const g_w_i = g.mul(w_i); 

        const gamma_i = BI.bigIntegerRandom(256); 
		const gamma_iBN = new BN(gamma_i);
        const g_gamma_i = g.mul(gamma_iBN) // TEST OK !!!! line by line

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
		const blind_factor = BI.bigIntegerRandom(256);
		const g = this.baseCurve.g;
	
		const gBN = new BN(keys.gamma_i);
		const g_gamma_i:EC = g.mul(gBN);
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

        return res; // TEST OK !!! line by line
	}

	createMessageB = async (b:bigint, str_alice_ek:string, c_a:MpcWallet.Model.MessageA) => {
		// b = 103955771589631485358788362494845304412039805407543645438269701149090587929848n;
		// str_alice_ek = "<PaillierKeyValue><N>AICZP1iIIYnoMq+/vL/VZ7DIJ91UVZUJDiYVofrSMzzMd+adAoIGfKEQv4TQB5XWkIk/9YdgDsN6rYEISc/KIo3nVfkG+4rrW07Yi1JEeBvA7vl6tFCIQDcToA9wpb8WGZ3do02m3e69te6ZgXWjmuJAqQpnsFkFBCQHSKjLUVFk9/hfwPtfLcpCKF7mxC9mGR46KpxDuMxcYJFekh1Sexn2XcqJSQno9Alw8YD0cqTbhSCqYl15vZ/WFt54PRmENR+ECMdmo85Q4dQKAC3bksOMrBNmPArm3qWpSyehZGPW6eMCONE1S75d7YvQCJnaX0pzyFPGLEROLRYrVybBpgs=</N><G>AICZP1iIIYnoMq+/vL/VZ7DIJ91UVZUJDiYVofrSMzzMd+adAoIGfKEQv4TQB5XWkIk/9YdgDsN6rYEISc/KIo3nVfkG+4rrW07Yi1JEeBvA7vl6tFCIQDcToA9wpb8WGZ3do02m3e69te6ZgXWjmuJAqQpnsFkFBCQHSKjLUVFk9/hfwPtfLcpCKF7mxC9mGR46KpxDuMxcYJFekh1Sexn2XcqJSQno9Alw8YD0cqTbhSCqYl15vZ/WFt54PRmENR+ECMdmo85Q4dQKAC3bksOMrBNmPArm3qWpSyehZGPW6eMCONE1S75d7YvQCJnaX0pzyFPGLEROLRYrVybBpgw=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace></PaillierKeyValue>";
		// c_a.c = bigintConversion.bigintToHex(119815821210495160534592566972702369877159490225873412456292137814708587684879157431154079956524870849702191250213213005555339661147623697384738823527815210011962632153713972460403955478451115208216638554736027375477112664880619834795389984364588056636400733504498486642459671934707764423492122047841193810995430674614858348382089882840163095636112136413475528279433843559087691154657434448289993959348980703302051714991777330983355998526965204511750829646853323533552590253037939553093346382800532686936350145821220320350640903695339430831005850452072855358312930213399940912469384965097399451893343781562475609560447510703978291337945756109904699942618531215187770759130010631417046033620112150399770159549423524612080919154894254539714795174381619127467864286716399169640462942584911887059015527658623620148310502856743450208193370356682517941793274736599021449939875496844990012170471925519739161798448848720164900286353750414869204457706369209489590834990540436987924474695693157605283444657999134009603111285227493377460088121959574887643948245927051914589954854565714978440575755374943389736627936382385538025082237923784430882813341674901240365369108681774135853784031374342366008644457668872186740966382055490852763111746609n);
		
		const aliceEk = await PaillierParams.fromXml(str_alice_ek);
		const Nbi = uint8ArrayToBigint(aliceEk.N); 
		const Gbi = uint8ArrayToBigint(aliceEk.G); 
		const aliceEkPublicKey = new paillierBigint.PublicKey(Nbi, Gbi);

        const betaTag = BI.genRandomBits(1n,Nbi);
		const betaTagBN = new BN(betaTag);
        const betaTagFe = betaTagBN.mod(this.baseCurve.curve.n); 
		const betaTagFeBigInt = BNtoBigInt(betaTagFe);
        const randomness = await BI.bigIntegerRandomFromBigInt(Nbi);
        const cBetaTag = aliceEkPublicKey.encrypt(betaTag, randomness);  // TEST OK

		const cBi = bigintConversion.hexToBigint(c_a.C);
        const bCA = aliceEkPublicKey.multiply(cBi, b);  // TEST OK
        const cB = plaintextAdd(bCA, cBetaTag, aliceEkPublicKey._n2);

		const zeroBN = new BN(0);
        const beta = zeroBN.sub(betaTagFe).add(this.baseCurve.curve.n).mod(this.baseCurve.curve.n); // TEST OK
		const betaBigInt = BNtoBigInt(beta)
		const dlps = new DLogProofService();

        // Stub for proof generation and verification
        const dlogProofB = await dlps.prove(b);
        const dlogProofBetaTag = await dlps.prove(BNtoBigInt(betaTagFe));
		console.log('%csrc\lib\services\mpcWallet\services\partyIService.ts:407 dlogProofB', 'color: #007acc;', dlogProofB);
		console.log('%csrc\lib\services\mpcWallet\services\partyIService.ts:408 dlogProofBetaTag', 'color: #007acc;', dlogProofBetaTag);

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
console.log('%csrc\lib\services\mpcWallet\services\partyIService.ts:427 on messageb create res', 'color: #007acc;', res);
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