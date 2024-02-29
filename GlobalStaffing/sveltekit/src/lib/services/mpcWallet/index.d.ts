interface ECPoint {
	x: BigInt;
	y: BigInt;
}

declare namespace MpcWallet {
	namespace Model {
		interface Keys {
			u_i: BigInt;
			y_i: ECPoint;
			dk: string;
			ek: string;
			party_index: number;
			n_tilde: BigInt;
			h1: BigInt;
			h2: BigInt;
			xhi: BigInt;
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
			com: BigInt;
			correct_key_proof: NICorrectKeyProof;
			composite_dlog_proof: CompositeDLogProof;
		}
		interface KeyGenDecommitMessage1 {
			blind_factor: BigInt;
			y_i: ECPoint;
		}

		interface KeyGenStage2Input {
			index: number;
			paramsS: GenerateKeyParams;
			partyKeys: Keys;
			decom1Vecs: KeyGenDecommitMessage1[];
			bc1Vecs: KeyGenBroadcastMessage1[];
		}

		interface H1H2NTilde {
			u_i: BigInt;
			y_i: ECPoint;
			dk: string;
			ek: string;
			index: number;
			n_tilde: BigInt;
			h1: BigInt;
			h2: BigInt;
			xhi: BigInt;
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
}
