import { eAppLockType, eGetNFTStatsType, eResponseType } from '$lib/services/misc/types';
import { accountsIncludingSub, storeUpdate, accountInformation } from '$services/utilities/stores';
import { get, writable } from 'svelte/store';
import { AssetsManagement, AssetsManagementInterface, AssetsManagementInterfaceSearch, AssetDetails } from '../Assets/services';
import fetch from '$services/utilities/fetch';
import { generateCSVFile, generateExcelFile, generatePDFfromBlob, isProduction } from '$services/utilities/general';
import { getParam, pushParams } from '$services/utilities/urls';
import { permissions } from '$services/utilities/permissions';
import { RecurringModals } from '$components/modals/recurringModals';
import { getAccounts } from '$components/Dashboard/services';
import { seed_getNFTStatsByGroup, seed_poolEarnings, seed_blockchainStats, seed_poolPayouts, seed_poolPackages } from './__seed';
import { dateNowUTCMinusDaysString, dateNowUTCToString } from '$services/utilities/dates';

export class PoolService {
	ASSETS_MANAGEMENT: AssetsManagement = new AssetsManagement();
	ASSET_DETAILS: AssetDetails = new AssetDetails();
	POOL_PACKAGES: iPoolPackagesResult = {} as iPoolPackagesResult;
	RECURRING_MODALS = new RecurringModals();

	parseWatcherInfo = async () => {
		const _accountInformation = get(accountInformation);
		if (_accountInformation.isLoggedIn) {
			return;
		}
		const url_viewKey = getParam('viewKey');
		const url_poolID = getParam('poolId');
		const url_userID = getParam('userID');
		const _PoolStore = get(PoolStore);
		_PoolStore.watcherInfo = {
			viewKey: url_viewKey || '',
			poolID: url_poolID || '',
			userID: url_userID || ''
		};
		_PoolStore.watcher = true;
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		return _PoolStore.watcherInfo;
	};

	initDefaultDateRange = async () => {
		const _PoolAllPackagesUIStore = get(PoolAllPackagesUIStore);
		_PoolAllPackagesUIStore.customStartDate = dateNowUTCMinusDaysString(90);
		_PoolAllPackagesUIStore.customEndDate = dateNowUTCToString();
		await PoolAllPackagesUIStoreUpdate(_PoolAllPackagesUIStore, { replace: true });
	};

	init = async (mount: boolean = false) => {
		const urlId = getParam('id');
		const urlView: 'workers' | 'earnings' | 'payments' = getParam('view') || 'workers';
		let _PoolStore = get(PoolStore);
		if (_PoolStore.watcher) {
			_PoolStore.selectedPackageID = _PoolStore.poolPackages?.packages?.[0]?.id || -1;
		} else {
			if (urlId) {
				_PoolStore.selectedPackageID = Number(urlId);
			}
			if (!_PoolStore.selectedPackageID && this.POOL_PACKAGES.packages.length === 1) {
				_PoolStore.selectedPackageID = this.POOL_PACKAGES.packages[0].id;
			} else if (_PoolStore.selectedPackageID < 0 && this.POOL_PACKAGES.packages.length > 1) {
				_PoolStore.selectedPackageID = 0;
			}
		}
		await PoolUIStoreUpdate({ loadingPackages: true, view: urlView }, { replace: false });
		if (_PoolStore.selectedPackageID && _PoolStore.selectedPackageID > 0) {
			_PoolStore.selectedPackage = this.POOL_PACKAGES.packages.find((i) => i.id === _PoolStore.selectedPackageID) || ({} as iPoolPackage);
			_PoolStore.mode = _PoolStore.selectedPackage.managerID ? 0 : 1;
			_PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
			const machineStats = await this.getNFTStats(_PoolStore.selectedPackageID, _PoolStore.nftStatsType);
			_PoolStore.nftStats = machineStats || ({} as iGetNFTStatsResult);
		}
		await PoolUIStoreUpdate({ loadingPackages: false, loadingAssets: true, nftStatsKey: new Date().getTime() }, { replace: false });
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		if (_PoolStore.selectedPackageID && _PoolStore.selectedPackageID > 0) {
			await this.viewInit();
		}
		await PoolUIStoreUpdate({ loadingAssets: false }, { replace: false });
	};

	poolPackages = async (purgeCache: boolean = false, init: boolean = false) => {
		await PoolUIStoreUpdate({ loadingPackages: true, loadingPackagesInit: init }, { replace: false });
		const _accountInformation = get(accountInformation);
		const _PoolStore = get(PoolStore);
		const _PoolAllPackagesUIStore = get(PoolAllPackagesUIStore);
		const payload: PoolPackagesInput = {
			fromDt: _PoolAllPackagesUIStore.customStartDate ? _PoolAllPackagesUIStore.customStartDate : undefined,
			toDt: _PoolAllPackagesUIStore.customEndDate ? _PoolAllPackagesUIStore.customEndDate : undefined,
			watcherInfo: _accountInformation.isLoggedIn
				? undefined
				: {
						viewKey: _PoolStore.watcherInfo.viewKey,
						poolID: _PoolStore.watcherInfo.poolID,
						userID: _PoolStore.watcherInfo.userID
					}
		};
		const request = await fetch.POSTJSONSILENT('poolPackages', payload, { cache: true, cacheMaxAgeSeconds: 60 * 10, forceNewCache: purgeCache });
		if (request.ok) {
			this.POOL_PACKAGES = await request.json();
			if (!isProduction) {
				this.POOL_PACKAGES.dashboard = seed_poolPackages.dashboard;
			}
			console.log('poolPackages', this.POOL_PACKAGES);
			await storeUpdate(PoolStore, { poolPackages: this.POOL_PACKAGES }, { replace: false });
			await PoolUIStoreUpdate({ loadingPackages: false, loadingPackagesInit: false }, { replace: false });
			return this.POOL_PACKAGES;
		} else {
			await PoolUIStoreUpdate({ loadingPackages: false, loadingPackagesInit: false }, { replace: false });
		}
		return undefined;
	};

