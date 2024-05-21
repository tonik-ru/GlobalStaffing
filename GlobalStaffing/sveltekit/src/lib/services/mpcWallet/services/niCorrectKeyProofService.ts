import * as paillierBigint from 'paillier-bigint';
import { BigInteger } from './bigInt';
import { ec as EC } from 'elliptic';
import { powerModBigInt } from './misc';
import * as bigintConversion from 'bigint-conversion';
import * as bigintSerializer from 'bigint-serialiser';
import { HashTools } from './hashTools';
import { PaillierParameters } from './paillierParameters';
import BN from 'bn.js';
import { BNtoBigInt, uint8ArrayToBigint } from '$lib/services/utilities/converter';

const PaillierParams = new PaillierParameters();

export class NICorrectKeyProofService {
	static readonly SALT_STRING: Uint8Array = new Uint8Array([75, 90, 101, 110]);
	static readonly P: string =
		'44871651744009136248115543081640547413785854417842050160655833875792914833852769205831424979368719986889519256934239452438251108738670217298542180982547421007901019408155961940142468907900676141149633188172029947498666222471142795699128314649438784106402197023949268047384343715946006767671319388463922366703585708460135453240679421061304864609915827908896062350138633849514905858373339528086006145373712431756746905467935232935398951226852071323775412278763371089401544920873813490290672436809231516731065356763193493525160238868779310055137922174496115680527519932793977258424479253973670103634070028863591207614649216492780891961054287421831028229266989697058385612003557825398202548657910983931484180193293615175594925895929359108723671212631368891689462486968022029482413912928883488902454913524492340322599922718890878760895105937402913873414377276608236656947832307175090505396675623505955607363683869194683635689701238311577953994900734498406703176954324494694474545570839360607926610248093452739817614097197031607820417729009847465138388398887861935127785385309564525648905444610640901769290645369888935446477559073843982605496992468605588284307311971153579731703863970674466666844817336319390617551354845025116350295041840093627836067370100384861820888752358520276041000456608056339377573485917445104757987800101659688183150320442308091835974182809184299472568260682774683272697993855730500061223160274918361373258473553412704497335663924406111413972911417644029226449602417135116011968946232623154008710271296183350215563946003547561056456285939676838623311370087238225630994506113422922846572616538637723054222166159389475617214681282874373185283568512603887750846072033376432252677883915884203823739988948315257311383912016966925295975180180438969999175030785077627458887411146486902613291202008193902979800279637509789564807502239686755727063367075758492823731724669702442450502667810890608807091448688985203084972035197770874223259420649055450382725355162738490355628688943706634905982449810389530661328557381850782677221561924983234877936783136471890539395124220965982831778882400224156689487137227198030461624542872774217771594215907203725682315714199249588874271661233929713660269883273404764648327455796699366900022345171030564747210542398285078804310752063852249740561571105640741618793118627170070315410588646442647771802031066589341358879304845579387079972404386434238273904239604603511925708377008467129590636257287965232576327580009018475271364237665836186806027331208426256451429549641988386585949300254487647395222785274120561299318070944530096970076560461229486504018773252771360855091191876004370694539453020462096690084476681253865429278552786361828508910022714749051734108364178374765700925133405508684883070';
	static readonly M2: number = 11;
	static readonly DIGEST_SIZE: number = 256;
	HT = new HashTools(); // Instance of HashTools
	BI = new BigInteger(); // Instance of BigInteger

	proof = async (dkStr: string, saltStr: Uint8Array = NICorrectKeyProofService.SALT_STRING): Promise<NICorrectKeyProof> => {
		const xmlToObj = await PaillierParams.fromXml(dkStr);
		const dk_n = bigintConversion.bufToBigint(xmlToObj.N);
		const dk_nBN = new BN(dk_n)
		const key_length = dk_nBN.bitLength();

		const salt_bn = await this.HT.computeDigestBigInt(bigintConversion.bufToBigint(saltStr)); // TEST OK !!!

		const rho_vec = Array.from({ length: NICorrectKeyProofService.M2 }, async (a, i) => {
			const seed_bn = await this.HT.computeDigestBigInt(dk_n, salt_bn, BigInt(i));
			const l = await this.mask_generation(key_length, seed_bn);
			const r = l.mod(dk_nBN)
			return BNtoBigInt(r);
		});
		
		const return_rho_vec = await Promise.all(rho_vec);
		const publicKey: paillierBigint.PublicKey = new paillierBigint.PublicKey(uint8ArrayToBigint(xmlToObj.N),uint8ArrayToBigint(xmlToObj.G))
		const privateKey: paillierBigint.PrivateKey = new paillierBigint.PrivateKey(uint8ArrayToBigint(xmlToObj.Lambda), uint8ArrayToBigint(xmlToObj.Mu), publicKey,uint8ArrayToBigint(xmlToObj.P), uint8ArrayToBigint(xmlToObj.Q));

		const sigma_vec = return_rho_vec.map((x) => {
			// return privateKey.decrypt(x);
			return extractNthRoot(new BN(x), new BN(privateKey.n), new BN(privateKey._p), new BN(privateKey._q));
		});
		
		return { sigma_vec }; // TEST OK !!!!!
	};

