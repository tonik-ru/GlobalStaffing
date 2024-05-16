

interface ECPoint {
	x: bigint;
	y: bigint;
	// _ECPoint: any;
}

declare namespace MpcWallet {
	namespace Model {

		export interface SharedKeys {
			y: string;
			x_i: string;
		}

		interface Keys {
			u_i: string;
			y_i: string;
			dk: string;
			ek: string;
			party_index: number;
			n_tilde: string;
			h1: string;
			h2: string;
			xhi: string;
			// _ec: any;
			// _ecPoint: any;
		}

		interface GenerateKeyParams {
			shareCount: number;
			threshold: number;
			uuid: string;
		}

		interface PartyKeyPair {
			PartyKeys: Keys;
			SharedKeys: SharedKeys;
			PartyNum: number;
			VssSchemes: VerifiableSS[];
			PaillierKeys: string[];
			YSum: string;
			H1H2NTildes: DLogStatement[];
			KeyParameters: KeyParameters;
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
			y_i: string;
		}

		interface KeyGenStage2Input {
			index: number;
			paramsS: GenerateKeyParams;
			partyKeys: Keys;
			decom1Vecs: KeyGenDecommitMessage1[];
			bc1Vecs: KeyGenBroadcastMessage1[];
		}

		export interface KeyGenStage3Input {
			partyKeys: Keys;
			vssSchemes: VerifiableSS[];
			secretShares: bigint[];
			ys: ECPoint[];
			keyParameters: GenerateKeyParams;
			index: number;
		}

		interface KeyGenStage2Result {
			vssScheme: VerifiableSS;
			secretShares: bigint[];
			index: number;
		}

		interface VerifiableSS {
			Parameters: ShamirSecretSharing;
			Commitments: string[];
		}

		export interface ShamirSecretSharing {
			Threshold: number;
			ShareCount: number;
		}

		export interface KeyParameters {
			Threshold: number;
			ShareCount: number;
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
			n: string;
			g: string;
			ni: string;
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

		interface DLogProof {
			PK: EC;
			PKtRandCommitment: EC;
			ChallengeResponse: BN;
		}

		export interface Phase2VerifyResult {
			allCorrect: boolean;
			badActors: number[];
			sharedKeys: SharedKeys;
			dLogProof: DLogProof;
		}

		export interface KeyGenStage3Result {
			sharedKeys: SharedKeys;
			dLogProof: DLogProof;
		}

		export interface KeyGenStage4Input {
			keyParameters: KeyParameters;
			dLogProofs: DLogProof[];
			ys: EC[];
		}


		export interface SignMessageInput {
			uuid: string;
			message: Uint8Array;
			partyKeyPair: PartyKeyPair;
		}

		export interface SignStage1Input {
			VssScheme: VerifiableSS;
			Index: number;
			Sl: number[];
			PartyKeys: Keys;
			SharedKeys: SharedKeys;
		}

		export interface PartyPrivate {
			u_i: string;
			x_i: string;
			Dk: string;
		}

		export interface ShamirSecretSharing {
			Threshold: number;
			ShareCount: number;
		}

		export interface SignKeys {
			w_i: bigint;
			g_w_i: EC;
			k_i: bigint;
			gamma_i: bigint;
			g_gamma_i: EC;
		}

		export interface SignPhase1BroadcastResult {
			com: SignBroadcastPhase1;
			decom: SignDecommitPhase1;
		}

		export interface SignBroadcastPhase1 {
			com: bigint;
		}

		export interface SignDecommitPhase1 {
			blindFactor: bigint;
			gGammaI: EC;
		}

		export interface MessageAResult {
			A: MessageA;
			Randomness: bigint;
		}

		export interface MessageA {
			C: string;
		}

		export interface SignStage1Result {
			signKeys: SignKeys;
			partyPrivate: PartyPrivate;
			bc1: SignBroadcastPhase1;
			decom1: SignDecommitPhase1;
			ma: MessageAResult;
		}
		export interface SignStage1BCData {
			bc1: SignBroadcastPhase1;
			ma: MessageAResult;
			g_w_i: EC;
		}

		export interface SignStage2Input {
			mAs: MessageA[];
			gammaI: bigint;
			wi: bigint;
			eKs: string[];
			index: number;
			lTtag: number;
			ls: number[];
		}

		export interface MessageBSecret {
			msgB: MessageB;
			secret: bigint;
		}

		export interface MessageB {
			c: string; // paillier encryption
			BProof: DLogProof;
			BetaTagProof: DLogProof;
		}

		export interface MessageBResult {
			messageB: MessageB;
			beta: bigint;
			randomness: bigint;
			betaTag: bigint;
		}

		export interface SignStage2Result {
			gammaIs: MessageBSecret[];
			wIs: MessageBSecret[];
		}

		export interface SignStage3Input {
			dk_s: string;
			k_i_s: bigint;
			m_b_gamma_s: MessageB[];
			m_b_w_s: MessageB[];
			g_w_i_s: EC[];
			index_s: number;
			ttag_s: number;
		}

	}

	namespace Services {
		// interface GetService<T> {
		// 	l: T.Value;
		// }
		// interface ISignupService {
		// 	SignupKeygen(req: MpcWallet.Dealer.PartySignupRequestDto): MpcWallet.Dealer.PartySignupDto;
		// }

		interface PaillierParameters {
			N: Uint8Array;
			G: Uint8Array;
			PlaintextDecPlace: number;
			MaxPlaintextBits: number;
			Lambda?: Uint8Array;
			Mu?: Uint8Array;
			P?: Uint8Array;
			Q?: Uint8Array;
		}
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