	getNFTStats = async (nftID: number, type: eGetNFTStatsType) => {
		//type  None = 0 Hourly = 1 Daily = 2
		const _PoolStore = get(PoolStore);
		const payload: GetNFTStatsByGroupInput = {
			nftID: nftID,
			type: type,
			watcherInfo: _PoolStore.watcher
				? {
						viewKey: _PoolStore.watcherInfo.viewKey,
						poolID: _PoolStore.watcherInfo.poolID,
						userID: _PoolStore.watcherInfo.userID
					}
				: undefined
		};
		const request = await fetch.POSTJSONSILENT('GetNFTStatsByGroup', payload, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
		if (request.ok) {
			let machineStats: iGetNFTStatsResult = await request.json();
			// STAGE TEST
			if (!isProduction) {
				machineStats = seed_getNFTStatsByGroup;
			}
			console.log('machineStats', machineStats);
			return machineStats;
		} else {
			return undefined;
		}
	};

	viewInit = async (setURL: boolean = false, config: { tabSwitch?: boolean } = {}) => {
		const { tabSwitch = false } = config;
		const _PoolUIStore = get(PoolUIStore);
		const _PoolStore = get(PoolStore);
		if (setURL && !_PoolStore.watcher) {
			pushParams(new URLSearchParams({ view: _PoolUIStore.view.toString() }));
		}

		// _PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
		// await storeUpdate(PoolStore, _PoolStore, { replace: true });

		if (_PoolUIStore.view === 'workers') {
			await this.workersInit();
		} else if (_PoolUIStore.view === 'earnings') {
			if (tabSwitch && _PoolStore.filterCoinCode !== 'all') {
				_PoolStore.filterCoinCode = 'all';
				await storeUpdate(PoolStore, _PoolStore, { replace: true });
			}
			await this.earningsInit();
		} else if (_PoolUIStore.view === 'payments') {
			if (tabSwitch && _PoolStore.filterCoinCode !== 'all') {
				_PoolStore.filterCoinCode = 'all';
				await storeUpdate(PoolStore, _PoolStore, { replace: true });
			}
			await this.paymentsInit();
		}
	};

	workersInit = async () => {
		const _PoolStore = get(PoolStore);
		const assetsManagement = new AssetsManagement();
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		const isManager = _PoolStore.selectedPackage.managerID;
		const mode = isManager ? 0 : 1;
		const search: Partial<AssetsManagementInterfaceSearch> = { mode: mode, apiParameters: { itemPerPage: 100000, nftId: _PoolStore.selectedPackageID } };
		if (_PoolStore.watcher) {
			search.watcherInfo = {
				viewKey: _PoolStore.watcherInfo.viewKey,
				poolID: _PoolStore.watcherInfo.poolID,
				userID: _PoolStore.watcherInfo.userID
			};
		}
		_PoolStore.assets = await assetsManagement.loadAssets({ search: search });
		await PoolUIStoreUpdate({ loadingAssets: false }, { replace: false });
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
	};

	earningsInit = async () => {
		const _PoolStore = get(PoolStore);
		if (!_PoolStore.filterCoinCode) {
			_PoolStore.filterCoinCode = 'all';
			await storeUpdate(PoolStore, _PoolStore, { replace: true });
			if (!_PoolStore.filterCoinCode) {
				return;
			}
		}
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		const coinCode = _PoolStore.filterCoinCode === 'all' ? undefined : _PoolStore.filterCoinCode;
		const payload: PoolEarningsInput = {
			nftID: _PoolStore.selectedPackageID,
			coinCode: coinCode ?? '',
			watcherInfo: _PoolStore.watcher
				? {
						viewKey: _PoolStore.watcherInfo.viewKey,
						poolID: _PoolStore.watcherInfo.poolID,
						userID: _PoolStore.watcherInfo.userID
					}
				: undefined
		};
		const earningsResponse = await fetch.POSTJSON('poolEarnings', payload, {
			cache: true,
			cacheMaxAgeSeconds: 60
		});
		let earningsRes: PoolEarningsResult | undefined = undefined;
		if (earningsResponse.ok) {
			earningsRes = await earningsResponse.json();
		}
		if (!isProduction) {
			earningsRes = seed_poolEarnings;
		}
		if (!_PoolStore.watcher) {
			const coinCodes = _PoolStore.filterCoinCode === 'all' ? _PoolStore.selectedPackage?.coinCodes?.map((coin) => coin.coinCode) || [] : [_PoolStore.filterCoinCode];
			const response = await fetch.POSTJSON('blockchainStats', { coinCodes: coinCodes } as iBlockchainStatsInput, { cache: true, cacheMaxAgeSeconds: 60 });
			let res: iBlockchainStatsResult | undefined = undefined;
			if (response.ok) {
				res = await response.json();
			}
			if (!isProduction) {
				res = seed_blockchainStats;
			}
			_PoolStore.blockchainStats = res || ({} as iBlockchainStatsResult);
		}
		_PoolStore.earnings = earningsRes || ({} as PoolEarningsResult);
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		await PoolUIStoreUpdate({ loadingAssets: false, blockchainStatsKey: new Date().getTime() }, { replace: false });
	};

	paymentsInit = async () => {
		const _PoolStore = get(PoolStore);
		if (!_PoolStore.filterCoinCode) {
			_PoolStore.filterCoinCode = 'all';
			await storeUpdate(PoolStore, _PoolStore, { replace: true });
		}
		let sendCoinCode: string | undefined = undefined;
		if (_PoolStore.filterCoinCode === 'all') {
			sendCoinCode = undefined;
		} else {
			sendCoinCode = _PoolStore.filterCoinCode;
		}
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		const payload: PoolPayoutInput = {
			nftID: _PoolStore.selectedPackageID,
			coinCode: sendCoinCode,
			watcherInfo: _PoolStore.watcher
				? {
						viewKey: _PoolStore.watcherInfo.viewKey,
						poolID: _PoolStore.watcherInfo.poolID,
						userID: _PoolStore.watcherInfo.userID
					}
				: undefined
		};
		const response = await fetch.POSTJSON('poolPayout', payload, { cache: true, cacheMaxAgeSeconds: 60 });
		if (response.ok) {
			let data: iPoolPayoutResult = (await response.json()) || { payouts: [] };
			if (!isProduction) {
				data = seed_poolPayouts;
			}
			_PoolStore.payouts = data;
			await storeUpdate(PoolStore, { payouts: data }, { replace: false });
			await PoolUIStoreUpdate({ loadingAssets: false, payoutsKey: new Date().getTime() }, { replace: false });
			return data;
		}
	};

	chartReload = async () => {
		const _PoolStore = get(PoolStore);
		await PoolUIStoreUpdate({ loadingNftStats: true });
		const machineStats = await this.getNFTStats(_PoolStore.selectedPackageID, _PoolStore.nftStatsType);
		console.log('chartReload machineStats', machineStats);
		await storeUpdate(PoolStore, { nftStats: machineStats }, { replace: false });
		await PoolUIStoreUpdate({ loadingNftStats: false, nftStatsKey: new Date().getTime() });
	};

	async setPayoutsTimeRange(timeRange: '7d' | '30d' | '90d' | '180d' | 'all') {
		await PoolUIStoreUpdate({ payoutsTimeRange: timeRange }, { replace: false });
		await PoolUIStoreUpdate({ payoutsTimeRangeChangeKey: Date.now() }, { replace: false });
	}

	filterPayoutsByTimeRange(payouts: iPoolPayoutResult, timeRange: '7d' | '30d' | '90d' | '180d' | 'all'): iPoolPayoutResult {
		if (!payouts || timeRange === 'all') return payouts;
		const days = timeRange === '7d' ? 7 : timeRange === '30d' ? 30 : timeRange === '90d' ? 90 : 180;
		const candles = payouts.candles?.slice(-days) || [];

		const cutoffDate = new Date();
		cutoffDate.setDate(cutoffDate.getDate() - days);
		const cutoffTime = cutoffDate.getTime();

		const filteredPayouts =
			payouts.payouts?.filter((payout) => {
				if (!payout.transactionDate) return false;
				const payoutDate = new Date(payout.transactionDate);
				return payoutDate.getTime() >= cutoffTime;
			}) || [];

		return {
			...payouts,
			candles,
			payouts: filteredPayouts
		};
	}

	getPayoutsDateRange(timeRange: '7d' | '30d' | '90d' | '180d' | 'all'): { fromDt: string; toDt: string } {
		if (timeRange === 'all') {
			return { fromDt: '', toDt: '' };
		}
		const days = timeRange === '7d' ? 7 : timeRange === '30d' ? 30 : timeRange === '90d' ? 90 : 180;
		const today = new Date();
		const fromDate = new Date(today);
		fromDate.setDate(today.getDate() - days);
		const toDt = today.toISOString().split('T')[0];
		const fromDt = fromDate.toISOString().split('T')[0];
		return { fromDt, toDt };
	}

	openAssetDetails = async (assetID: number) => {
		this.ASSET_DETAILS.openDetailsFromThirdParty(assetID);
	};

	openAssetViewOnlyDetails = async (assetID: number) => {
		const _PoolStore = get(PoolStore);
		const asset = _PoolStore.assets?.assets?.find((i: iAccountNFTAsset) => i.id == assetID);
		const data = await this.openAssetViewOnlyDetailsData(assetID, _PoolStore.nftStatsType);
		if (data) {
			_PoolStore.assetViewOnlyStats = data;
			await storeUpdate(PoolStore, _PoolStore, { replace: false });
		}
		await PoolUIStoreUpdate(
			{ OpenAssetViewOnlyDetails: true, assetViewOnlyStatsKey: new Date().getTime(), assetViewOnlyAsset: asset, assetViewOnlyStatsType: _PoolStore.nftStatsType },
			{ replace: false }
		);
	};
	openAssetViewOnlyDetailsData = async (assetID: number, type: eGetNFTStatsType) => {
		const _PoolStore = get(PoolStore);
		const request = await fetch.POSTJSONSILENT('GetNFTStatsByGroup', { assetIDs: [assetID], type: type }, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
		if (request.ok) {
			let res: iGetNFTStatsResult = await request.json();
			if (!isProduction) {
				res = seed_getNFTStatsByGroup;
			}
			return res;
		}
	};

	exportAssets = async (type: 'workers' | 'earnings' | 'payments') => {
		const _PoolStore = get(PoolStore);
		const _PoolUIStore = get(PoolUIStore);
		let apiEndpoint = 'exportPoolPackage';
		if (type === 'earnings') {
			apiEndpoint = 'exportpoolearnings';
		} else if (type === 'payments') {
			apiEndpoint = 'exportpoolpayout';
		}

		let fromDt = _PoolUIStore.exportDateFrom || undefined;
		let toDt = _PoolUIStore.exportDateTo || undefined;

		if (type === 'payments') {
			const { fromDt: rangeFromDt, toDt: rangeToDt } = this.getPayoutsDateRange(_PoolUIStore.payoutsTimeRange);
			fromDt = rangeFromDt || undefined;
			toDt = rangeToDt || undefined;
		} else if (type !== 'workers') {
			if (!fromDt || !toDt) {
				return;
			}
		}

		const request = await fetch.POSTJSONSILENT(
			apiEndpoint,
			{ nftID: _PoolStore.selectedPackageID, responseType: _PoolUIStore.exportResponseType, fromDt: fromDt, toDt: toDt },
			{ cache: true, cacheMaxAgeSeconds: 10 }
		);
		if (request.ok) {
			const res = await request.json();
			if (_PoolUIStore.exportResponseType === eResponseType.Pdf) {
				generatePDFfromBlob(res, 'Assets');
			} else if (_PoolUIStore.exportResponseType === eResponseType.CSV) {
				generateCSVFile(res);
			} else if (_PoolUIStore.exportResponseType === eResponseType.Tab) {
				generateCSVFile(res);
			} else if (_PoolUIStore.exportResponseType === eResponseType.Excel) {
				generateExcelFile(res, 'Assets');
			}
		}
	};

	exportAssetsAssistant = async (type: 'workers' | 'earnings' | 'payments') => {
		const _PoolUIStore = get(PoolUIStore);
		_PoolUIStore.exportAssetsAssistant = true;
		_PoolUIStore.exportAssetsAssistantType = type;
		if (type === 'earnings') {
			_PoolUIStore.exportAssetsAssistantTitle = 'Export Earnings';
		} else if (type === 'payments') {
			_PoolUIStore.exportAssetsAssistantTitle = 'Export Payments';
		} else {
			_PoolUIStore.exportAssetsAssistantTitle = 'Export Workers';
		}
		await PoolUIStoreUpdate({ exportAssetsAssistant: true, exportAssetsAssistantType: type }, { replace: false });
	};
	closeExportAssetsAssistant = async () => {
		await PoolUIStoreUpdate({ exportAssetsAssistant: false, exportDateFrom: '', exportDateTo: '' }, { replace: false });
	};
	exportChartsAssistant = async () => {
		const _PoolUIStore = get(PoolUIStore);
		await PoolUIStoreUpdate({ exportChartsAssistant: true }, { replace: false });
	};
	exportCharts = async () => {
		const _PoolStore = get(PoolStore);
		const _PoolUIStore = get(PoolUIStore);
		const { fromDt, toDt } = this.getPayoutsDateRange(_PoolUIStore.payoutsTimeRange);
		const payload: PoolPayoutInput = {
			nftID: _PoolStore.selectedPackageID,
			coinCode: _PoolStore.filterCoinCode === 'all' ? '' : _PoolStore.filterCoinCode,
			fromDt: fromDt,
			toDt: toDt,
			responseType: eResponseType.CSV
		};
		const response = await fetch.POSTJSONSILENT('exportPoolPayoutChart', payload, { cache: false });
		if (response.ok) {
			const res = await response.json();
			if (_PoolUIStore.exportResponseType === eResponseType.Pdf) {
				generatePDFfromBlob(res, 'Charts');
			} else if (_PoolUIStore.exportResponseType === eResponseType.CSV) {
				generateCSVFile(res);
			}
		}
	};
	clearExportChartsAssistant = async () => {
		await PoolUIStoreUpdate({ exportChartsAssistant: false }, { replace: false });
	};

	openPackageDetails = async () => {
		await PoolUIStoreUpdate({ openPackageDetails: true }, { replace: false });
	};
	closePackageDetails = async () => {
		await PoolUIStoreUpdate({ openPackageDetails: false }, { replace: false });
	};

	addDepositWallet = async () => {
		const _permissions = get(permissions);
		if (_permissions.wallets) {
			const _accounts = get(accountsIncludingSub);
			const _PoolStore = get(PoolStore);
			const listOfAlreadyMappedWallets = _PoolStore.selectedPackage?.wallets?.map((wallet) => wallet.address);
			const _accountsList = _accounts.filter((account) => !listOfAlreadyMappedWallets.includes(account.address) && account.approveDate && !String(account.approveDate).startsWith('000'));
			await PoolUIStoreUpdate({ openAddDepositWalletWizard: true, addDepositWalletsList: _accountsList }, { replace: false });
		} else {
			this.RECURRING_MODALS.noPermissions();
		}
	};
	submitDepositWallet = async () => {
		const _PoolStore = get(PoolStore);
		const _PoolUIStore = get(PoolUIStore);
		const _accounts = get(accountsIncludingSub);
		const matchedAccount = _accounts.find((account) => account.id === _PoolUIStore.addDepositWalletAccountID);
		if (matchedAccount && matchedAccount.appID && _PoolStore.selectedPackageID && _PoolStore.selectedPackage) {
			const responsed = await fetch.POSTJSONSILENT('mapAppNftDeposit', { package: _PoolStore.selectedPackage, appID: matchedAccount?.appID }, { cache: false });
			if (responsed.ok) {
				this.RECURRING_MODALS.hellobar_success({ open: true, title: 'Deposit wallet mapped successfully' });
				await this.closeAddDepositWalletWizard();
				await this.poolPackages(true);
				await this.init();
				await getAccounts({ forceNewCache: true });
			} else {
				this.RECURRING_MODALS.hellobar_error({ open: true, title: 'Failed to map deposit wallet' });
			}
		}
	};
	closeAddDepositWalletWizard = async () => {
		await PoolUIStoreUpdate({ openAddDepositWalletWizard: false, addDepositWalletCoinCode: '', addDepositWalletAccountID: 0, addDepositWalletsList: [] }, { replace: false });
	};
}

type assetsFilters = {
	activeStatus: 'all' | 'online' | 'partial' | 'inactive';
	highRejectRate: boolean;
	highReconnects: boolean;
};

export class PoolState {
	watcherInfo: watcherInfo = {
		viewKey: '',
		poolID: '',
		userID: ''
	};
	watcher: boolean = false;
	mode: 0 | 1 = 0; // Manager = 0 / Owner = 1
	assetsFilters: assetsFilters = {
		activeStatus: 'all',
		highRejectRate: false,
		highReconnects: false
	};
	assets: iGetNFTAssetResult = {} as iGetNFTAssetResult;

	poolPackages: iPoolPackagesResult = {} as iPoolPackagesResult;
	selectedPackageID: number = -1;
	selectedPackage: iPoolPackage = {} as iPoolPackage;
	nftStats: iGetNFTStatsResult = {} as iGetNFTStatsResult;
	nftStatsType: eGetNFTStatsType = eGetNFTStatsType.Hourly;
	payouts: iPoolPayoutResult = {} as iPoolPayoutResult;
	earnings: PoolEarningsResult = {} as PoolEarningsResult;
	blockchainStats: iBlockchainStatsResult = {} as iBlockchainStatsResult;
	filterCoinCode: string = '';
	assetViewOnlyStats: iGetNFTStatsResult = {} as iGetNFTStatsResult;
}
export const PoolStore = writable<PoolState>(new PoolState());

export class PoolUIState {
	view: 'workers' | 'earnings' | 'payments' | 'manage' = 'workers';
	loadingPackages: boolean = false;
	loadingPackagesInit: boolean = false;
	loadingAssets: boolean = false;
	gridHeightPreserve: number = 0;
	loadingNftStats: boolean = false;
	nftStatsKey: number = 0;
	blockchainStatsKey: number = 0;
	payoutsKey: number = 0;

	OpenAssetViewOnlyDetails: boolean = false;
	assetViewOnlyStatsKey: number = 0;
	assetViewOnlyStatsType: eGetNFTStatsType = eGetNFTStatsType.Hourly;
	assetViewOnlyAsset: iAccountNFTAsset = {} as iAccountNFTAsset;

	exportResponseType: eResponseType = eResponseType.CSV;
	exportAssetsAssistant: boolean = false;
	exportAssetsAssistantTitle: string = 'Export Workers';
	exportAssetsAssistantType: 'workers' | 'earnings' | 'payments' = 'workers';
	exportDateFrom: string = '';
	exportDateTo: string = '';

	openPackageDetails: boolean = false;
	packageDetailsTab: string = 'Overview';

	openAddDepositWalletWizard: boolean = false;
	addDepositWalletsList: AddressBook.account[] = [];
	addDepositWalletCoinCode: string = '';
	addDepositWalletNetwork: string = '';
	addDepositWalletAccountID: number = 0;

	exportChartsAssistant: boolean = false;
	exportChartsAssistantType: 'dailyCostAll' | 'dailyCost' | 'dailyHashrate' = 'dailyCostAll';

	payoutsTimeRange: '7d' | '30d' | '90d' | '180d' | 'all' = '30d';
	payoutsTimeRangeChangeKey: number = 0;
}
export const PoolUIStore = writable<PoolUIState>(new PoolUIState());
export const PoolUIStoreUpdate = async (state: Partial<PoolUIState>, suConfig = { replace: false }): Promise<PoolUIState> => {
	await storeUpdate(PoolUIStore, state, suConfig);
	return get(PoolUIStore) as PoolUIState;
};

export class PoolUIData {
	earningsQuickViewTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Coin', id: 'coinCode' },
		{ text: 'Pending Balance', id: 'balance', customCellID: 'balance', align: 'end' },
		{
			text: '30D Earnings',
			id: 'earning30coin',
			customCellID: 'earning30coin',
			align: 'end'
		}
	];

	workersTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Worker', id: 'internalName', sortable: true },
		{ text: 'Status', id: 'activeStatus', sortable: true, maxWidth: 100 },
		{ text: 'Address', id: 'address', sortable: true, linkBindKey: 'url', dataType: 'link', clipboard: true },
		{ text: '1H Hashrate', id: 'currentHashrate', format: '~x~ ~hashratePresentation~', suffix: 'H/S', sortable: true, customCellID: 'currentHashrate' },
		{ text: '1D Hashrate', id: 'avgHashrate', format: '~x~ ~hashratePresentation~', suffix: 'H/S', sortable: true, tooltip: 'Rolling 24 hours/EST timezone' },
		{ text: 'Rejection Rate', id: 'rejectRate', sortable: true },
		{ text: 'Last Submit', customCellID: 'lastShare', id: 'lastShare', dataType: 'datetime', cellClass: 'fs80', sortable: true },
		{ text: 'Reconnects', customCellID: 'reconnects', id: 'reconnects', sortable: true }
	];

