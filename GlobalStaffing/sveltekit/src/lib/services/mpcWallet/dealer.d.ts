declare namespace MpcWallet.Dealer {
	interface PartySignupDto {
		PartyNum: number;
		PartyUuid: string;
		SessionUuid: string;
	}

	interface PartySignupRequestDto {
		uuid: string;
	}

	interface mpcPollForBroadcastsResult {
		Value: string | null;
	}
}
