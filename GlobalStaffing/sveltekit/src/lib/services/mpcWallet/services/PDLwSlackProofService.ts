import { BigInteger } from './bigInt';
import { HashTools } from './hashTools';
import { ec as EC } from 'elliptic';
import BN from 'bn.js';
const { keccak256 } = require('js-sha3');
import * as bigintConversion from 'bigint-conversion';
import { BNtoBigInt, uint8ArrayToBigint } from '$lib/services/utilities/converter';
import {PaillierParameters} from './paillierParameters';
import { ECtoBigInt, ECtoHex } from './misc';

const BI = new BigInteger();
const PaillierParams = new PaillierParameters();
const HT = new HashTools();


export class PDLwSlackProofService {
	baseCurve = new EC('secp256k1');

	prove = async (witness:MpcWallet.Model.PDLwSlackWitness, statement: MpcWallet.Model.PDLwSlackStatement) => {
		const q3 = this.baseCurve.curve.n.pow(new BN(3));
		const nTildeBN = new BN(statement.N_tilde);
		const q_N_tilde = this.baseCurve.curve.n.mul(nTildeBN);
		const q3_N_tilde = q3.mul(nTildeBN);
		
		// TODO: UNCOMMENT
		// const alpha = 1141572739591160812727752770829039334746092738530238344974276695788368956115168927087545486682663497262986899168437990766798332081888483469603967622112878256323826670921065502744933800948070387354842400099770338399440776768815238577n //BI.genRandomBits(1n, BNtoBigInt(q3));
		const alpha = BI.genRandomBits(1n, BNtoBigInt(q3));
		const pp = await PaillierParams.fromXml(statement.ek);
		const ppN = new BN(bigintConversion.bufToBigint(pp.N));
		const ppNN = ppN.mul(ppN);
		
		//TODO: UNCOMMENT
		// const beta = 16532487673727379496475184225531931243266847094366230460692249798823951051511533923972480983639549057270445701812477121935628777053726115808330325638568602711446541407605895931765687026573949232046126913270547018420275526868875997793303887856185544298452122201936880755403648316953655119270073898709917011231107250224681970703696997864388575718560312601855940811632243474515464599295836344924892434000097946098950234246371284359405809450174740064213310064068703335971523663388978794129092437759289179876963348518968301701374260727795343761439359787702422315845677095104297269723470842780465330890748605205100288084995n // BI.genRandomBits(1n, BNtoBigInt(ppN.sub(new BN(1))));// TEST OK
		const beta = BI.genRandomBits(1n, BNtoBigInt(ppN.sub(new BN(1))));// TEST OK
		// const rho = 2346579077721088551266782104482432456289035592151071163980433073979714150679524301885781924688419365152997202897924926681580855733877439803959073657616013501181739342449129467819884674219809159924023799926064621045373099397614745445296799066083617099561568448898029898239946241152281096139144699091906878450924461384152310624495793233943668818870612099796991219946335051740974879527378837756027501228537400202329500486734765306707977279657569897666994122945081595542289479501057729675103544857661720772644434628567082488544379865280268797288505024381900328121815538254067872211003566277427381129147977119619588661584984476017969528799065027173970392622195453159546478617704313511906471847995965n //BI.genRandomBits(1n, BNtoBigInt(q_N_tilde));
		const rho = BI.genRandomBits(1n, BNtoBigInt(q_N_tilde));
		// const gamma = 10309954322510794923168184758124968169586847692932207692243380486198706838962299713216274693031378422048772477120019407980197198265103156966396724921825805935451597196669121698810565959183919504879571413932966733226158732063518552981358712824916928213782764305879565538187700867154173340658729799204179918931092501169714736604670166972109714689300455522421450328834780844408851500948985752265020215516381324957634007987380127704188753857222012457915536025535093163253931358236351711047798060583444819389805751145896902179550770653844168082517896643384443266008388878459750807766617311330394660561559561246667068001085932084971502400159913863721578669756372945887760557379355406365558787082259113346632307273710452506942254557815947702537391776972916336105881809713999691661293397591297646837515506125487897648682760684078936229059655818091825506134n // BI.genRandomBits(1n, BNtoBigInt(q3_N_tilde));
		const gamma = BI.genRandomBits(1n, BNtoBigInt(q3_N_tilde));
		

		const z = this.commitment_unknown_order(statement.h1, statement.h2, statement.N_tilde, witness.x, rho);
		const u1 = statement.G.mul(new BN(alpha));
		const u2 = this.commitment_unknown_order(ppN.add(new BN(1)), beta, ppNN, alpha, ppN);
		const u3 = this.commitment_unknown_order(statement.h1, statement.h2, statement.N_tilde, alpha, gamma);
		
		const e = await HT.computeDigestBigInt(ECtoBigInt(statement.G), ECtoBigInt(statement.Q), statement.ciphertext, BNtoBigInt(z), ECtoBigInt(u1), BNtoBigInt(u2), BNtoBigInt(u3) );		
		const eBN = new BN(e);
		const s1 = eBN.mul(new BN(witness.x)).add(new BN(alpha));
		const s2 = this.commitment_unknown_order(witness.r, beta, BNtoBigInt(ppN), e, 1n);
		const s3 = eBN.mul(new BN(rho)).add(new BN(gamma));

		// TEST OK !!!!
		return {
			z: z,
			u1: u1,
			u2: u2,
			u3: u3,
			s1: s1,
			s2: s2,
			s3: s3
		};
	}