	WATCHER_workersTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Worker', id: 'internalName', sortable: true },
		{ text: 'Status', id: 'activeStatus', sortable: true, maxWidth: 100 },
		{ text: '1H Hashrate', id: 'currentHashrate', format: '~x~ ~hashratePresentation~', suffix: 'H/S', sortable: true, customCellID: 'currentHashrate' },
		{ text: '1D Hashrate', id: 'avgHashrate', format: '~x~ ~hashratePresentation~', suffix: 'H/S', sortable: true, tooltip: 'Rolling 24 hours/EST timezone' },
		{ text: 'Rejection Rate', id: 'rejectRate', sortable: true },
		{ text: 'Last Submit', customCellID: 'lastShare', id: 'lastShare', dataType: 'datetime', cellClass: 'fs80', sortable: true },
		{ text: 'Reconnects', customCellID: 'reconnects', id: 'reconnects', sortable: true }
	];

	paymentsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Date', id: 'transactionDate', dataType: 'datetime', maxWidth: 180, cellClass: 'fs90', sortable: true },
		{ text: 'Coin', id: 'coinCode', maxWidth: 150, sortable: true },
		{ text: 'Amount', id: 'coinAmount', dataType: 'numberFormatted', sortable: true },
		{ text: 'Fiat Value', prefix: '≈', id: 'fiatAmount', dataType: 'currency', sortable: true, tooltip: 'Approximate fiat value at the time of the payout' },
		{ text: 'Pool', id: 'poolTypeID', sortable: true, customCellID: 'poolTypeID' },
		{ text: 'From', id: 'fromWallet', clipboard: true, maxCharacters: 15, truncate: 'center', sortable: true, linkBindKey: 'fromWalletURL', dataType: 'link' },
		{ text: 'To', id: 'toWallet', clipboard: true, maxCharacters: 15, truncate: 'center', sortable: true, linkBindKey: 'toWalletURL', dataType: 'link' },
		{ text: 'Transaction ID', id: 'txID', clipboard: true, maxCharacters: 20, truncate: 'center', sortable: true, linkBindKey: 'txURL', dataType: 'link' }
	];

	earningsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Date', id: 'createDate', dataType: 'datetime', maxWidth: 180, cellClass: 'fs90', sortable: true },
		{ text: 'Coin', id: 'coinCode', maxWidth: 150, sortable: true },
		{ text: 'Coin Amount', id: 'coinAmount', dataType: 'numberFormatted', sortable: true },
		{ text: 'Coin Price', id: 'coinPrice', dataType: 'number', sortable: true },
		{ text: 'Fiat Value', prefix: '≈', id: 'fiatAmount', dataType: 'currency', sortable: true, tooltip: 'Approximate fiat value at the time of the payout' },
		{ text: 'Pool', id: 'poolTypeID', sortable: true, customCellID: 'poolTypeID' },
		{ text: 'Transaction ID', id: 'blockTxID', clipboard: true, maxCharacters: 20, truncate: 'center', sortable: true, linkBindKey: 'blockTxURL', dataType: 'link' }
	];

	depositWalletsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Coin', id: 'coinCode', maxWidth: 150, sortable: true, width: 100 },
		{ text: 'Address', id: 'address', sortable: true, width: 350, linkBindKey: 'url', dataType: 'link', clipboard: true },
		{ text: 'Create Date', id: 'createDate', dataType: 'date', sortable: true },
		{ text: 'Last Amount', id: 'lastAmount', dataType: 'numberFormatted', sortable: true },
		{ text: 'Last Transaction', id: 'lastTransaction', dataType: 'date', sortable: true },
		{ text: '3m Total', id: 'totalAmount3m', dataType: 'numberFormatted', sortable: true },
		{ text: '3m Transactions', id: 'totalTransactions3m', dataType: 'numberFormatted', sortable: true }
	];
}

