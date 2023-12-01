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
			AppGroupID: number;
			ProfileID: number;
			Percentage: number;
		}[];
		versionStamp: number;
	};
}