	verify = async (proof:MpcWallet.Model.PDLwSlackProof, statement: MpcWallet.Model.PDLwSlackStatement) => {
		const pp = await PaillierParams.fromXml(statement.ek);
		
		const e = await HT.computeDigestBigInt(ECtoBigInt(statement.G), ECtoBigInt(statement.Q), statement.ciphertext, BNtoBigInt(proof.z), ECtoBigInt(proof.u1), BNtoBigInt(proof.u2), BNtoBigInt(proof.u3) );
		const g_s1 = statement.G.mul(proof.s1);
		const e_fe_neg = this.baseCurve.curve.n.sub(new BN(e));
		const y_minus_e = statement.Q.mul(e_fe_neg);
		const u1_test = g_s1.add(y_minus_e);
		const eBN = new BN(e);

		const ppNBN = new BN(bigintConversion.bufToBigint(pp.N));
		const u2_test_tmp = this.commitment_unknown_order(BNtoBigInt(ppNBN.add(new BN(1))), BNtoBigInt(proof.s2), BNtoBigInt(ppNBN.mul(ppNBN)), proof.s1, ppNBN);
		const u2_test = this.commitment_unknown_order(u2_test_tmp, statement.ciphertext, BNtoBigInt(ppNBN.mul(ppNBN)), 1n, BNtoBigInt(eBN.mul(new BN(-1))));
		const u3_test_tmp = this.commitment_unknown_order(statement.h1, statement.h2, statement.N_tilde, proof.s1, proof.s3);
		const u3_test = this.commitment_unknown_order(u3_test_tmp, proof.z, statement.N_tilde, 1n, BNtoBigInt(eBN.mul(new BN(-1))));

		if (!proof.u1.eq(u1_test) && !proof.u2.eq(u2_test) && !proof.u3.eq(u3_test)){
			return false;
		} else {
			return true;
		}
	}


	commitment_unknown_order = (h1:bigint, h2:bigint, N_tilde:bigint, x:bigint, r: bigint) => {
		const h1BN = new BN(h1);
		const xBN = new BN(x);
		const n_tildeBN = new BN(N_tilde);
		const h1_x = modPow(h1BN, xBN, n_tildeBN) //TEST OK !!!
		const rBN = new BN(r);
		const h2BN = new BN(h2);
		let h2_r: BN;
		if (rBN.isNeg()) {
			const h2_inv = h2BN.invm(n_tildeBN);
			h2_r = modPow(h2_inv, new BN(0).sub(rBN), n_tildeBN) //h2_inv.powm(rBN.neg(), n_tildeBN);
		} else {
			h2_r = modPow(h2BN, rBN, n_tildeBN ) //h2BN.powm(rBN, n_tildeBN);
		}

		const com = h1_x.mul(h2_r).mod(n_tildeBN);
		return com; // test ok !!!!
	}
}

export function modPow(base: BN, exp: BN, mod: BN): BN {
    if (mod.isZero()) {
        throw new Error("Modulus must be positive");
    }

    if (mod.eq(new BN(1))) {
        return new BN(0);
    }

    if (exp.isZero()) {
        return new BN(1);
    }

    if (base.isZero()) {
        return new BN(0);
    }

    const negExp = exp.isNeg();
    if (negExp) {
        exp = exp.neg();
    }

    let result = base.mod(mod);

    if (!exp.eq(new BN(1))) {
        result = result.toRed(BN.red(mod)).redPow(exp).fromRed();
    }

    if (negExp) {
        result = result.invm(mod);
    }

    return result;
}