export type PoolAllPackagesTimeRange = '7d' | '30d' | '90d' | 'all' | 'custom';
export type PoolAllPackagesTab = 'overview' | 'coins' | 'facilities' | 'miners' | 'packages';
export type PoolAllPackagesBreakdownType = 'coins' | 'algos' | 'facilities' | 'miners';

export type PoolAllPackagesTotals = {
	totalGross: number;
	totalCost: number;
	totalNet: number;
	totalKwh: number;
	marginPct: number;
	avgHashrate: number;
	unit: string;
	avgProduction: number;
	totalPackages: number;
	workers: {
		total: number;
		active: number;
		partial: number;
		down: number;
	};
};

export type PoolAllPackagesBreakdownRow = {
	name: string;
	totalGross: number;
	totalCost: number;
	totalNet: number;
	totalKwh: number;
	avgHashrate: number;
	unit: string;
	marginPct: number;
	production: number;
};

export type PoolAllPackagesPie = { labels: string[]; data: number[] };

export class PoolAllPackagesState {
	totals: PoolAllPackagesTotals = {
		totalGross: 0,
		totalCost: 0,
		totalNet: 0,
		totalKwh: 0,
		marginPct: 0,
		avgHashrate: 0,
		unit: '',
		avgProduction: 0,
		totalPackages: 0,
		workers: { total: 0, active: 0, partial: 0, down: 0 }
	};

