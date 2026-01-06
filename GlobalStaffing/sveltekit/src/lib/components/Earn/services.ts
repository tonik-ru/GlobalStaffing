import { get, writable } from 'svelte/store';
import fetch from '$services/utilities/fetch';
import { accountInformation, accountsIncludingSub, authenticateInit, authenticateReset, authenticateRead, storeUpdate } from '$services/utilities/stores';
import { permissions } from '$services/utilities/permissions';
import { goto } from '$app/navigation';
import { getParam, gotoAdvanced } from '$services/utilities/urls';
import { calculatePercentDifference } from '$services/utilities/math';
import { Transaction } from '$lib/components/Payments3/services';
import { NewProfileObject, NewRecipientObject, profileSave, recipientSave, recipientsGet } from '$components/AddressBook/services';
import { RecurringModals } from '$components/modals/recurringModals';
import { authenticate } from '$services/utilities/stores';
import { eOfferProviderType, eOfferRisk, eOfferType, eStatus } from '$services/misc/types';
import { isProduction } from '$services/utilities/general';

export enum ActiveInvestmentsView {
	TOTAL_BALANCE = 0,
	BY_ASSET = 1
}

export enum eInvestmentsType {
	None = 'Any',
	'LP' = 'LP',
	'Stake' = 'Stake',
	'Lending' = 'Lending'
}

export enum eInvestChartType {
	None = 0,
	Balance = 1,
	Assets = 2
}

export class InvestmentsServices {
	permissions = get(permissions);
	accountInformation = get(accountInformation);
	recurringModals = new RecurringModals();

	async getActiveInvestments(clearCache: boolean = false) {
		const state = get(ActiveInvestmentsStore);
		const positions = await this.getInvestPositions({ state: state, clearCache: clearCache });
		const timeline = await this.getInvestTimeline({ state: state, type: state.timelineView, period: state.timelinePeriod, clearCache: clearCache });

		console.log('positionsData', positions);
		console.log('timelineData', timeline);
		if (positions) {
			state.positions = positions.positions;
		}
		if (timeline) {
			state.timeline = timeline;
		}
		await storeUpdate(ActiveInvestmentsStore, state, { replace: true });
	}

	async getInvestPositions(config: { state?: ActiveInvestmentsState; clearCache?: boolean }) {
		let { state = get(ActiveInvestmentsStore), clearCache = false } = config;
		const response = await fetch.POSTJSONSILENT('GetInvestPositions', {}, { cache: true, forceNewCache: clearCache, cacheMaxAgeSeconds: 30 });
		let positionsData: Investments.GetInvestPositionsResult | undefined = undefined;
		if (response.ok) {
			positionsData = await response.json();

			if (positionsData) {
				// positionsData.positions.push({ ...positionsData.positions[0] });
				// positionsData.positions[1].createDate = '2025-07-20T12:53:36.67';
				// positionsData.positions[1].name = 'USDC / BTC';
				state.positions = positionsData.positions;
				state.todayBalanceFiat = positionsData.todayBalanceFiat;
				state.yesterdayBalanceFiat = positionsData.yesterdayBalanceFiat;
				state.monthBalanceFiat = positionsData.monthBalanceFiat;
				state.todayEarnFiat = positionsData.todayEarnFiat;
				state.yesterdayEarnFiat = positionsData.yesterdayEarnFiat;
				state.monthEarnFiat = positionsData.monthEarnFiat;
				state.prevMonthEarnFiat = positionsData.prevMonthEarnFiat;

				for (const position of state.positions) {
					// position._1d = calculatePercentDifference(position.yesterdayPrincipalFiat, position.todayPrincipalFiat, 2);
					// position._30d = calculatePercentDifference(position.monthPrincipalFiat, position.todayPrincipalFiat, 2);
				}
			}
		}
		if (!config.state) {
			await storeUpdate(ActiveInvestmentsStore, state, { replace: true });
		}
		return positionsData;
	}

