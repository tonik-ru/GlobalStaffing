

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
			N_tilde: string;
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
			N_tilde: bigint;
			h1: bigint;
			h2: bigint;
			xhi: bigint;
		}

		interface DLogStatement {
			N: string;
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
			_messages: Uint8Array[];
			_messageIndex: number;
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
			Com: bigint;
		}

		export interface SignDecommitPhase1 {
			BlindFactor: string;
			GGammaI: EC;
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
			Bc1: SignBroadcastPhase1;
			MA: MessageAResult;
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
			MsgB: MessageB;
			Secret: string;
		}

		export interface MessageB {
			c: string; // paillier encryption
			BProof: DLogProof;
			BetaTagProof: DLogProof;
		}

		export interface MessageBResult {
			MessageB: MessageB;
			Beta: string;
			Randomness: bigint;
			BetaTag: string;
		}

		export interface SignStage2Result {
			GammaIs: MessageBSecret[];
			WIs: MessageBSecret[];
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

		export interface VerifyAlphaResult {
			Alpha: BN;
			Share: BN;
		}

		export interface SignStage3Result {
			AlphaGammas: bigint[];
			AlphaWs: bigint[];
		}

		export interface SignStage4Input {
			Alphas: bigint[];
			Betas: string[];
			Mius: bigint[];
			Nis: string[];
			SignKeys: SignKeys;
		}

		export interface SignStage4Result {
			DeltaI: BN;
			SigmaI: BN;
		}

		export interface SignStage4BCData {
			Decom1: SignDecommitPhase1;
			DeltaI: string;
		}

		export interface SignStage5Input {
			MBGammas: MessageB[];
			DeltaInv: BN;
			Decoms: SignDecommitPhase1[];
			Bc1s: SignBroadcastPhase1[];
			Index: number;
			SignKeys: SignKeys;
			SSTag: number;
		}

		export interface SignStage5Result {
			R: EC;
			RDash: EC;
		}

		export interface SignStage6Input {
			RDashs: EC[];
			R: EC;
			MA: MessageA;
			Randomness: bigint;
			EK: string;
			KI: bigint;
			PartyKeys: Keys;
			H1H2NTildes: DLogStatement[];
			Index: number;
			S: number[];
			Sigma: bigint;
			YSum: EC;
			SignKey: SignKeys;
			Message: bigint;
		}

		export interface PDLwSlackProof {
			z: BN;
			u1: EC;
			u2: BN;
			u3: BN;
			s1: BN;
			s2: BN;
			s3: BN;
		}
		export interface PDLwSlackStatement {
			ciphertext: bigint;
			ek: string;
			Q: EC;
			G: EC;
			h1: bigint;
			h2: bigint;
			N_tilde: bigint;
		}
		export interface PDLwSlackWitness {
			x: bigint;
			r: bigint;
			dk: string;
		}

		export interface Phase5Result {
			AllCorrect: boolean;
			BadActors: number[];
		}

		export interface LocalSignature {
			r: BN;
			R: EC;
			s_i: BN;
			m: BN;
			y: EC;
		}

		export interface SignStage6Result {
			LocalSig: LocalSignature;
		}

		export interface SignStage7Input {
			LocalSignatures: LocalSignature[];
			ysum: EC;
		}

		export interface SignatureRecid {
			r: bigint;
			s: bigint;
			recid: number;
		}

		export interface SignStage7Result {
			LocalSig: SignatureRecid;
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

		export interface EncryptionResult {
			Key: string;
			Value: string;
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