	totalsCurrent: PoolAllPackagesTotals = {
		totalGross: 0,
		totalCost: 0,
		totalNet: 0,
		totalKwh: 0,
		marginPct: 0,
		avgHashrate: 0,
		unit: '',
		avgProduction: 0,
		totalPackages: 0,
		workers: { total: 0, active: 0, partial: 0, down: 0 }
	};

	revenueCategories: string[] = [];
	revenueSeries: number[] = [];
	costSeries: number[] = [];
	profitSeries: number[] = [];

	coins: PoolAllPackagesBreakdownRow[] = [];
	algos: PoolAllPackagesBreakdownRow[] = [];
	facilities: PoolAllPackagesBreakdownRow[] = [];
	miners: PoolAllPackagesBreakdownRow[] = [];

	revenueByCoin: PoolAllPackagesPie = { labels: [], data: [] };
	costByFacility: PoolAllPackagesPie = { labels: [], data: [] };
	costByCoin: PoolAllPackagesPie = { labels: [], data: [] };
	revenueByFacility: PoolAllPackagesPie = { labels: [], data: [] };
	productionByFacility: PoolAllPackagesPie = { labels: [], data: [] };

	packages: Array<iPoolPackage & { earning30fiat: number; statusDown: number }> = [];
}
export const PoolAllPackagesStore = writable<PoolAllPackagesState>(new PoolAllPackagesState());

