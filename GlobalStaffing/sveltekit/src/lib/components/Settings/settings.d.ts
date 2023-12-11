import { eTransferRuleType } from '$lib/services/misc/types';

declare global {
	type tGetCoinBalancesObject = {
		appIDs: number[];
		coinBalance: number;
		coinCode: string;
		fiatBalance: number;
		network: string;
		withdrawAddress: string;
	};

	type tGetTransferRulesResponse = {
		status: number;
		isTranfer: boolean;
		id: number;
		typeID: eTransferRuleType;
		appID: number;
		appGroupID: number;
		minBalanceFiat: number;
		maxBalanceFiat: number;
		transferAmountFiat: number;
		fundAppGroupID: number;
		invoiceLine: string;
		Distributions: {
			appGroupID: number;
			profileID: number;
			percentage: number;
		}[];
		versionStamp: number;
	};

	interface Distribution {
		appGroupID: number;
		profileID: number;
		percentage: number;
	}

	interface iAppTransferRule {
		id: number;
		typeID: number;
		appID: number;
		appGroupID: number;
		minBalanceFiat: number;
		maxBalanceFiat: number;
		transferAmountFiat: number;
		fundAppGroupID: number;
		invoiceLine: string;
		Distributions: Distribution[];
		status: number;
		isTranfer: boolean;
		versionStamp: number;
	}
}