	async getInvestTimeline(config: { type?: eInvestChartType; period?: string; state?: ActiveInvestmentsState; clearCache?: boolean }) {
		let { state = get(ActiveInvestmentsStore), type = eInvestChartType.Balance, period = '1D', clearCache = false } = config;
		const response = await fetch.POSTJSONSILENT('GetInvestTimeline', { type: config.type }, { cache: true, forceNewCache: clearCache, cacheMaxAgeSeconds: 30 });
		let res: Investments.GetInvestTimelineResult | undefined = undefined;
		if (response.ok) {
			const timelineData = await response.json();
			res = timelineData;

			if (type === eInvestChartType.Balance) {
				state.timelineBalance = res;
			} else {
				state.timeline = res;
			}
			state._timelineRefreshKey = new Date().getTime();
		}

		if (!config.state) {
			await storeUpdate(ActiveInvestmentsStore, state, { replace: true });
		}
		return res;
	}

	async initNewInvestment(type: eInvestmentsType) {
		let state = get(InvestmentsUIStore);
		state.newInvestment.type = type ?? eInvestmentsType.LP;

		if (state.newInvestment.type === eInvestmentsType.LP) {
			const LP = await this.getSwapLiquiditiyOffers();
			if (LP) {
				state = LP.state;
				state.liquidityPools.filters = LP.response.filters;
				// state.liquidityPools = LP.response;
			}
		}

		await storeUpdate(InvestmentsUIStore, state, { replace: true });
	}

	async resetNewInvestment() {
		await storeUpdate(InvestmentsUIStore, new InvestmentsUIState(), { replace: true });
	}

	async getSwapLiquiditiyOffers() {
		const state = get(InvestmentsUIStore);
		const filters = {
			typeID: state.liquidityPools.filters?.find((f) => f.name === 'Type')?.value,
			providerID: state.liquidityPools.filters?.find((f) => f.name === 'Provider')?.value,
			riskID: state.liquidityPools.filters?.find((f) => f.name === 'Risk')?.value,
			coinCodes: state.liquidityPools.filters?.find((f) => f.name === 'Coin')?.value || undefined,
			networks: state.liquidityPools.filters?.find((f) => f.name === 'Network')?.value || undefined,
			tvlId: state.liquidityPools.filters?.find((f) => f.name === 'TVL')?.value || undefined
		};

		const response = await fetch.POSTJSONSILENT('getInvestOffers', filters, { cache: true, cacheMaxAgeSeconds: 30 });
		if (response.ok) {
			const res = await response.json();
			state.liquidityPools.offers = res.offers;
			state.liquidityPools.offersVersionKey = new Date().getTime();
			await storeUpdate(InvestmentsUIStore, state, { replace: true });
			return { state: state, response: res };
		}
		return undefined;
	}

	async selectOffer(offer: Investments.InvestOfferView) {
		let state = get(InvestmentsUIStore);
		state.newInvestment.offerID = offer.id;
		state.newInvestment.offer = offer;
		state = await this.handleInitConfig({ state: state });
		await storeUpdate(InvestmentsUIStore, state, { replace: true });
	}

	async handleInitConfig(config: { state?: InvestmentsUIState } = {}) {
		let { state = get(InvestmentsUIStore) } = config;
		const selectedOffer = state.newInvestment.offer;
		state.newInvestment.allowedSlippage = 1;
		state.newInvestment.showSlippageController = true;

		if (selectedOffer) {
			const isLending = selectedOffer.coin1 && !selectedOffer.coin2;
			if (isLending) {
				const offerCoinCode = selectedOffer.coin1?.toLowerCase() ?? '';
				const fundingAccount = get(accountsIncludingSub).find((a) => a.id === state.newInvestment.sourceID);
				if (fundingAccount) {
					const fundingAccountCoin = fundingAccount.coins?.[0].coinCode ?? '';
					if (fundingAccountCoin.toLowerCase() === 'usdc' && offerCoinCode === 'usdc') {
						state.newInvestment.allowedSlippage = 0.1;
						state.newInvestment.showSlippageController = false;
					} else if ((offerCoinCode === 'usdt' && fundingAccountCoin.toLowerCase() === 'usdc') || (offerCoinCode === 'usdc' && fundingAccountCoin.toLowerCase() === 'usdt')) {
						//one of the two is usdt and the other is usdc
						state.newInvestment.allowedSlippage = 0.1;
						state.newInvestment.showSlippageController = true;
					}
				}
			}
		}
		if (!config.state) {
			await storeUpdate(InvestmentsUIStore, state, { replace: true });
		}
		return state;
	}