export class PoolAllPackagesUIState {
	tab: PoolAllPackagesTab = 'overview';
	breakdown: PoolAllPackagesBreakdownType = 'coins';
	// timeRange: PoolAllPackagesTimeRange = '30d';
	customStartDate: string = '';
	customEndDate: string = '';
	customRangeDays: number = 90;

	timeRangeChangeKey: number = 0;
}
export const PoolAllPackagesUIStore = writable<PoolAllPackagesUIState>(new PoolAllPackagesUIState());

export const PoolAllPackagesUIStoreUpdate = async (state: Partial<PoolAllPackagesUIState>, suConfig = { replace: false }): Promise<PoolAllPackagesUIState> => {
	await storeUpdate(PoolAllPackagesUIStore, state, suConfig);
	return get(PoolAllPackagesUIStore) as PoolAllPackagesUIState;
};

export class PoolAllPackagesUIData {
	breakdownHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Name', id: 'name', sortable: true },
		{ text: 'Revenue', id: 'totalGross', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Cost', id: 'totalCost', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Net', id: 'totalNet', dataType: 'currency', sortable: true, align: 'end', customCellID: 'net' },
		{ text: 'Margin', id: 'marginPct', dataType: 'number', sortable: true, align: 'end', suffix: '%', customCellID: 'margin' },
		{ text: 'kWh', id: 'totalKwh', dataType: 'numberFormatted', sortable: true, align: 'end' },
		{ text: 'Avg Hashrate', id: 'avgHashrate', dataType: 'numberFormatted', sortable: true, align: 'end', customCellID: 'hashrate' }
	];

	breakdownFacilitiesHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Name', id: 'name', sortable: true },
		{ text: 'Production', id: 'production', dataType: 'number', sortable: true, align: 'end', suffix: '%', customCellID: 'production' },
		{ text: 'Revenue', id: 'totalGross', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Cost', id: 'totalCost', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Net', id: 'totalNet', dataType: 'currency', sortable: true, align: 'end', customCellID: 'net' },
		{ text: 'Margin', id: 'marginPct', dataType: 'number', sortable: true, align: 'end', suffix: '%', customCellID: 'margin' },
		{ text: 'kWh', id: 'totalKwh', dataType: 'numberFormatted', sortable: true, align: 'end' },
		{ text: 'Avg Hashrate', id: 'avgHashrate', dataType: 'numberFormatted', sortable: true, align: 'end', customCellID: 'hashrate' }
	];

	packagesHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Package', id: 'name', sortable: true },
		{ text: 'Facility', id: 'location', sortable: true },
		{ text: 'Algorithm', id: 'algorithm', sortable: true },
		{ text: 'Workers', id: 'countAll', dataType: 'number', sortable: true, align: 'center' },
		{ text: 'Active', id: 'countActive', dataType: 'number', sortable: true, align: 'center' },
		{ text: 'Down', id: 'statusDown', dataType: 'number', sortable: true, align: 'center', customCellID: 'down' },
		{ text: 'Hashrate', id: 'currentHashrate', dataType: 'numberFormatted', sortable: true, align: 'end', customCellID: 'hashrate' },
		{ text: '30D Earnings', id: 'earning30fiat', dataType: 'currency', sortable: true, align: 'end' }
	];
}

export class PoolAllPackagesService {
	private lastPoolPackagesRef: iPoolPackagesResult | undefined = undefined;

	clear = async () => {
		const _PoolAllPackagesUIStore = get(PoolAllPackagesUIStore);
		_PoolAllPackagesUIStore.customStartDate = '';
		_PoolAllPackagesUIStore.customEndDate = '';
		_PoolAllPackagesUIStore.customRangeDays = 90;
		await PoolAllPackagesUIStoreUpdate(_PoolAllPackagesUIStore, { replace: true });
	};

	init = async () => {
		const poolService = new PoolService();
		await poolService.poolPackages(false, false);
		await this.recompute();
	};

	private uniqueLabels<T extends { label: string }>(data: T[]): string[] {
		if (!data?.length) return [];
		const labels: string[] = [];
		const seen = new Set<string>();
		for (const item of data) {
			if (!seen.has(item.label)) {
				seen.add(item.label);
				labels.push(item.label);
			}
		}
		return labels;
	}

	private parseLabelToDate(label: string, referenceDate?: Date): Date | null {
		// Try parsing as full date first
		let date = new Date(label);
		if (!isNaN(date.getTime()) && date.getFullYear() > 2020) {
			return date;
		}

		// Handle format like "Wed Oct 01" - need to strip day of week and parse
		// Format: "DayName Month Day" -> Extract just "Month Day Year"
		const parts = label.split(' ');
		if (parts.length >= 3) {
			// Map month names to numbers
			const monthMap: Record<string, number> = {
				Jan: 0,
				Feb: 1,
				Mar: 2,
				Apr: 3,
				May: 4,
				Jun: 5,
				Jul: 6,
				Aug: 7,
				Sep: 8,
				Oct: 9,
				Nov: 10,
				Dec: 11
			};

			const monthName = parts[1];
			const day = parseInt(parts[2], 10);
			const monthNum = monthMap[monthName];

			if (monthNum !== undefined && !isNaN(day)) {
				// Try to determine year from context
				const currentYear = referenceDate ? referenceDate.getFullYear() : new Date().getFullYear();

				// Create date with current year
				date = new Date(currentYear, monthNum, day);

				// If reference date is provided and parsed date is after reference, try previous year
				if (referenceDate && date > referenceDate) {
					date = new Date(currentYear - 1, monthNum, day);
				}

				if (!isNaN(date.getTime())) {
					return date;
				}
			}
		}

		return null;
	}