	verify = async (ekStr: string, proof: NICorrectKeyProof, saltStr: Uint8Array = NICorrectKeyProofService.SALT_STRING): Promise<boolean> => {
		// const { publicKey } = await paillierBigint.generateRandomKeys(2048);
		const xmlToObj = await PaillierParams.fromXml(ekStr);
		const publicKey: paillierBigint.PublicKey = new paillierBigint.PublicKey(uint8ArrayToBigint(xmlToObj.N),uint8ArrayToBigint(xmlToObj.G))
		const privateKey: paillierBigint.PrivateKey = new paillierBigint.PrivateKey(uint8ArrayToBigint(xmlToObj.Lambda), uint8ArrayToBigint(xmlToObj.Mu), publicKey,uint8ArrayToBigint(xmlToObj.P), uint8ArrayToBigint(xmlToObj.Q));

		const ek_n = new BN(publicKey.n); 
		const key_length = ek_n.bitLength();

		const salt_bn = await this.HT.computeDigestBigInt(uint8ArrayToBigint(saltStr));

		const rho_vec = Array.from({ length: NICorrectKeyProofService.M2 }, async (a, i) => {
			const seed_bn = await this.HT.computeDigestBigInt(ek_n, salt_bn, BigInt(i));
			const base = await this.mask_generation(key_length, seed_bn);
			return base.mod(ek_n);
		});
		const rho_vec_r = await Promise.all(rho_vec);

		const alpha_primorial = BigInt(NICorrectKeyProofService.P);
		const ap_string = String(alpha_primorial);
		const ek_n_string = String(ek_n);

 	const gcd_test = this.BI.gcd(alpha_primorial, BNtoBigInt(ek_n));

		const derived_rho_vec = proof.sigma_vec.map((sigma, i) => powerModBigInt(sigma, ek_n, ek_n));

		const resolved_rho_vec = await Promise.all(rho_vec_r);

		const isValid =
			gcd_test === BigInt(1) &&
			!resolved_rho_vec.some((rho, i) => {
				rho !== derived_rho_vec[i];
			});
		return isValid;  // TEST OK !!!!
	}; 

	private mask_generation = async (out_length: number, seed: bigint): BN => {
		const msklen = out_length / NICorrectKeyProofService.DIGEST_SIZE + 1;
		let acc: bigint = BigInt(0);

		const rangeArray = Array.from({ length: msklen }, (_, j) => j);	
		const msklen_hash_vec = rangeArray.map(async (j) => await this.HT.computeDigestBigInt(seed, BigInt(j)));
		const msklen_hash_vec_r = await Promise.all(msklen_hash_vec);

		const map = msklen_hash_vec_r.map((x, i) => ({ First: x, Second: rangeArray[i] }));
		const r: BN = map.reduce((acc, x) => new BN(acc).add(new BN(x.First)).shln(x.Second * NICorrectKeyProofService.DIGEST_SIZE), BigInt(0));
		return r; // TEST OK !!!!!
	};
}

interface NICorrectKeyProof {
	sigma_vec: bigint[];
}


function extractNthRoot(z: BN, n: BN, p: BN, q: BN): BN {
    const m1inv = p.invm(q);
    const bigInteger = q.sub(new BN(1));
    const bigInteger2 = p.sub(new BN(1));
    const m = bigInteger2.mul(bigInteger);
    const x = n.invm(m);

    const [item, item2] = crtDecompose(x, bigInteger2, bigInteger);
    const [item3, item4] = crtDecompose(z, p, q);

    const pRed = BN.red(p);
    const qRed = BN.red(q);

    const x2 = item3.toRed(pRed).redPow(item).fromRed();
    const x3 = item4.toRed(qRed).redPow(item2).fromRed();

    return crtRecombine(x2, x3, p, q, m1inv);
}

function crtDecompose(x: BN, m1: BN, m2: BN): [BN, BN] {
    return [x.mod(m1), x.mod(m2)];
}

function crtRecombine(x1: BN, x2: BN, m1: BN, m2: BN, m1inv: BN): bigint {
    let bigInteger = x2.sub(x1).mod(m2);
    if (bigInteger.isNeg()) {
        bigInteger = bigInteger.add(m2);
    }
    const bigInteger2 = bigInteger.mul(m1inv).mod(m2);
    let result = x1.add(bigInteger2.mul(m1));
    if (result.isNeg()) {
        result = result.add(m1.mul(m2));
    }
    return BNtoBigInt(result);
}