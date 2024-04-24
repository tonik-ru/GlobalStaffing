interface ECPoint {
	x: bigint;
	y: bigint;
	// _ECPoint: any;
}

declare namespace MpcWallet {
	namespace Model {
		interface Keys {
			u_i: bigint;
			y_i: ECPoint;
			dk: string;
			ek: string;
			party_index: number;
			n_tilde: bigint;
			h1: bigint;
			h2: bigint;
			xhi: bigint;
			// _ec: any;
			// _ecPoint: any;
		}

		interface GenerateKeyParams {
			shareCount: number;
			threshold: number;
			uuid: string;
		}

		interface PartyKeyPair {
			partyKeys: Keys;
			sharedKeys: SharedKeys;
			partyNum: number;
			vssSchemes: VerifiableSS[];
			paillierKeys: string[];
			ySum: ECPoint;
			h1H2NTildes: DLogStatement[];
			keyParameters: KeyParameters;
		}

		interface KeyGenStage1Input {
			index: number;
		}
		interface KeyGenStage1Result {
			party_keys_l: Keys;
			bc_com1_l: KeyGenBroadcastMessage1;
			decom1_l: KeyGenDecommitMessage1;
			h1_h2_N_tilde_l: DLogStatement;
		}

		interface KeyGenBroadcastMessage1 {
			e: string;
			dlog_statement: DLogStatement;
			com: bigint;
			correct_key_proof: NICorrectKeyProof;
			composite_dlog_proof: CompositeDLogProof;
		}
		interface KeyGenDecommitMessage1 {
			blind_factor: bigint;
			y_i: ECPoint;
		}

		interface KeyGenStage2Input {
			index: number;
			paramsS: GenerateKeyParams;
			partyKeys: Keys;
			decom1Vecs: KeyGenDecommitMessage1[];
			bc1Vecs: KeyGenBroadcastMessage1[];
		}

		interface KeyGenStage2Result {
			vssScheme: VerifiableSS;
			secretShares: bigint[];
			index: number;
		}

		interface VerifiableSS {
			parameters: ShamirSecretSharing;
			commitments: ECPoint[];
		}

		export interface ShamirSecretSharing {
			threshold: number;
			shareCount: number;
		}

		interface H1H2NTilde {
			u_i: bigint;
			y_i: ECPoint;
			dk: string;
			ek: string;
			index: number;
			n_tilde: bigint;
			h1: bigint;
			h2: bigint;
			xhi: bigint;
		}

		interface DLogStatement {
			n: bigint;
			g: bigint;
			ni: bigint;
		}

		interface CompositeDLogProof {
			x: bigint;
			y: bigint;
		}

		interface Phase1Result {
			broadcastMessage: KeyGenBroadcastMessage1;
			decommitMessage: KeyGenDecommitMessage1;
		}

		interface Phase1VerifyResult {
			allCorrect: boolean;
			badActors: number[];
			vssScheme: VerifiableSS;
			secretShares: bigint[];
			partyIndex: number;
		}

		interface ShareResult {
			verifiableSS: VerifiableSS;
			secretShares: bigint[];
		}

		interface ShamirSecretSharing {
			threshold: number;
			shareCount: number;
		}
	}

	namespace Services {
		// interface GetService<T> {
		// 	l: T.Value;
		// }
		// interface ISignupService {
		// 	SignupKeygen(req: MpcWallet.Dealer.PartySignupRequestDto): MpcWallet.Dealer.PartySignupDto;
		// }
	}

	namespace Services.ServiceFactory {
		// interface GetSignupService {
		// 	GetService(): GetService<ISignupService>;
		// }
	}

	namespace Dealer {
		// interface SendP2PRequestDto {
		// 	partyUuid: number;
		// 	partyFrom: number;
		// 	partyTo: number;
		// 	sessionUuid: string;
		// 	round: string;
		// 	data: string;
		// }
	}
}