	// private filterByTimeRange<T extends { label: string }>(data: T[], timeRange: PoolAllPackagesTimeRange, customStartDate?: string, customEndDate?: string): T[] {
	// 	if (!data?.length || timeRange === 'all') return data || [];

	// 	if (timeRange === 'custom' && customStartDate && customEndDate) {
	// 		const start = new Date(customStartDate);
	// 		const end = new Date(customEndDate);
	// 		start.setHours(0, 0, 0, 0);
	// 		end.setHours(23, 59, 59, 999);

	// 		const labels = this.uniqueLabels(data);
	// 		const filteredLabels = new Set<string>();

	// 		// Parse all labels with proper year context
	// 		const debugInfo: any[] = [];
	// 		for (const label of labels) {
	// 			// Try to parse with end date as reference (most recent data point)
	// 			let itemDate = this.parseLabelToDate(label, end);

	// 			if (itemDate) {
	// 				// Normalize to start of day for comparison
	// 				itemDate.setHours(0, 0, 0, 0);

	// 				const isInRange = itemDate >= start && itemDate <= end;
	// 				if (debugInfo.length < 5) {
	// 					debugInfo.push({ label, parsed: itemDate.toISOString(), isInRange });
	// 				}

	// 				if (isInRange) {
	// 					filteredLabels.add(label);
	// 				}
	// 			} else {
	// 				if (debugInfo.length < 5) {
	// 					debugInfo.push({ label, parsed: null, error: 'Failed to parse' });
	// 				}
	// 			}
	// 		}

	// 		console.log('Custom date filter:', {
	// 			start: start.toISOString(),
	// 			end: end.toISOString(),
	// 			totalLabels: labels.length,
	// 			filteredCount: filteredLabels.size,
	// 			debugSamples: debugInfo,
	// 			filteredSamples: Array.from(filteredLabels).slice(0, 5)
	// 		});

	// 		return data.filter((d) => filteredLabels.has(d.label));
	// 	}

	// 	const labels = this.uniqueLabels(data);
	// 	const days = timeRange === '7d' ? 7 : timeRange === '30d' ? 30 : 90;
	// 	const keep = new Set(labels.slice(-days));
	// 	return data.filter((d) => keep.has(d.label));
	// }

	private sumTotals(data: iPoolPackagesDashboardRevenue[]): { gross: number; cost: number; net: number; kwh: number; avgHashrate: number; unit: string } {
		const agg = data.reduce(
			(acc, item) => {
				acc.gross += item.totalFiatGross || 0;
				acc.cost += item.totalFiatCost || 0;
				acc.net += item.totalFiatNET || 0;
				acc.kwh += item.kwUsed || 0;
				acc.avgHashrateSum += item.avghashrate || 0;
				acc.count++;
				acc.unit = item.unit || acc.unit;
				return acc;
			},
			{ gross: 0, cost: 0, net: 0, kwh: 0, avgHashrateSum: 0, count: 0, unit: '' }
		);
		return {
			gross: agg.gross,
			cost: agg.cost,
			net: agg.net,
			kwh: agg.kwh,
			avgHashrate: agg.count ? agg.avgHashrateSum / agg.count : 0,
			unit: agg.unit
		};
	}

	private calculateAvgProduction<T extends { production?: number }>(data: T[]): number {
		if (!data || data.length === 0) return 0;
		const totalProduction = data.reduce((sum, item) => sum + (item.production || 0), 0);
		return totalProduction / data.length;
	}

	private aggregateBreakdown<T extends { name: string; totalFiatGross: number; totalFiatCost: number; totalFiatNET: number; kwUsed: number; avghashrate: number; unit: string; production: number }>(
		data: T[]
	): PoolAllPackagesBreakdownRow[] {
		const grouped = data.reduce(
			(acc, item) => {
				const name = item.name || 'Unknown';
				if (!acc[name]) {
					acc[name] = { name, totalGross: 0, totalCost: 0, totalNet: 0, totalKwh: 0, avgHashrate: 0, production: 0, count: 0, unit: item.unit || '' };
				}
				acc[name].totalGross += item.totalFiatGross || 0;
				acc[name].totalCost += item.totalFiatCost || 0;
				acc[name].totalNet += item.totalFiatNET || 0;
				acc[name].totalKwh += item.kwUsed || 0;
				acc[name].avgHashrate += item.avghashrate || 0;
				acc[name].production += item.production || 0;
				acc[name].count++;
				return acc;
			},
			{} as Record<string, { name: string; totalGross: number; totalCost: number; totalNet: number; totalKwh: number; avgHashrate: number; production: number; count: number; unit: string }>
		);

		return Object.values(grouped)
			.map((g) => ({
				name: g.name,
				totalGross: g.totalGross,
				totalCost: g.totalCost,
				totalNet: g.totalNet,
				totalKwh: g.totalKwh,
				avgHashrate: g.count ? g.avgHashrate / g.count : 0,
				unit: g.unit,
				marginPct: g.totalGross ? (g.totalNet / g.totalGross) * 100 : 0,
				production: g.count ? g.production / g.count : 0
			}))
			.sort((a, b) => b.totalGross - a.totalGross);
	}

	private buildRevenueSeries(data: iPoolPackagesDashboardRevenue[]): { categories: string[]; revenueSeries: number[]; costSeries: number[]; profitSeries: number[] } {
		const categories = this.uniqueLabels(data);
		const grossByLabel: Record<string, number> = {};
		const costByLabel: Record<string, number> = {};
		const netByLabel: Record<string, number> = {};
		for (const label of categories) {
			grossByLabel[label] = 0;
			costByLabel[label] = 0;
			netByLabel[label] = 0;
		}
		for (const item of data) {
			grossByLabel[item.label] += item.totalFiatGross || 0;
			costByLabel[item.label] += item.totalFiatCost || 0;
			netByLabel[item.label] += item.totalFiatNET || 0;
		}
		return {
			categories,
			revenueSeries: categories.map((l) => grossByLabel[l]),
			costSeries: categories.map((l) => costByLabel[l]),
			profitSeries: categories.map((l) => netByLabel[l])
		};
	}

