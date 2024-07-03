import * as paillierBigint from 'paillier-bigint';
import { BigInteger } from './bigInt';
import { keyToXmlString, ECtoHex, plaintextAdd, processByteBlock } from './misc';
import { NICorrectKeyProofService } from './niCorrectKeyProofService';
import { CompositDLogProofService } from './compositDLogProofService';
import { HashTools } from './hashTools';
import { FeldmanVssService } from './feldmanVssService';
import { DLogProofService } from './dLogProofService';
import {PaillierParameters} from './paillierParameters';
import { ec as EC } from 'elliptic';
import * as bigintConversion from 'bigint-conversion';
import BN from 'bn.js';
import { uint8ArrayToBigint, hexToBN, BNtoBigInt} from '$lib/services/utilities/converter';
import { modPow } from './PDLwSlackProofService';
import { logServer } from '$lib/services/utilities/log';

const BI = new BigInteger();
const DLog = new DLogProofService();
const HT = new HashTools();
const PaillierParams = new PaillierParameters();

export class PartyIService {
	baseCurve = new EC('secp256k1');

	createKeys = async (index: number): Promise<MpcWallet.Model.Keys> => {
		
		// TODO: UNCOMMENT
		var u = BI.bigIntegerRandom(256);

		const ec: EC = new EC('secp256k1');
		const G = ec.g;
		const uBN = new BN(u)
		const pointY = G.mul(uBN);

		// TODO: UNCOMMENT
		const pk = await paillierBigint.generateRandomKeys(2048, true); //new Paillier(2048, 2048);
		// const pk = await Paillier.create(2048);
		// const pk = await PaillierParams.fromXml("<PaillierKeyValue><N>AI64M65dxOl3h7LPKYYv7yw6mAodJqbZGUWgPcBls+fA6I3HcrFV/7lrXcF3hyr/a+4zvaSSIO1aBCjMSaHvMgTtXq4kMSnrPDwo3KmXYdxIcCk5EpycOndFoQb5JDmECXCttjgfYBJVUYyaHlptr3y9/PNETwT9bENZaTRi4555QNQXo94Kaeduf5a4Bo9gacN5UzMlt8pLzU3Dxu1A5339D5NBkErlbDLYOPsuMtH5sq5G/vj94mIH1OCBShWvy5WT5Sx1sXWzD+e8AonYdN1OHVhivNN09zjDILONSxL2z6RPUTHf3X3VnNl0y85qBG7R5NCDraumXmcoLii2ess=</N><G>AI64M65dxOl3h7LPKYYv7yw6mAodJqbZGUWgPcBls+fA6I3HcrFV/7lrXcF3hyr/a+4zvaSSIO1aBCjMSaHvMgTtXq4kMSnrPDwo3KmXYdxIcCk5EpycOndFoQb5JDmECXCttjgfYBJVUYyaHlptr3y9/PNETwT9bENZaTRi4555QNQXo94Kaeduf5a4Bo9gacN5UzMlt8pLzU3Dxu1A5339D5NBkErlbDLYOPsuMtH5sq5G/vj94mIH1OCBShWvy5WT5Sx1sXWzD+e8AonYdN1OHVhivNN09zjDILONSxL2z6RPUTHf3X3VnNl0y85qBG7R5NCDraumXmcoLii2esw=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>AI64M65dxOl3h7LPKYYv7yw6mAodJqbZGUWgPcBls+fA6I3HcrFV/7lrXcF3hyr/a+4zvaSSIO1aBCjMSaHvMgTtXq4kMSnrPDwo3KmXYdxIcCk5EpycOndFoQb5JDmECXCttjgfYBJVUYyaHlptr3y9/PNETwT9bENZaTRi4553tGAvXtmnJPgSny0ok7YMeoUx8lP2X+0ZTFYSWixYuzigwHAtWvVWef9hG2qzfL3O7UqCP/sLShGG2e/4Q1jNzBgSIDMQjxTyFMwDlHkfEDL8oorHYNI7cIvm2oKh4vvVsId5OpNC+IU9VwMFupSsYKtrqPqkWw+070rGusR5/6g=</Lambda><Mu>Khs/OMLpusf5DxGCk9kE4+S+Hy1CxUNcfpYSQU4AvFgSY8l5VCuMlJ0UGm6+boSbIBIoTLPSJbXNw6dDsKO59DB99fWudCfcLg9gFeK7T8IBeqboczWaPlDni++Iv0b9zqGNKvukIsfoXMgAOf36LzJ24As00HTvnvAvS92CeIj4GE8tI3wVg0U5DEnu3AzI69CuVgxNEXTZliMPWfc9SOLER2bAv76kSTk6MLhGkHLrnpQJdDuH+e4NPjxYTUgg3CsUAwTemVbRUSB1+My3RF5FjIwQWeinv/MXJBX+1faUil9GjvN/AXZmLewmkaIRHQzYRoq4q0QaYEvPQP0PoA==</Mu><P>APq8/gFeILe0aj0J94rK0zwzyjogZfbVKy9bCYR+uH+3hVxJioTbjvJuQ1OSCxtkdSYB0HHrklYHeH8o2j+5KE+qkT/5338X3Mfsvugt/ok5KH6j4KfFBprRlv7siOrckopVToWoV09XqaPw4srGAdpDS3vtu5+xkwBvWnAwt9uH</P><Q>AJG26kOmQo068aNfl+gOgLMKfSa+yWEIB1Gcp+hCL6yN1vLZibB5///FM8n+b5qvtZ9h9E0SYEJJCHvHrscDua/S8IT/haNI5DMu+YXiuttxKPwpurQ8MuvbRUdEYn06jpTHh5D2RZWg7qHljEZzu8mAGr/oI7LqXm6tBwMzhJ+d</Q></PaillierKeyValue>");
		// const pk = await generateKeyPair(2048);
		// let pk;
		// if (index == 0)
		// 	pk = await PaillierParams.fromXml("<PaillierKeyValue><N>AI64M65dxOl3h7LPKYYv7yw6mAodJqbZGUWgPcBls+fA6I3HcrFV/7lrXcF3hyr/a+4zvaSSIO1aBCjMSaHvMgTtXq4kMSnrPDwo3KmXYdxIcCk5EpycOndFoQb5JDmECXCttjgfYBJVUYyaHlptr3y9/PNETwT9bENZaTRi4555QNQXo94Kaeduf5a4Bo9gacN5UzMlt8pLzU3Dxu1A5339D5NBkErlbDLYOPsuMtH5sq5G/vj94mIH1OCBShWvy5WT5Sx1sXWzD+e8AonYdN1OHVhivNN09zjDILONSxL2z6RPUTHf3X3VnNl0y85qBG7R5NCDraumXmcoLii2ess=</N><G>AI64M65dxOl3h7LPKYYv7yw6mAodJqbZGUWgPcBls+fA6I3HcrFV/7lrXcF3hyr/a+4zvaSSIO1aBCjMSaHvMgTtXq4kMSnrPDwo3KmXYdxIcCk5EpycOndFoQb5JDmECXCttjgfYBJVUYyaHlptr3y9/PNETwT9bENZaTRi4555QNQXo94Kaeduf5a4Bo9gacN5UzMlt8pLzU3Dxu1A5339D5NBkErlbDLYOPsuMtH5sq5G/vj94mIH1OCBShWvy5WT5Sx1sXWzD+e8AonYdN1OHVhivNN09zjDILONSxL2z6RPUTHf3X3VnNl0y85qBG7R5NCDraumXmcoLii2esw=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>AI64M65dxOl3h7LPKYYv7yw6mAodJqbZGUWgPcBls+fA6I3HcrFV/7lrXcF3hyr/a+4zvaSSIO1aBCjMSaHvMgTtXq4kMSnrPDwo3KmXYdxIcCk5EpycOndFoQb5JDmECXCttjgfYBJVUYyaHlptr3y9/PNETwT9bENZaTRi4553tGAvXtmnJPgSny0ok7YMeoUx8lP2X+0ZTFYSWixYuzigwHAtWvVWef9hG2qzfL3O7UqCP/sLShGG2e/4Q1jNzBgSIDMQjxTyFMwDlHkfEDL8oorHYNI7cIvm2oKh4vvVsId5OpNC+IU9VwMFupSsYKtrqPqkWw+070rGusR5/6g=</Lambda><Mu>Khs/OMLpusf5DxGCk9kE4+S+Hy1CxUNcfpYSQU4AvFgSY8l5VCuMlJ0UGm6+boSbIBIoTLPSJbXNw6dDsKO59DB99fWudCfcLg9gFeK7T8IBeqboczWaPlDni++Iv0b9zqGNKvukIsfoXMgAOf36LzJ24As00HTvnvAvS92CeIj4GE8tI3wVg0U5DEnu3AzI69CuVgxNEXTZliMPWfc9SOLER2bAv76kSTk6MLhGkHLrnpQJdDuH+e4NPjxYTUgg3CsUAwTemVbRUSB1+My3RF5FjIwQWeinv/MXJBX+1faUil9GjvN/AXZmLewmkaIRHQzYRoq4q0QaYEvPQP0PoA==</Mu><P>APq8/gFeILe0aj0J94rK0zwzyjogZfbVKy9bCYR+uH+3hVxJioTbjvJuQ1OSCxtkdSYB0HHrklYHeH8o2j+5KE+qkT/5338X3Mfsvugt/ok5KH6j4KfFBprRlv7siOrckopVToWoV09XqaPw4srGAdpDS3vtu5+xkwBvWnAwt9uH</P><Q>AJG26kOmQo068aNfl+gOgLMKfSa+yWEIB1Gcp+hCL6yN1vLZibB5///FM8n+b5qvtZ9h9E0SYEJJCHvHrscDua/S8IT/haNI5DMu+YXiuttxKPwpurQ8MuvbRUdEYn06jpTHh5D2RZWg7qHljEZzu8mAGr/oI7LqXm6tBwMzhJ+d</Q></PaillierKeyValue>");
		// else if (index == 1)
		// 	pk = await PaillierParams.fromXml("<PaillierKeyValue><N>AIlpxDizWI7LAoXM0L/yp8uUn2j7psPxmr1vYvFpS+dx5Q4KPfLo1D8TeuvnZoisDmEDmegXz8mvvI9Phmi7Ly8+UKlinpNQewUv55MTExHaTaNu+r0FaT9VUfcoP5gb3UTR1z5uIhCFKxCLJ0m1Kj7YM9I/TfD+t3vgp1eInyrNXRfkg+Fs/Rv6yJcIKhfmzK2ltbOOu5tRXAj4v2Pgfq2uI92l1UEtD7pJQn/exTqvxNKH1JQjQLPzDc3KUa/vNrkrgqOrabwM7asq/18Lus0PW/+FQhFt1ARW1OzjaKLS38A/Y4QcxGi8fMSPIBfQZuJxusSXvJTsV54Z1svUkH0=</N><G>AIlpxDizWI7LAoXM0L/yp8uUn2j7psPxmr1vYvFpS+dx5Q4KPfLo1D8TeuvnZoisDmEDmegXz8mvvI9Phmi7Ly8+UKlinpNQewUv55MTExHaTaNu+r0FaT9VUfcoP5gb3UTR1z5uIhCFKxCLJ0m1Kj7YM9I/TfD+t3vgp1eInyrNXRfkg+Fs/Rv6yJcIKhfmzK2ltbOOu5tRXAj4v2Pgfq2uI92l1UEtD7pJQn/exTqvxNKH1JQjQLPzDc3KUa/vNrkrgqOrabwM7asq/18Lus0PW/+FQhFt1ARW1OzjaKLS38A/Y4QcxGi8fMSPIBfQZuJxusSXvJTsV54Z1svUkH4=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>AIlpxDizWI7LAoXM0L/yp8uUn2j7psPxmr1vYvFpS+dx5Q4KPfLo1D8TeuvnZoisDmEDmegXz8mvvI9Phmi7Ly8+UKlinpNQewUv55MTExHaTaNu+r0FaT9VUfcoP5gb3UTR1z5uIhCFKxCLJ0m1Kj7YM9I/TfD+t3vgp1eInyrL2xnnYIFAdw8FbnF4kMPXxA0AJXhBdCw8dcE9+1RmwGkb3vfhtqIeRucnybM9lIrNBmQt2hvXrV5GtrLdl7Krbt51FIB2u5lSXOEpw8dwO6LV+K1iAHWk93+38tDpeFKhg0s6YlHnMORp4T9+g2901dKodfyuCd+kspicNe6qYHw=</Lambda><Mu>E9LzCbBX2fB6hIz3QeKmmQnnIjairoKd7c4Dm5DILM++WrYFGLQPU91PH1urvNiwhMDb2f53rs6OSSuYs4ddw7EfKSPM+AJMMI60KQ+c+4Zlmw5HRciVAGjH35dih98fg3UOs8bfaPiQEWQppIrE+d/RxpkGuLbmnIWc5RaBbputXNbxqUWNBXhDhm4vtkWC+/u5iXxdhrLoanYkXtmop7E8KN3Tc+4SxCPAZu0f+Z95sowKkm6836qzTQ+lBNGg6auYy/0qa+5eZMQ9SOh+PivLM6a1gqbGHD0Tse2/q8EiLaYhXdpmcILobamkcs0pQflwCC7IieEGtSPnKwxeXg==</Mu><P>AO59fuVWF7kBSCJDufTFM6T7R7rd42r8SRTYgA35U8L6hcJOqq59WTA5xGsUKi0RXKtMyn8dGXpxKCpSWFLbiKljuL6Fjhgz4Y2eTClfsdwtkctgIU1I4aDP9RI+NLFiC4PmUDydZ6QTtiFopmhini9mKV16GyKW7PYyFOfSSoEf</P><Q>AJOAfj4KFM0LrTfh1aSO22OlXdVdadxyy9FvOrYWJftKDIKXGXAhtZiZXQ24dwOehhMhj3tbMhjkhCzIlGchux52/a+dppXu2QMrtRI36aL8p5fyAfRS5zu0qc/dxT7uJdiOtMSUze9wnHocajRFvWGpn+dNzpAeWq7TaLkK367j</Q></PaillierKeyValue>");
		// else
		// 	pk = await PaillierParams.fromXml("<PaillierKeyValue><N>AJhjOuZUnxZBNZRI9LomMFqjMb9l48EaKFndrak05LYK08MtfoVhmdnzWCVQxDZ7VXcIAV6BdDTJaPRijHHCKZWdr8IpgvuJGQuS7zzdB6DUaGk01JUea9K+0/mD1yUuZxYlSqR/Khrhr4KnEPM7pdHfOV2lMoxaDr7ZHuWROCKMp23qcIKxoCEqIPJIuXZM4hXKpwNtQ7X9ZSMT6zYenCVPpOs8pJ/TqH9aggHPWc9yRBnNLDnC3Yj6fC8BVavHromxKiqh7wRUXrZH7dnNV2hzW+QZWf21eBzJvLKSO7aYRDQR6fA0EsFwmDYK7E6k1bWOk8xDCBlAX5f343md7As=</N><G>AJhjOuZUnxZBNZRI9LomMFqjMb9l48EaKFndrak05LYK08MtfoVhmdnzWCVQxDZ7VXcIAV6BdDTJaPRijHHCKZWdr8IpgvuJGQuS7zzdB6DUaGk01JUea9K+0/mD1yUuZxYlSqR/Khrhr4KnEPM7pdHfOV2lMoxaDr7ZHuWROCKMp23qcIKxoCEqIPJIuXZM4hXKpwNtQ7X9ZSMT6zYenCVPpOs8pJ/TqH9aggHPWc9yRBnNLDnC3Yj6fC8BVavHromxKiqh7wRUXrZH7dnNV2hzW+QZWf21eBzJvLKSO7aYRDQR6fA0EsFwmDYK7E6k1bWOk8xDCBlAX5f343md7Aw=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>AJhjOuZUnxZBNZRI9LomMFqjMb9l48EaKFndrak05LYK08MtfoVhmdnzWCVQxDZ7VXcIAV6BdDTJaPRijHHCKZWdr8IpgvuJGQuS7zzdB6DUaGk01JUea9K+0/mD1yUuZxYlSqR/Khrhr4KnEPM7pdHfOV2lMoxaDr7ZHuWROCKLGoArCMvRHBSxOdW403eo/yJZeNXBcUo1fwi7truxZx5zFCfh4wroUMMknQ699ZMwgLXznYIyAQ+6VDVwZ2G395gFbanhZjJSZaUSuXYM1fxmQx4b1kRx/V7ey+Tn/9KuQzxY4ZiEaHQKhAJwT8xttwdv4CvEBodKsxU7r9664fg=</Lambda><Mu>ZS3IOjsyAHGdTwh92ZsD15PgaHen/xBQuCDQ0GBDxxLaaut9z/sbRdqsAqA82AoJKNcair36NYq6134CPId/fREsxgY3HiozE88haCbkyZkO3CKmjeZRQGLHH5nF+eytFRty5B5k9jOhhON0BKTEQr7vK7pPPWsxKEVBHdLymaxBsEzt5D3QVtIOusXs6jrJh9nwIkpZ1RSLVM96vJ1zGcPXNs1/ZkZ4Qqy/+hqZlf6U/wm8Lw/LX9sxM0n17OTcVTSGpJRSM/+1ll8w5DuC487QL1q7P5ib/eZ3FcwDF+5IsEqT0E9hRrhm5+mdMOtFxQRie0py3gk6X7gZLq9vmQ==</Mu><P>ANngoLpc+ysKAcpDBJvtyAqzO8F7rgPLAIoyTX7f25aSyh+7nl8C+0WiLLmgQq0PT38SsfxSFv9XOyufQijdWVRUDmv16wV+WsGbL3LN0ogmSs3tjYsz0IjaueTbClJXnGNXjIh1oLQQdNE7/6HHsJN260T947XVdRGygyjpP0ll</P><Q>ALMNHq1Z5VkCdxzZi0oQ29hANWyx/c6gx1voCrWakZ50EnEHvGKR8BIaCStSzrcs8kRRJ5Jled0iBPxaTsVstmKdnVCK1YNTpzd2BcGV7flFwkrYb/iFcvHjMQvyn+mMTZ2gLH/iDvY88UL3mvq6hos3M26im0u8gJrQOQqxo8Cv</Q></PaillierKeyValue>");

		// 	debugger
		const h1h2 = await this.generate_h1_h2_n_tilde(index);

		const testPositive = BI.gcd(h1h2.h1, h1h2.N_tilde) === BigInt(1);
		if (!testPositive) {
			console.log('testPositive', testPositive);
			await logServer('Create Keys - GCD Not Positive - Auto-Retry', 'PartyIService.createKeys');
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

	generate_h1_h2_n_tilde = async (index:number) => {
		// TODO: UNCOMMENT
		const pk = await paillierBigint.generateRandomKeys(2048, true);
		// const pk = await generateRandomKeys(2048, true);
		const h1 = await BI.genRandomBigIntInRange(BigInt(1), pk.privateKey.lambda);
		
		const N = new BN(pk.publicKey.n);

		// let pk;
		// if (index == 0) {
		// 	pk = await PaillierParams.fromXml("<PaillierKeyValue><N>ALDzhbnwcr0i9Zl2Iyan972OLxLMTTUCWBQJCqHtiXJR4O/PhF5HcpEQaMHPlGC89jpjB7MxigirWZGA+FN7aJnt8N0BOriuVq+lCu9GFsXcI2qwy42XG5bhxTwH6X7Efz88qK0Oc/WqfztbXHTRd4Sq9F29INX/DrCMPmuCaUD6SJ/v3/fjYfkYfBB12hOzYCLZAv64HSIJphWWWDBScRVUOuTDGjOepT+10li7VaEKaG0FdoUawMYshQyXiV6wAp0FM5/1rF3ECm/V66Ct0CvgsCmo2+h6ob3GwCnepazcw94p+ovbZAmm/zR3cNV6Pc5gOSvKVKjZRBpDs1Sw6gM=</N><G>ALDzhbnwcr0i9Zl2Iyan972OLxLMTTUCWBQJCqHtiXJR4O/PhF5HcpEQaMHPlGC89jpjB7MxigirWZGA+FN7aJnt8N0BOriuVq+lCu9GFsXcI2qwy42XG5bhxTwH6X7Efz88qK0Oc/WqfztbXHTRd4Sq9F29INX/DrCMPmuCaUD6SJ/v3/fjYfkYfBB12hOzYCLZAv64HSIJphWWWDBScRVUOuTDGjOepT+10li7VaEKaG0FdoUawMYshQyXiV6wAp0FM5/1rF3ECm/V66Ct0CvgsCmo2+h6ob3GwCnepazcw94p+ovbZAmm/zR3cNV6Pc5gOSvKVKjZRBpDs1Sw6gQ=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>ALDzhbnwcr0i9Zl2Iyan972OLxLMTTUCWBQJCqHtiXJR4O/PhF5HcpEQaMHPlGC89jpjB7MxigirWZGA+FN7aJnt8N0BOriuVq+lCu9GFsXcI2qwy42XG5bhxTwH6X7Efz88qK0Oc/WqfztbXHTRd4Sq9F29INX/DrCMPmuCaUD4nLPbxzp0KV5xg8bjc8e4x4J3C8WyutulZwvG3x45a+wC9OUN4WvzGn+eFHrdsq/qbZqaofG0i/6CjBKsdGNSGhhbSjA7py2cHHql61tNYQV2pVY4v3ATkoU5GuESMw0uO+RLEyb6LLNUcZxiVNTr1b82Or7dgKtgJzDrsYz6PXg=</Lambda><Mu>bvavEC2Stph6U7Pc+bhfeVemTPn2WdUa482QKUydOlIlaIyfS4Ooc+iRF+zDItvA45Nof+1XvSo87I7a+zg2IUXhSEn44A+ryMS/AG8yxjbUvGPRSfgWvvv5zfnCMVUf75yzKfr3ISgDnvFfA6YCABbucS8BJ2NdzarxiQM9hj8WNDSyWBHNsntvwDOoFjqku4+lc8SVuwFUw4fmzZlPECcU10KxSXSyVDmZlPk/AWXxGG2L0clSavPKeWIdxP68h1wK9b4kfmPI0I9gULwrgm5K4ZYmrVU0+7A18HPCvVu9s4Gg4UHw8kURNKSeLp9RefmYLH1nmIJ1QiRoUATPzg==</Mu><P>AMAOYHcvYdtxgUXKRxVHhq+71UAC2qNTlDsOqCpbqQq1AY/jJCGXJ0tp98NejtZluntjnwwYKQA91mU7CSQ3KQRdyT5uIek5rXxRluG/PifTrV42GmUs3CdPuVFqMifWdeJZ98h2tZxfBCLuA+0vLhpJJpxFkWCSN5UWG82NNO5X</P><Q>AOvds6GODV0pJbJ/S1EEc+jkjLc2Kr7y0AP7J062b/p0T7YckRcwhD9WH/p/TsyLZX9uy8h7PTSJ05O+4fDENOQm4KsBmBv2enGjmR6GIkdSvKydVbdLiufo1FPemkrJOKWf5x7uK5r3TmqqES7RYE3GA2InW3NrQYfTPDQ6gb41</Q></PaillierKeyValue>");
		// 	// h1 = 8926872800228947456666575195419652893755024113275697550174208864684491561031767020105253552600628108909999619405195663921424430949105755944489844432467489210751951830237531327548767574000713549351662680834446608184116564198783826243750978042982493466806301603712649597727933800080107859893427376331257965946613442324968778587565691107014252733023430883787764837571502552357741732713683476326688328991263515128593596225753386126410413056351207998456139945985765718369161080382720130512726753591102809621038036274136265705363796627860389387037374910399132676724819807779626201102786446460053499373817621815870384666244n;
		// 	// xhi = 12233152248582497550369491810068355384372264003954172251936498860420403468609n;
		// } else if (index == 1) {
		// 	pk = await PaillierParams.fromXml("<PaillierKeyValue><N>AIlpxDizWI7LAoXM0L/yp8uUn2j7psPxmr1vYvFpS+dx5Q4KPfLo1D8TeuvnZoisDmEDmegXz8mvvI9Phmi7Ly8+UKlinpNQewUv55MTExHaTaNu+r0FaT9VUfcoP5gb3UTR1z5uIhCFKxCLJ0m1Kj7YM9I/TfD+t3vgp1eInyrNXRfkg+Fs/Rv6yJcIKhfmzK2ltbOOu5tRXAj4v2Pgfq2uI92l1UEtD7pJQn/exTqvxNKH1JQjQLPzDc3KUa/vNrkrgqOrabwM7asq/18Lus0PW/+FQhFt1ARW1OzjaKLS38A/Y4QcxGi8fMSPIBfQZuJxusSXvJTsV54Z1svUkH0=</N><G>AIlpxDizWI7LAoXM0L/yp8uUn2j7psPxmr1vYvFpS+dx5Q4KPfLo1D8TeuvnZoisDmEDmegXz8mvvI9Phmi7Ly8+UKlinpNQewUv55MTExHaTaNu+r0FaT9VUfcoP5gb3UTR1z5uIhCFKxCLJ0m1Kj7YM9I/TfD+t3vgp1eInyrNXRfkg+Fs/Rv6yJcIKhfmzK2ltbOOu5tRXAj4v2Pgfq2uI92l1UEtD7pJQn/exTqvxNKH1JQjQLPzDc3KUa/vNrkrgqOrabwM7asq/18Lus0PW/+FQhFt1ARW1OzjaKLS38A/Y4QcxGi8fMSPIBfQZuJxusSXvJTsV54Z1svUkH4=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>AIlpxDizWI7LAoXM0L/yp8uUn2j7psPxmr1vYvFpS+dx5Q4KPfLo1D8TeuvnZoisDmEDmegXz8mvvI9Phmi7Ly8+UKlinpNQewUv55MTExHaTaNu+r0FaT9VUfcoP5gb3UTR1z5uIhCFKxCLJ0m1Kj7YM9I/TfD+t3vgp1eInyrL2xnnYIFAdw8FbnF4kMPXxA0AJXhBdCw8dcE9+1RmwGkb3vfhtqIeRucnybM9lIrNBmQt2hvXrV5GtrLdl7Krbt51FIB2u5lSXOEpw8dwO6LV+K1iAHWk93+38tDpeFKhg0s6YlHnMORp4T9+g2901dKodfyuCd+kspicNe6qYHw=</Lambda><Mu>E9LzCbBX2fB6hIz3QeKmmQnnIjairoKd7c4Dm5DILM++WrYFGLQPU91PH1urvNiwhMDb2f53rs6OSSuYs4ddw7EfKSPM+AJMMI60KQ+c+4Zlmw5HRciVAGjH35dih98fg3UOs8bfaPiQEWQppIrE+d/RxpkGuLbmnIWc5RaBbputXNbxqUWNBXhDhm4vtkWC+/u5iXxdhrLoanYkXtmop7E8KN3Tc+4SxCPAZu0f+Z95sowKkm6836qzTQ+lBNGg6auYy/0qa+5eZMQ9SOh+PivLM6a1gqbGHD0Tse2/q8EiLaYhXdpmcILobamkcs0pQflwCC7IieEGtSPnKwxeXg==</Mu><P>AO59fuVWF7kBSCJDufTFM6T7R7rd42r8SRTYgA35U8L6hcJOqq59WTA5xGsUKi0RXKtMyn8dGXpxKCpSWFLbiKljuL6Fjhgz4Y2eTClfsdwtkctgIU1I4aDP9RI+NLFiC4PmUDydZ6QTtiFopmhini9mKV16GyKW7PYyFOfSSoEf</P><Q>AJOAfj4KFM0LrTfh1aSO22OlXdVdadxyy9FvOrYWJftKDIKXGXAhtZiZXQ24dwOehhMhj3tbMhjkhCzIlGchux52/a+dppXu2QMrtRI36aL8p5fyAfRS5zu0qc/dxT7uJdiOtMSUze9wnHocajRFvWGpn+dNzpAeWq7TaLkK367j</Q></PaillierKeyValue>");
		// 	// h1 = 8554293771611045499248221977431028035748592752951781939199064262837101338462013052081514002510067748905539712573009772417847632316597933022656649001852923065109959172025608668371675949473467066905336781999848773201015470027246557410146666219843176703165960867044434354577719710118276853594273604960297941515110536505505749304019529721871106838101304977828117132834408785007325122294133437178584927150755798520188118239873119880254216460558674887195039020843388878227393020303723221901227886373539170837359592203904842465196796754697761783490816993041104011464123046037250560774423473746419976592961991176111025888212n;
		// 	// xhi = 111353464759196065968188689761456555765392363958059919379869466046865446663559n;
		// } else {
		// 	pk = await PaillierParams.fromXml("<PaillierKeyValue><N>AIDLs+MKAYyDzdIA7aRIu/eBc/ZnJBH65+W5yK40vm0zudnRJ3/77WZv0OPiw2o3M0B9rCyZUs+l7/fWTTVAeyjgLkPfu+71zCeXzWuVFuGk+fOmM94yK0sS7DZsN//+UDAK96PEgWwvCRDfsxdEjaRnZlFX0KUYLLsITaZ97xXK5mxEMm15YhJ4BcwtbXl43p8XZaaHkgMlwPuHULV+3ZU3ZICV2iC8Jp+AFShFfrvZhT/JPch+qHlcEW4fCklImPU/MSgG/FooYp8sgi3YyM4N2uBwKk33f96r7RmiXtt7amRr5xqaTkKXVBpGQSw2fARpWEI6fD7wArYWDPOgKZs=</N><G>AIDLs+MKAYyDzdIA7aRIu/eBc/ZnJBH65+W5yK40vm0zudnRJ3/77WZv0OPiw2o3M0B9rCyZUs+l7/fWTTVAeyjgLkPfu+71zCeXzWuVFuGk+fOmM94yK0sS7DZsN//+UDAK96PEgWwvCRDfsxdEjaRnZlFX0KUYLLsITaZ97xXK5mxEMm15YhJ4BcwtbXl43p8XZaaHkgMlwPuHULV+3ZU3ZICV2iC8Jp+AFShFfrvZhT/JPch+qHlcEW4fCklImPU/MSgG/FooYp8sgi3YyM4N2uBwKk33f96r7RmiXtt7amRr5xqaTkKXVBpGQSw2fARpWEI6fD7wArYWDPOgKZw=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace><Lambda>AIDLs+MKAYyDzdIA7aRIu/eBc/ZnJBH65+W5yK40vm0zudnRJ3/77WZv0OPiw2o3M0B9rCyZUs+l7/fWTTVAeyjgLkPfu+71zCeXzWuVFuGk+fOmM94yK0sS7DZsN//+UDAK96PEgWwvCRDfsxdEjaRnZlFX0KUYLLsITaZ97xXJew+b2iy/zW+vJfpo4VydCewUPV0VzVY9bHDSjQVNN1VX2/moR9cTz521Tum+XPoEcR1nDcXigealB/RaPc9VV9IJdlldmfb0LFuv7MrrVhavvoVm8sM8MTPH0/A9G8LPJwM9iIvu11StN+R3dylXZDPmY1cAmNGWNhWT6ppDAZA=</Lambda><Mu>LowVSn25NdeCu392/UFMb3VZnGBd8bh2DT8VNbtXJF9uGXOQDObN9ta+hEdYMZiV7BalpSDX91Minb+bP0gp+DKMGlma1noHqpFkWTEJiuCjzvNUuprtGzHUkWtIgDSW0/rbsrdi/lxo10fHWsWO6OW8Z1jbTz8/7EbEnAWIngE0UO+RzHFThWiZ12QPHcKV7ZdxWPRx4z+RtmyLkqyqCtasnGED0t9p4qPpZd82hFqefIK32pO32ATgOAFqKVWHe+HX+UZLB2eiuB1dZaWfBLdkAabUnugrl+Ma1qeCVWh57AD+dx74BCuLGlUcU27ICfu46r+mKI2DqF9jxzYEmw==</Mu><P>AK+ohNP07P4C5m/1DNlU/IC60DN/CCNGTKTBTd8iU/IsA1Tr2PGZNTkRkiDs971vA6ZHdhfeK/9FO7+Q+4AK3WhBEbGVq8mq+xc0PLyvcTR4JOn6L3FUC1eKzHpTrHRX8hCryZGT39lBaC8nD64/bYLoXq562KL1uQYEf39iTSBD</P><Q>ALu0I4RLzJaf4m/ct7LH31P4MvTKaaFmm6/JZuSN3bQT3DObFKCwcx3wOKVRj2RS0W3a7BgkcCdNe0noyUxvFdjiJAk4/Zi4OR8PP9izfD4/OTJg2cY2r/cgF57VuM7AujK1ZMz6y52sge0OvxvDcZToJEZwYUB3oMacAqL3EAfJ</Q></PaillierKeyValue>");
		// 	// h1 = 4020875762189117656669470053562078510124033705969170698375921845356792589537584260096100097952780082143457279439708774188583076383825708067403431273701783946670431165698500543545286384287510619705362986654369068788612806303924738126161797613964043625281215206318497569770392867696576301008599513021282516733419699796316292077153444736480120624957265616434441233767300055011004512498729949592997221332362976495908667407012302764427584489753618642168170484437146148795566147838355928081732227372172790288764840863815029742860354898342086541367464280955161966737545942587523266398367160886146467875815470134137489532657n;
		// 	// xhi = 70696902651311083791618208885075582789697261456125066507972861241285581024736n;
		// }
		// const N = new BN(pk.N);
		// const h1 = await BI.genRandomBigIntInRange(BigInt(1), pk.Lambda);
		
		
		
		const h1BN = new BN(h1);
		const s = new BN(2).pow(new BN(256));
		const xhi = await BI.genRandomBigIntInRange(BigInt(1), BNtoBigInt(s));
	
		const xhiBN = new BN(xhi);
		const h1_inv = h1BN.invm(N);
		const h2 = modPow(h1_inv, xhiBN, N);

		return { h1: BNtoBigInt(h1), h2: BNtoBigInt(h2), N_tilde: BNtoBigInt(N), xhi: xhi }; // TEST OK !!!!!
	};

	phase1_broadcast_phase3_proof_of_correct_key_proof_of_correct_h1h2 = async (keys: MpcWallet.Model.Keys) => {
		const NI = new NICorrectKeyProofService();
		const HT = new HashTools();
		// TODO: UNCOMMENT
		const blind_factor = BI.bigIntegerRandom(256);
		// let blind_factor;
		// if (keys.party_index == 0) {
		// 	blind_factor = 29321512708677600369850608244569416936429119533222303384878357964883818524396n;
		// } else if (keys.party_index == 1) {
		// 	blind_factor = 93847340413149536580549059716290518786828248687086057760075037480950979011814n;
		// } else {
		// 	blind_factor = 24767436813123068585358300599378794770606509562879163708946849959154745787046n;
		// }

		const correct_key_proof = await NI.proof(keys.dk);

		const dlog_statement: MpcWallet.Model.DLogStatement = {
			N: keys.N_tilde,
			g: keys.h1,
			ni: keys.h2
		};

		const CDLPS = new CompositDLogProofService();

		const composite_dlog_proof = await CDLPS.prove(dlog_statement, keys.xhi, keys.party_index);
		const isValidProof = await CDLPS.verify(composite_dlog_proof, dlog_statement, 'phase1');
		
		if (!isValidProof) {
			await logServer('Invalid Proof - FoU', 'PartyIService.phase1_broadcast_phase3_proof_of_correct_key_proof_of_correct_h1h2');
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
			await logServer('Party Verify - FoU', 'PartyIService.phase1_verify_com_phase3_verify_correct_key_verify_dlog_phase2_distribute');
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
		debugger
		if (ys.length !== keyParameters.shareCount || secretShares.length !== keyParameters.shareCount || vssSchemes.length !== keyParameters.shareCount) {
			await logServer('Invalid number of Ys, SecretShares, or VssSchemes - FoU', 'PartyIService.phase2_verify_vss_construct_keypair_phase3_pok_dlog');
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
			const isValid = await vssService.validateShare(vssSchemes[i], secretShares[i], index, secretShares, vssSchemes);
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

		const dlog_proof_ = await DLog.prove(x_i, index);

		const res: MpcWallet.Model.Phase2VerifyResult = {
			sharedKeys: {y:y, x_i:x_i_hex},
			dLogProof: dlog_proof_,
			allCorrect: badIndexes.length === 0,
			badActors: badIndexes
		};

		return res; // TEST OK !!!!
	}

	verify_dlog_proofs = async (keyParameters:MpcWallet.Model.KeyParameters, dLogProofs:MpcWallet.Model.DLogProof[], ys:EC[] ) => {
		const bad_actors_vec: number[] = [];
		if (ys.length !== keyParameters.ShareCount || dLogProofs.length !== keyParameters.ShareCount) {
			await logServer('Invalid number of Ys or DLogProofs - FoU', 'PartyIService.verify_dlog_proofs');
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

		console.log('%csrc\lib\services\mpcWallet\services\partyIService.ts:296 object', 'color: #007acc;', proofsValid);

        if (!proofsValid) {
			await logServer('IFailed verify_proofs_get_alpha - FoU', 'PartyIService.verify_proofs_get_alpha');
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
			com: {Com:com},
			decom: {BlindFactor:bigintConversion.bigintToHex(blind_factor), GGammaI:g_gamma_i}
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
		// b = 23679540375648160003832603078425660290914671284035967462237829743463137260303n;
		// str_alice_ek = "<PaillierKeyValue><N>AICZP1iIIYnoMq+/vL/VZ7DIJ91UVZUJDiYVofrSMzzMd+adAoIGfKEQv4TQB5XWkIk/9YdgDsN6rYEISc/KIo3nVfkG+4rrW07Yi1JEeBvA7vl6tFCIQDcToA9wpb8WGZ3do02m3e69te6ZgXWjmuJAqQpnsFkFBCQHSKjLUVFk9/hfwPtfLcpCKF7mxC9mGR46KpxDuMxcYJFekh1Sexn2XcqJSQno9Alw8YD0cqTbhSCqYl15vZ/WFt54PRmENR+ECMdmo85Q4dQKAC3bksOMrBNmPArm3qWpSyehZGPW6eMCONE1S75d7YvQCJnaX0pzyFPGLEROLRYrVybBpgs=</N><G>AICZP1iIIYnoMq+/vL/VZ7DIJ91UVZUJDiYVofrSMzzMd+adAoIGfKEQv4TQB5XWkIk/9YdgDsN6rYEISc/KIo3nVfkG+4rrW07Yi1JEeBvA7vl6tFCIQDcToA9wpb8WGZ3do02m3e69te6ZgXWjmuJAqQpnsFkFBCQHSKjLUVFk9/hfwPtfLcpCKF7mxC9mGR46KpxDuMxcYJFekh1Sexn2XcqJSQno9Alw8YD0cqTbhSCqYl15vZ/WFt54PRmENR+ECMdmo85Q4dQKAC3bksOMrBNmPArm3qWpSyehZGPW6eMCONE1S75d7YvQCJnaX0pzyFPGLEROLRYrVybBpgw=</G><MaxPlaintextBits>2048</MaxPlaintextBits><PlaintextDecPlace>0</PlaintextDecPlace></PaillierKeyValue>"
		// c_a.C = bigintConversion.bigintToHex(219740985374921975953165878014362477990724831244138795054905534595396953929884060599750162021187971967816312267738022389190946472147759713449680308741245719474668878265671809499816487569511291012595742679643368760654695507463867080422264650963884366700198194434412719271121082583468209770310390657046202792239382067850973003415870129682347730711087916713273555890480284383664149314351525897913688333800841146528868518874452077686627690523641425463801890845790674638598280361207714027239962149813361703816364776300377768683155606523140606565695643517271009253420027515718319428531119361865239543902806538510415510712952247640648149746376975362767144966991623256216146772737708268401972377859164356554551871895368518669577782785184153401312844454682139459937579737336627923202867473741159772902481626568430208814779566456227774034444180137880416228870700197322397344541885195592255248624026279495044411252170253505105871030167499439927877224076689851525831359966699481815969064446159531616013849052204076137358291493533870679051314157837131837051958309773733083203501727324231081447763929668234992406862692640383718771236877413110442805530985665802919021206678368763127620162950320031749773557818031770595966104311545714879222587159865n);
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

		// TEST OK !!!!

        // Stub for proof generation and verification
        const dlogProofB = await dlps.prove(b, 666);
        const dlogProofBetaTag = await dlps.prove(BNtoBigInt(betaTagFe), 666);

		const dlogProofBVerify = await dlps.verify(dlogProofB);
		const dlogProofBetaTagVerify = await dlps.verify(dlogProofBetaTag);

        if (!dlogProofBVerify || !dlogProofBetaTagVerify) {
			await logServer('Invalid proof - FoU', 'PartyIService.createMessageB');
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
			logServer('Failed verify_proofs_get_alpha - FoU', 'PartyIService.verify_proofs_get_alpha');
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
			logServer('Fail phase2_sigma_i - FoU', 'PartyIService.phase2_sigma_i');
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