	async handleRecipient(config: { silent?: boolean } = {}) {
		let profile: iProfileViewFull | undefined = new NewProfileObject();
		const recipients = await recipientsGet({ silent: config.silent });
		let genericRecipient = recipients?.recipients?.find((r) => r.name === 'Generic') ?? undefined;
		if (!genericRecipient) {
			const newRecipient = new NewRecipientObject();
			newRecipient.name = 'Generic';
			newRecipient.company = 'Generic';
			newRecipient.emailAddress = '';
			newRecipient.status = eStatus.NewAdded;
			const rec = await recipientSave(newRecipient);
			genericRecipient = rec?.recipient;
		}
		let genericInvestmetnsProfile = {} as iProfileViewFull;
		if (genericRecipient) {
			let investmentsProfile = genericRecipient.profilesFull.find((i) => i.name.toLowerCase() === 'investments');
			if (investmentsProfile) {
				genericInvestmetnsProfile = investmentsProfile;
				profile = genericInvestmetnsProfile;
			} else {
				profile.name = 'Investments';
				profile.toCoinCode = 'USDC';
				profile.preferredNetwork = 'ETH';
				const save = await profileSave({
					recipient: genericRecipient,
					profile: profile,
					editProfile: false
				});
				profile = save?.profile;
			}
		}
		return profile;
	}

	async estimateTransaction(config: { state?: InvestmentsUIState } = {}) {
		let { state = get(InvestmentsUIStore) } = config;

		await storeUpdate(InvestmentsUIMiniStore, { estimateLoading: true }, { replace: false });

		// set slippage to 1%
		// add slippage controller

		const profile = await this.handleRecipient();
		if (!profile) {
			return;
		}
		const transaction = new Transaction();
		const fundingAccount = get(accountsIncludingSub).find((a) => a.id === state.newInvestment.sourceID);
		transaction.fromAccountID = state.newInvestment.sourceID;
		transaction.fromAmount = state.newInvestment.amount;
		transaction.coinCurrency.coinCode = state.newInvestment.coinCode;
		transaction.coinCurrency.network = fundingAccount?.coins?.[0]?.network ?? '';
		transaction.toInvestOffer = state.newInvestment.offer ?? undefined;
		transaction.toProfileID = profile.id;
		transaction.allowedSlippage = state.newInvestment.allowedSlippage;
		debugger;

		const response = await fetch.POSTJSON('EstimateTransaction', { transaction: transaction, profile: profile }, { singleInstance: true, silent: true });
		if (response.ok) {
			const res = await response.json();
			state.estimate = res;
		}

		if (!config.state) {
			await storeUpdate(InvestmentsUIStore, state, { replace: true });
		}

		await storeUpdate(InvestmentsUIMiniStore, { estimateLoading: false }, { replace: false });
		return state;
	}

	async resetEstimate() {
		const state = get(InvestmentsUIStore);
		state.estimate = undefined;
		await storeUpdate(InvestmentsUIStore, state, { replace: true });

		await storeUpdate(InvestmentsUIMiniStore, { estimateLoading: false }, { replace: false });
	}