	private toPie(breakdown: PoolAllPackagesBreakdownRow[], key: 'totalGross' | 'totalCost' | 'production', top = 6): PoolAllPackagesPie {
		const sorted = [...breakdown].sort((a, b) => b[key] - a[key]);
		const head = sorted.slice(0, top);
		const tail = sorted.slice(top);
		const tailSum = tail.reduce((acc, i) => acc + (i[key] || 0), 0);
		const labels = head.map((i) => i.name);
		const data = head.map((i) => {
			const value = i[key] || 0;
			return key === 'production' ? Math.round(value) : value;
		});
		if (tailSum > 0) {
			labels.push('Others');
			data.push(key === 'production' ? Math.round(tailSum) : tailSum);
		}
		return { labels, data };
	}

	// async setTimeRange(timeRange: PoolAllPackagesTimeRange) {
	// 	await PoolAllPackagesUIStoreUpdate({ timeRange }, { replace: false });
	// 	await this.recompute();
	// 	await PoolAllPackagesUIStoreUpdate({ timeRangeChangeKey: Date.now() }, { replace: false });
	// }

	// async setCustomDateRange(startDate: string, endDate: string) {
	// 	console.log('setCustomDateRange called with:', { startDate, endDate });
	// 	await PoolAllPackagesUIStoreUpdate({ timeRange: 'custom', customStartDate: startDate, customEndDate: endDate }, { replace: false });
	// 	await this.recompute();
	// 	await PoolAllPackagesUIStoreUpdate({ timeRangeChangeKey: Date.now() }, { replace: false });
	// }

	async setTab(tab: PoolAllPackagesTab) {
		await PoolAllPackagesUIStoreUpdate({ tab }, { replace: false });
	}

	async setBreakdown(breakdown: PoolAllPackagesBreakdownType) {
		await PoolAllPackagesUIStoreUpdate({ breakdown }, { replace: false });
	}

	async recompute() {
		const poolPackages = get(PoolStore).poolPackages;
		if (poolPackages && this.lastPoolPackagesRef !== poolPackages) {
			this.lastPoolPackagesRef = poolPackages;
		}
		const ui = get(PoolAllPackagesUIStore);
		const dashboard = poolPackages?.dashboard;
		const packages = poolPackages?.packages || [];

		if (!dashboard) {
			await storeUpdate(PoolAllPackagesStore, new PoolAllPackagesState(), { replace: true });
			return;
		}
		debugger;
		const allRevenue = dashboard.revenue || [];
		const filteredRevenue = this.filterByTimeRange(allRevenue, ui.timeRange, ui.customStartDate, ui.customEndDate);
		const filteredCoins = this.filterByTimeRange(dashboard.coins || [], ui.timeRange, ui.customStartDate, ui.customEndDate);
		const filteredAlgos = this.filterByTimeRange(dashboard.algos || [], ui.timeRange, ui.customStartDate, ui.customEndDate);
		const filteredFacilities = this.filterByTimeRange(dashboard.facilities || [], ui.timeRange, ui.customStartDate, ui.customEndDate);
		const filteredMiners = this.filterByTimeRange(dashboard.miners || [], ui.timeRange, ui.customStartDate, ui.customEndDate);

		const currentTotalsAgg = this.sumTotals(allRevenue);
		const currentMarginPct = currentTotalsAgg.gross ? (currentTotalsAgg.net / currentTotalsAgg.gross) * 100 : 0;
		const currentAvgProduction = this.calculateAvgProduction(dashboard.facilities || []);

		const totalsAgg = this.sumTotals(filteredRevenue);
		const marginPct = totalsAgg.gross ? (totalsAgg.net / totalsAgg.gross) * 100 : 0;
		const avgProduction = this.calculateAvgProduction(filteredFacilities);

		const workers = packages.reduce(
			(acc, p) => {
				acc.total += p.countAll || 0;
				acc.active += p.countActive || 0;
				acc.partial += p.countPartial || 0;
				return acc;
			},
			{ total: 0, active: 0, partial: 0 }
		);
		const down = Math.max(0, workers.total - workers.active - workers.partial);

		const coins = this.aggregateBreakdown(filteredCoins);
		const algos = this.aggregateBreakdown(filteredAlgos);
		const facilities = this.aggregateBreakdown(filteredFacilities);
		const miners = this.aggregateBreakdown(filteredMiners);

		const revenueSeries = this.buildRevenueSeries(filteredRevenue);

		const packagesDecorated = packages.map((pkg) => {
			const earning30fiat = pkg.coinCodes?.reduce((acc, c) => acc + (c.earning30fiat || 0), 0) || 0;
			const statusDown = Math.max(0, (pkg.countAll || 0) - (pkg.countActive || 0) - (pkg.countPartial || 0));
			return { ...pkg, earning30fiat, statusDown };
		});

		const next = new PoolAllPackagesState();
		next.totals = {
			totalGross: totalsAgg.gross,
			totalCost: totalsAgg.cost,
			totalNet: totalsAgg.net,
			totalKwh: totalsAgg.kwh,
			marginPct,
			avgHashrate: totalsAgg.avgHashrate,
			unit: totalsAgg.unit,
			avgProduction: avgProduction,
			totalPackages: packages.length,
			workers: { total: workers.total, active: workers.active, partial: workers.partial, down }
		};
		next.totalsCurrent = {
			totalGross: currentTotalsAgg.gross,
			totalCost: currentTotalsAgg.cost,
			totalNet: currentTotalsAgg.net,
			totalKwh: currentTotalsAgg.kwh,
			marginPct: currentMarginPct,
			avgHashrate: currentTotalsAgg.avgHashrate,
			unit: currentTotalsAgg.unit,
			avgProduction: currentAvgProduction,
			totalPackages: packages.length,
			workers: { total: workers.total, active: workers.active, partial: workers.partial, down }
		};
		next.revenueCategories = revenueSeries.categories;
		next.revenueSeries = revenueSeries.revenueSeries;
		next.costSeries = revenueSeries.costSeries;
		next.profitSeries = revenueSeries.profitSeries;
		next.coins = coins;
		next.algos = algos;
		next.facilities = facilities;
		next.miners = miners;
		next.revenueByCoin = this.toPie(coins, 'totalGross', 6);
		next.costByFacility = this.toPie(facilities, 'totalCost', 6);
		next.costByCoin = this.toPie(coins, 'totalCost', 6);
		next.revenueByFacility = this.toPie(facilities, 'totalGross', 6);
		next.productionByFacility = this.toPie(facilities, 'production', 6);
		next.packages = packagesDecorated;

		await storeUpdate(PoolAllPackagesStore, next, { replace: true });
	}
}