	createTransaction = async (authed: boolean) => {
		const state = get(InvestmentsUIStore);
		if (!state.estimate) {
			return { success: false, txID: 0 };
		}
		if (!authed) {
			state.transaction = new Transaction();
		}

		const profile = await this.handleRecipient({ silent: false });
		if (!profile) {
			return { success: false, txID: 0 };
		}
		state.transaction.toProfileID = profile.id;

		const fundingAccount = get(accountsIncludingSub).find((a) => a.id === state.newInvestment.sourceID);
		state.transaction.fromAccountID = state.newInvestment.sourceID;
		state.transaction.fromAmount = state.newInvestment.amount;
		state.transaction.coinCurrency.coinCode = state.newInvestment.coinCode;
		state.transaction.coinCurrency.network = fundingAccount?.coins?.[0]?.network ?? '';
		state.transaction.toInvestOffer = state.newInvestment.offer ?? undefined;
		state.transaction.allowedSlippage = state.newInvestment.allowedSlippage;
		state.transaction.estimateID = state.estimate.estimateID;
		if (!authed) {
			state.transaction.authentication = {};
		}

		const response = await fetch.POSTJSON('CreateTransaction', state.transaction, { cache: false, errorHandler: { customErrorHandler: true } });
		let success = false;

		try {
			if (response?.ok) {
				const res: iCreateTransactionResult = await response.json();

				state.transaction.authentication = res.authentication;
				// $payments.transactionResults = { ...$payments.transaction, ...res };
				// await bbaLoaderComponent({ open: true, identifier: 'createTransaction' });

				if (res && res.authentication && res.authentication.success) {
					success = true;
				} else {
					success = false;
				}

				state.authOpen = true;
				if (success) {
					state.authOpen = false;
				}
				await storeUpdate(InvestmentsUIStore, state, { replace: true });
				await storeUpdate(InvestmentsTransactionStore, { investment: state, txID: res.transactionID }, { replace: true });
				if (success) {
					await this.recurringModals.hellobar_success({ open: true, message: 'Transaction has been created successfully.', type: 'success' });
					//await this.resetNewInvestment();
					//const type = getParam('type') as eInvestmentsType;
					//await this.initNewInvestment(type);
				}
				return { success, txID: res.transactionID };
			} else if (response !== undefined) {
				const res: iCreateTransactionResult = await response?.json();
				if (res.errors && Array.isArray(res.errors) && res.errors[0]?.ID === 'confirmation') {
					// const warningModal = $payments.modals.transactionDirectiveConfirmation;
					// warningModal.modalOpen = true;
					// if (res.errors[0]?.Value) {
					// 	warningModal.modalText = res.errors[0]?.Value;
					// }
					// $payments.modals.transactionDirectiveConfirmation = warningModal;
					// await storeUpdate(PaymentsInterface, $payments, { replace: true });
				} else if (response.status >= 200 && response.status <= 300) {
					if (res.errors?.length) {
						let title = res.errors[0].Value ?? 'Error';
						let text = (res.errors[0].Value2 ?? res.errors[0].Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
						await this.recurringModals.error({ title: title, text: text });
					} else if (Array.isArray(res) && res[0]?.ID) {
						const errorTextLong = res[0].Value.length > 80 ? true : false;
						let title = res[0].Value && !errorTextLong ? res[0].Value : 'Error';
						let text = errorTextLong ? res[0]?.Value : (res[0]?.Value2 ?? res[0]?.Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
						await this.recurringModals.error({ title: title, text: text });
					}
				} else if (Array.isArray(res) && res[0]?.ID === 'abort') {
					const errorTextLong = res[0].Value.length > 80 ? true : false;
					let title = res[0].Value && !errorTextLong ? res[0].Value : 'Error';
					let text = errorTextLong ? res[0].Value : (res.errors[0].Value2 ?? res.errors[0].Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
					await this.recurringModals.error({ title: title, text: text });
				} else {
					await this.recurringModals.hellobar_success({ open: true, type: 'error', title: 'Transaction Error', message: 'An error occurred while processing the transaction. Please try again.' });
				}
				return { success, txID: res.transactionID };
			}
		} catch (error) {
			// await this.updateState($payments);
			// await bbaLoaderComponent({ open: false, identifier: 'createTransaction' });
			throw new Error(`Error creating transaction: ${error}`);
		}
	};

	async extractAssets() {
		const _accounts = get(accountsIncludingSub);
		const state = get(InvestmentsUIStore);
		const fundingAccount = _accounts.find((a) => a.id === state.newInvestment.sourceID);
		let assets = fundingAccount?.coins?.map((c) => c.coinCode);
		assets = assets?.filter((a) => a !== '');
		if (!assets?.some((a) => /^USD.*/.test(a))) {
			assets?.push('USD');
		}
		state.newInvestment.availableAssets = assets ?? [];
		state.newInvestment.coinCode = assets?.[0] ?? '';
		await storeUpdate(InvestmentsUIStore, state, { replace: true });
		await this.extractMaxAvailableAmount();
	}

	async extractMaxAvailableAmount() {
		const state = get(InvestmentsUIStore);
		const fundingAccount = get(accountsIncludingSub).find((a) => a.id === state.newInvestment.sourceID);
		if (state.newInvestment.coinCode === 'USD') {
			state.newInvestment.maxAvailableAmount = fundingAccount?.balanceFiat ?? 0;
		} else {
			state.newInvestment.maxAvailableAmount = fundingAccount?.coins?.find((c) => c.coinCode === state.newInvestment.coinCode)?.balanceCoin ?? 0;
		}
		state.newInvestment.amount = null;
		await storeUpdate(InvestmentsUIStore, state, { replace: true });
	}

	async invest() {
		const state = get(InvestmentsUIStore);
		// const transaction = await this.estimateTransaction();
		const result = await this.createTransaction(false);
		if (!result) return { success: false, txID: 0 };
		const { success, txID } = result;
		return result;
	}

	async withdrawInit(position: Investments.InvestPositionView1) {
		const state = new InvestmentOptions();
		const accounts = get(accountsIncludingSub);
		const fundingAccount = accounts.find((a) => a.appID === position.appID);
		state.fundingAccount = fundingAccount;
		state.withdraw = true;
		state.withdrawPosition = position;

		await storeUpdate(InvestmentOptionsStore, state, { replace: true });
	}

	async withdraw(position: Investments.InvestPositionView1) {
		const state = get(InvestmentOptionsStore);

		const profile = await this.handleRecipient();
		if (!profile) {
			return await this.recurringModals.hellobar_error({ open: true, type: 'error', title: 'Missing transaction information', message: 'Please contact support.' });
		}
		const transaction: Partial<Transaction> = new Transaction();
		transaction.fromInvestPos = state.withdrawPosition;
		transaction.prefill = state.withdrawPercent;
		transaction.toProfileID = profile.id;
		transaction.direction = 1;
		transaction.coinCurrency = undefined;

		const auth = await authenticateRead();
		if (auth.id) {
			transaction.authentication = auth.payload;
		}

		const response = await fetch.POSTJSON('CreateTransaction', transaction, { cache: false });
		let success = false;
		let txID = 0;
		try {
			if (response?.ok) {
				const res: iCreateTransactionResult = await response.json();

				if (res.authentication.success) {
					success = true;
					txID = res.transactionID;
					await authenticateReset();
				} else {
					await authenticateInit(res.authentication, () => this.withdraw(position));
				}
			}
		} catch (error) {
			throw new Error(`Error creating transaction: ${error}`);
		}

		if (success) {
			await this.recurringModals.hellobar_success({ open: true, message: 'Withdrawal has been created successfully.', type: 'success' });
			gotoAdvanced('/earn/status', { id: txID });
			// await InvestmentOptionsReset();
			// await this.getActiveInvestments();
		}
	}

	async topUp(position: Investments.InvestPositionView1) {
		const state = get(InvestmentOptionsStore);

		const profile = await this.handleRecipient();
		if (!profile) {
			return await this.recurringModals.hellobar_error({ open: true, type: 'error', title: 'Missing transaction information', message: 'Please contact support.' });
		}
		const transaction: Partial<Transaction> = new Transaction();
		transaction.allowedSlippage = state.topUpSlippage;
		transaction.fromAccountID = state.topUpSourceID;
		transaction.fromAmount = state.topUpAmount;
		transaction.coinCurrency = {
			coinCode: state.topUpCoinCode,
			network: state.topUpCoinNetwork
		};
		transaction.toInvestPos = state.topUpPosition;
		transaction.toProfileID = profile.id;
		transaction.direction = 1;
		transaction.coinCurrency = undefined;

		const auth = await authenticateRead();
		if (auth.id) {
			transaction.authentication = auth.payload;
		}

		const response = await fetch.POSTJSON('CreateTransaction', transaction, { cache: false });
		let success = false;
		let txID = 0;
		try {
			if (response?.ok) {
				const res: iCreateTransactionResult = await response.json();

				if (res.authentication.success) {
					success = true;
					txID = res.transactionID;
					await authenticateReset();
				} else {
					await authenticateInit(res.authentication, () => this.topUp(position));
				}
			}
		} catch (error) {
			throw new Error(`Error creating transaction: ${error}`);
		}

		if (success) {
			await this.recurringModals.hellobar_success({ open: true, message: 'Top-up has been created successfully.', type: 'success' });
			gotoAdvanced('/earn/status', { id: txID });
			// await InvestmentOptionsReset();
			// await this.getActiveInvestments();
		}
	}

	async topUpInit(position: Investments.InvestPositionView1) {
		const state = get(InvestmentOptionsStore);
		state.topUp = true;
		state.topUpPosition = position;
		state.topUpSourceID = 0;
		state.topUpAmount = null;
		state.topUpCoinCode = '';
		state.topUpCoinNetwork = '';
		state.topUpMaxAvailableAmount = 0;
		state.topUpAvailableAssets = [];
		await storeUpdate(InvestmentOptionsStore, state, { replace: true });
	}

	async topUpExtractAssets() {
		const state = get(InvestmentOptionsStore);
		const fundingAccount = get(accountsIncludingSub).find((a) => a.id === state.topUpSourceID);
		let assets = fundingAccount?.coins?.map((c) => c.coinCode);
		assets = assets?.filter((a) => a !== '');
		assets?.push('USD');
		state.topUpAvailableAssets = assets ?? [];
		state.topUpCoinCode = assets?.[0] ?? '';
		state.topUpCoinNetwork = fundingAccount?.coins?.[0]?.network ?? '';
		await storeUpdate(InvestmentOptionsStore, state, { replace: true });
		await this.topUpExtractMaxAvailableAmount();
	}

	async topUpExtractMaxAvailableAmount() {
		const state = get(InvestmentOptionsStore);
		const fundingAccount = get(accountsIncludingSub).find((a) => a.id === state.topUpSourceID);
		if (state.topUpCoinCode === 'USD') {
			state.topUpMaxAvailableAmount = fundingAccount?.balanceFiat ?? 0;
		} else {
			state.topUpMaxAvailableAmount = fundingAccount?.coins?.find((c) => c.coinCode === state.topUpCoinCode)?.balanceCoin ?? 0;
		}
		state.topUpAmount = null;
		await storeUpdate(InvestmentOptionsStore, state, { replace: true });
	}

	async viewPosition(position: Investments.InvestPositionView1) {
		const state = get(ActiveInvestmentsStore);
		state.viewPositionOpen = true;
		state.viewPosition = position;
		const timeline = await this.getInvestTimeline({ type: eInvestChartType.Assets, period: '30D', state: state });
		const positionChart = timeline?.positions?.find((p) => p.id === position.id);
		state.viewPositionChart = {
			series: positionChart?.candles?.map((c) => c.principalFiat) ?? [],
			categories: positionChart?.candles?.map((c) => c.dt) ?? []
		};
		// state.viewPositionChart = timeline;
		await storeUpdate(ActiveInvestmentsStore, state, { replace: true });
	}
}

export class InvestmentOptions {
	withdraw: boolean = false;
	withdrawPosition: Investments.InvestPositionView1 = {} as Investments.InvestPositionView1;
	withdrawPercent: number = 100;
	fundingAccount: iAccountView3 | undefined = undefined;

	topUp: boolean = false;
	topUpPosition: Investments.InvestPositionView1 = {} as Investments.InvestPositionView1;
	topUpAmount: number | null = null;
	topUpFromAccount: iAccountView3 | undefined = undefined;
	topUpCoinCode: string = '';
	topUpCoinNetwork: string = '';
	topUpSourceID: number = 0;
	topUpMaxAvailableAmount: number = 0;
	topUpAvailableAssets: string[] = [];
	topUpSlippage: number = 0.1;
}

export const InvestmentOptionsStore = writable<InvestmentOptions>(new InvestmentOptions());
export const InvestmentOptionsReset = async () => {
	await storeUpdate(InvestmentOptionsStore, new InvestmentOptions(), { replace: true });
};

export class InvestmentState {
	activeInvestments: any[] = [];
	activeInvestmentsView = ActiveInvestmentsView.BY_ASSET;
}
export const InvestmentsStore = writable<InvestmentState>(new InvestmentState());

export class InvestmentsUIData {
	investmentTypes = [
		{ text: 'Liquid Staking', value: eInvestmentsType.LP },
		{ text: 'Staking', value: eInvestmentsType.Stake }
	];
	activeInvestmentsViews = [
		{ text: 'Total Balance', value: eInvestChartType.Balance },
		{ text: 'By Position', value: eInvestChartType.Assets }
	];

	liquidityPoolsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Pool', id: 'pool', width: 200, sortable: true, customCellID: 'pool' },
		{ text: 'APY', id: 'apy', dataType: 'percentage', sortable: true },
		{ text: 'Reward', id: 'rewardAPY', dataType: 'percentage', sortable: true },
		{ text: 'TVL', id: 'tvl', dataType: 'currencyShort', sortable: true },
		{ text: 'Fee Tier', id: 'feeTier', dataType: 'percentage', sortable: true },
		{ text: '1D Vol', id: 'vol1', dataType: 'currencyShort', sortable: true },
		{ text: '30D Vol', id: 'vol30', dataType: 'currencyShort', sortable: true }
	];

	activeInvestmentsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Name', id: 'name', width: 180, sortable: false, customCellID: 'name' },
		{ text: 'ID', id: 'id', width: 50, sortable: false },
		{ text: 'Type', id: 'type', sortable: true, customCellID: 'type' },
		{ text: 'Active Time', id: 'createDate', dataType: 'timeSince', sortable: true },
		{ text: 'Expected APY', id: 'apy', dataType: 'percentage', sortable: true, width: 110 },
		{ text: 'APY', id: 'avgAPY', dataType: 'percentage', sortable: true, width: 110 },
		{ text: '30D Earnings', id: '_30d', sortable: true, customCellID: '_30d', mobile: { align: 'end' } },
		// { text: 'All-Time Earn', id: 'todayEarnFiat', sortable: true, customCellID: 'allTimeEarn' },
		{ text: 'Balance', id: 'todayPrincipalFiat', dataType: 'currency', sortable: true, customCellID: 'balance', mobile: { align: 'end' } }
	];
	activeInvestmentsDashboardTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Name', id: 'name', width: 150, sortable: false, customCellID: 'name' },
		{ text: 'Type', id: 'type', sortable: true, customCellID: 'type', class: 'text-left' },
		{ text: 'APY', id: 'avgAPY', dataType: 'percentage', sortable: true, class: 'text-left', cellClass: 'fs90' },
		{ text: 'Balance', id: 'todayBalanceFiat', dataType: 'currency', sortable: true, sortDefault: true, class: 'text-left', customCellID: 'todayPrincipalFiat' }
		// { text: '1D', id: '_1d', sortable: true, customCellID: '_1d', class: 'text-center' },
		// { text: '30D', id: '_30d', sortable: true, customCellID: '_30d', class: 'text-center' }
	];
}

export class InvestmentsUIState {
	newInvestment = {
		type: eInvestmentsType.LP,
		sourceID: 0,
		offerID: 0,
		offer: null as Investments.InvestOfferView | null,
		amount: null as number | null,
		coinCode: '',
		network: '',
		availableAssets: [] as string[],
		maxAvailableAmount: 0,
		allowedSlippage: 1,
		showSlippageController: true
	};
	estimate: tEstimateTransactionResult | undefined = undefined;
	transaction: Transaction = new Transaction();
	authOpen: boolean = false;
	liquidityPools: Investments.GetSwapLiquiditiyOffersResult = {} as Investments.GetSwapLiquiditiyOffersResult;
}
export const InvestmentsUIStore = writable<InvestmentsUIState>(new InvestmentsUIState());

export class InvestmentsUIMiniState {
	estimateLoading: boolean = false;
	tempTypeFilter: 0 | 1 | 2 = 1;
	tempProviderFilter: 0 | 2 | 3 = 0;
}
export const InvestmentsUIMiniStore = writable<InvestmentsUIMiniState>(new InvestmentsUIMiniState());

export class ActiveInvestmentsState {
	positions: Investments.InvestPositionView1[] = [];
	todayBalanceFiat: number = 0;
	yesterdayBalanceFiat: number = 0;
	monthBalanceFiat: number = 0;
	todayEarnFiat: number = 0;
	yesterdayEarnFiat: number = 0;
	monthEarnFiat: number = 0;
	prevMonthEarnFiat: number = 0;

	timeline: Investments.GetInvestTimelineResult | undefined = undefined;
	timelineBalance: Investments.GetInvestTimelineResult | undefined = undefined;
	timelineView: eInvestChartType = eInvestChartType.Balance;
	timelinePeriod: string = '30D';
	_timelineRefreshKey: number = 0;

	viewPositionOpen: boolean = false;
	viewPosition: Investments.InvestPositionView1 | undefined = undefined;
	viewPositionChart: { series: number[]; categories: string[] } = { series: [], categories: [] };
}
export const ActiveInvestmentsStore = writable<ActiveInvestmentsState>(new ActiveInvestmentsState());

export class InvestmentsTransactionState {
	txID: number = 0;
	investment: InvestmentsUIState = new InvestmentsUIState();
}
export const InvestmentsTransactionStore = writable<InvestmentsTransactionState>(new InvestmentsTransactionState());
