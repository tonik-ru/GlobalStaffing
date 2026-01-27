import { eAppLockType, eGetNFTStatsType, eResponseType, eStatus, ePowerType } from '$lib/services/misc/types';
import { accountsIncludingSub, storeUpdate, accountInformation } from '$services/utilities/stores';
import { get, writable } from 'svelte/store';
import { AssetsManagement, AssetsManagementInterface, AssetsManagementInterfaceSearch, AssetDetails } from '../Assets/services';
import fetch, { purgeCacheByEndpoint } from '$services/utilities/fetch';
import { generateCSVFile, generateExcelFile, generatePDFfromBlob, isProduction } from '$services/utilities/general';
import { deleteParams, getParam, pushParams } from '$services/utilities/urls';
import { permissions } from '$services/utilities/permissions';
import { RecurringModals } from '$components/modals/recurringModals';
import { getAccounts } from '$components/Dashboard/services';
import { seed_getNFTStatsByGroup, seed_poolEarnings, seed_blockchainStats, seed_poolPayouts, seed_poolPackages } from './__seed';
import { dateNowNoTimeUTCMinusDaysString, dateNowNoTimeUTCToString } from '$services/utilities/dates';
import { goto } from '$app/navigation';

export class PoolService {
	ASSETS_MANAGEMENT: AssetsManagement = new AssetsManagement();
	ASSET_DETAILS: AssetDetails = new AssetDetails();
	POOL_PACKAGES: iPoolPackagesResult = {} as iPoolPackagesResult;
	RECURRING_MODALS = new RecurringModals();

	parseWatcherInfo = async () => {
		const url_viewKey = getParam('viewKey');
		const url_poolID = getParam('poolId');
		const url_userID = getParam('userID');
		const _PoolStore = get(PoolStore);
		_PoolStore.watcherInfo = {
			viewKey: url_viewKey || '',
			poolID: url_poolID || '',
			userID: url_userID || ''
		};
		if (_PoolStore.watcherInfo.viewKey && _PoolStore.watcherInfo.poolID && _PoolStore.watcherInfo.userID) {
			_PoolStore.watcher = true;
		} else {
			_PoolStore.watcher = false;
		}
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		return _PoolStore.watcher;
	};

	initDefaultDateRange = async () => {
		const _PoolAllPackagesUIStore = get(PoolAllPackagesUIStore);
		_PoolAllPackagesUIStore.customStartDate = dateNowNoTimeUTCMinusDaysString(90);
		_PoolAllPackagesUIStore.customEndDate = dateNowNoTimeUTCToString();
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
			if (!_PoolStore.selectedPackageID && _PoolStore.poolPackages?.packages?.length === 1) {
				_PoolStore.selectedPackageID = _PoolStore.poolPackages?.packages?.[0]?.id || -1;
			} else if (_PoolStore.selectedPackageID < 0 && Array.isArray(_PoolStore.poolPackages?.packages) && _PoolStore.poolPackages?.packages?.length > 1) {
				_PoolStore.selectedPackageID = 0;
			}
		}
		await PoolUIStoreUpdate({ loadingPackages: true, view: urlView }, { replace: false });
		if (_PoolStore.selectedPackageID && _PoolStore.selectedPackageID > 0) {
			_PoolStore.selectedPackage = _PoolStore.poolPackages?.packages?.find((i) => i.id === _PoolStore.selectedPackageID) || ({} as iPoolPackage);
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
			clientID: _PoolAllPackagesUIStore.selectedClientID === 0 ? undefined : _PoolAllPackagesUIStore.selectedClientID,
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
				this.POOL_PACKAGES = seed_poolPackages;
			}
			console.log('poolPackages', this.POOL_PACKAGES);
			await storeUpdate(PoolStore, { poolPackages: this.POOL_PACKAGES }, { replace: false });
			if (init) {
				await this.buildClientItems();
			}
			await PoolUIStoreUpdate({ loadingPackages: false, loadingPackagesInit: false }, { replace: false });
			return this.POOL_PACKAGES;
		} else {
			const res = await request.json();
			if (_PoolStore.watcher && Array.isArray(res) && res[0]?.Value === 'Not allowed') {
				goto('/');
			}
			await PoolUIStoreUpdate({ loadingPackages: false, loadingPackagesInit: false }, { replace: false });
		}
		return undefined;
	};

	buildClientItems = async () => {
		const packages = this.POOL_PACKAGES?.packages || [];
		const clientMap = new Map<number, string>();
		for (const pkg of packages) {
			if (pkg.clientID && !clientMap.has(pkg.clientID)) {
				clientMap.set(pkg.clientID, pkg.clientNamte || `Client ${pkg.clientID}`);
			}
		}
		const items: ClientDropdownItem[] = [{ text: 'All Clients', value: 0 }];
		clientMap.forEach((name, id) => {
			items.push({ text: name, value: id });
		});
		await PoolAllPackagesUIStoreUpdate({ clientItems: items }, { replace: false });
	};

	selectClient = async (clientID: number) => {
		await PoolAllPackagesUIStoreUpdate({ selectedClientID: clientID }, { replace: false });
		await this.poolPackages(true, false);
		await this.init();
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
		const search: Partial<AssetsManagementInterfaceSearch> = { mode: mode, apiParameters: { itemPerPage: 100000, nftId: _PoolStore.selectedPackageID, workerStats: true } };
		if (_PoolStore.watcher) {
			search.watcherInfo = {
				viewKey: _PoolStore.watcherInfo.viewKey,
				poolID: _PoolStore.watcherInfo.poolID,
				userID: _PoolStore.watcherInfo.userID
			};
		}
		_PoolStore.assets = await assetsManagement.loadAssets({ search: search });
		_PoolStore.mode = mode;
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
		const { fromDt, toDt } = this.getEarningsDateRange();
		const payload: PoolEarningsInput = {
			nftID: _PoolStore.selectedPackageID,
			coinCode: coinCode ?? '',
			fromDt,
			toDt,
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
			const { fromDt, toDt } = this.getEarningsDateRange();
			const response = await fetch.POSTJSON('blockchainStats', { coinCodes: coinCodes, fromDt, toDt }, { cache: true, cacheMaxAgeSeconds: 60 });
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
		const { fromDt, toDt } = this.getPayoutsDateRange();
		const payload: PoolPayoutInput = {
			nftID: _PoolStore.selectedPackageID,
			coinCode: sendCoinCode,
			fromDt,
			toDt,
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

	async setPayoutsTimeRange() {
		await PoolUIStoreUpdate({ payoutsTimeRangeChangeKey: Date.now() }, { replace: false });
		await this.paymentsInit();
	}

	async setEarningsTimeRange() {
		await this.earningsInit();
	}

	getEarningsDateRange(): { fromDt: string; toDt: string } {
		const _PoolUIStore = get(PoolUIStore);
		if (_PoolUIStore.earningsIsCustomSelected && _PoolUIStore.earningsCustomStartDate && _PoolUIStore.earningsCustomEndDate) {
			const startDate = this.parsePayoutsDate(_PoolUIStore.earningsCustomStartDate);
			const endDate = this.parsePayoutsDate(_PoolUIStore.earningsCustomEndDate);
			const fromDt = startDate.toISOString().split('T')[0];
			const toDt = endDate.toISOString().split('T')[0];
			return { fromDt, toDt };
		}
		const days = _PoolUIStore.earningsCustomRangeDays || 90;
		const today = new Date();
		const fromDate = new Date(today);
		fromDate.setDate(today.getDate() - days);
		const toDt = today.toISOString().split('T')[0];
		const fromDt = fromDate.toISOString().split('T')[0];
		return { fromDt, toDt };
	}

	filterPayoutsByTimeRange(payouts: iPoolPayoutResult): iPoolPayoutResult {
		if (!payouts) return payouts;
		const _PoolUIStore = get(PoolUIStore);
		const days = _PoolUIStore.payoutsCustomRangeDays || 90;
		if (_PoolUIStore.payoutsIsCustomSelected && _PoolUIStore.payoutsCustomStartDate && _PoolUIStore.payoutsCustomEndDate) {
			const startDate = this.parsePayoutsDate(_PoolUIStore.payoutsCustomStartDate);
			const endDate = this.parsePayoutsDate(_PoolUIStore.payoutsCustomEndDate);
			endDate.setHours(23, 59, 59, 999);
			const filteredCandles =
				payouts.candles?.filter((candle) => {
					const candleDate = new Date(candle.label);
					return candleDate >= startDate && candleDate <= endDate;
				}) || [];
			const filteredPayouts =
				payouts.payouts?.filter((payout) => {
					if (!payout.transactionDate) return false;
					const payoutDate = new Date(payout.transactionDate);
					return payoutDate >= startDate && payoutDate <= endDate;
				}) || [];
			return { ...payouts, candles: filteredCandles, payouts: filteredPayouts };
		}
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
		return { ...payouts, candles, payouts: filteredPayouts };
	}

	private parsePayoutsDate(dateStr: string): Date {
		if (!dateStr || typeof dateStr !== 'string') return new Date();
		if (dateStr.includes('/')) {
			const parts = dateStr.split('/');
			return new Date(Number(parts[2]), Number(parts[0]) - 1, Number(parts[1]));
		}
		return new Date(dateStr);
	}

	getPayoutsDateRange(): { fromDt: string; toDt: string } {
		const _PoolUIStore = get(PoolUIStore);
		if (_PoolUIStore.payoutsIsCustomSelected && _PoolUIStore.payoutsCustomStartDate && _PoolUIStore.payoutsCustomEndDate) {
			const startDate = this.parsePayoutsDate(_PoolUIStore.payoutsCustomStartDate);
			const endDate = this.parsePayoutsDate(_PoolUIStore.payoutsCustomEndDate);
			const fromDt = startDate.toISOString().split('T')[0];
			const toDt = endDate.toISOString().split('T')[0];
			return { fromDt, toDt };
		}
		const days = _PoolUIStore.payoutsCustomRangeDays || 90;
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

	getPoolPayoutOrigin = async (item: iPoolPayout) => {
		const _PoolStore = get(PoolStore);
		const txID = item.txID;
		_PoolStore.payoutOriginShow = true;
		_PoolStore.payoutOriginLoading = true;
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		const request = await fetch.POSTJSONSILENT('getPoolPayoutOrigin', { nftID: _PoolStore.selectedPackageID, txID: txID }, { cache: true, cacheMaxAgeSeconds: 60 });
		if (request.ok) {
			const res: getPoolPayoutOrigin = await request.json();
			_PoolStore.payoutOriginData = res;
			_PoolStore.payoutOriginShow = true;
			_PoolStore.payoutOriginLoading = false;
			await storeUpdate(PoolStore, _PoolStore, { replace: true });
			return res;
		} else {
			_PoolStore.payoutOriginShow = false;
			_PoolStore.payoutOriginLoading = false;
			await storeUpdate(PoolStore, _PoolStore, { replace: true });
			return {} as getPoolPayoutOrigin;
		}
	};

	closePayoutOrigin = async () => {
		await storeUpdate(PoolStore, { payoutOriginShow: false, payoutOriginData: {} as getPoolPayoutOrigin }, { replace: false });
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
			const { fromDt: rangeFromDt, toDt: rangeToDt } = this.getPayoutsDateRange();
			fromDt = rangeFromDt || undefined;
			toDt = rangeToDt || undefined;
		} else if (type === 'earnings') {
			const { fromDt: rangeFromDt, toDt: rangeToDt } = this.getEarningsDateRange();
			fromDt = rangeFromDt || undefined;
			toDt = rangeToDt || undefined;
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
		const { fromDt, toDt } = this.getPayoutsDateRange();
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

	payoutOriginShow: boolean = false;
	payoutOriginLoading: boolean = false;
	payoutOriginData: getPoolPayoutOrigin = {} as getPoolPayoutOrigin;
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
	payoutsCustomStartDate: string = '';
	payoutsCustomEndDate: string = '';
	payoutsCustomRangeDays: number = 90;
	payoutsIsCustomSelected: boolean = false;

	earningsCustomStartDate: string = '';
	earningsCustomEndDate: string = '';
	earningsCustomRangeDays: number = 90;
	earningsIsCustomSelected: boolean = false;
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
		{ text: 'Address', id: 'address', sortable: true },
		{ text: 'Current Hashrate', id: 'currentHashrate', format: '~x~ ~hashratePresentation~', suffix: 'H/S', sortable: true, customCellID: 'currentHashrate' },
		{ text: '1D Hashrate', id: 'avgHashrate', format: '~x~ ~hashratePresentation~', suffix: 'H/S', sortable: true, tooltip: 'Rolling 24 hours/EST timezone' },
		{ text: 'Uptime', id: 'upTime', sortable: true },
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
		{ text: 'From', id: 'fromWallet', clipboard: true, maxCharacters: 15, truncate: 'center', sortable: true, linkBindKey: 'fromWalletURL', dataType: 'link', cellClass: 'fs80' },
		{ text: 'To', id: 'toWallet', clipboard: true, maxCharacters: 15, truncate: 'center', sortable: true, linkBindKey: 'toWalletURL', dataType: 'link', cellClass: 'fs80' },
		{ text: 'Transaction ID', id: 'txID', clipboard: true, maxCharacters: 20, truncate: 'center', sortable: true, linkBindKey: 'txURL', dataType: 'link', cellClass: 'fs80' }
	];

	earningsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Date', id: 'createDate', dataType: 'datetime', maxWidth: 180, cellClass: 'fs90', sortable: true },
		{ text: 'Coin', id: 'coinCode', maxWidth: 150, sortable: true },
		{ text: 'Coin Amount', id: 'coinAmount', dataType: 'numberFormatted', sortable: true },
		{ text: 'Coin Price', id: 'coinPrice', dataType: 'number', sortable: true },
		{ text: 'Fiat Value', prefix: '≈', id: 'fiatAmount', dataType: 'currency', sortable: true, tooltip: 'Approximate fiat value at the time of the payout' },
		{ text: 'Pool', id: 'poolTypeID', sortable: true, customCellID: 'poolTypeID' },
		{ text: 'Transaction ID', id: 'blockTxID', clipboard: true, maxCharacters: 20, truncate: 'center', sortable: true, linkBindKey: 'blockTxURL', dataType: 'link', cellClass: 'fs80' }
	];

	depositWalletsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Coin', id: 'coinCode', maxWidth: 150, sortable: true, width: 100 },
		{ text: 'Address', id: 'address', sortable: true, width: 350, linkBindKey: 'url', dataType: 'link', clipboard: true, cellClass: 'fs80' },
		{ text: 'Create Date', id: 'createDate', dataType: 'date', sortable: true },
		{ text: 'Last Amount', id: 'lastAmount', dataType: 'numberFormatted', sortable: true },
		{ text: 'Last Transaction', id: 'lastTransaction', dataType: 'date', sortable: true },
		{ text: '3m Total', id: 'totalAmount3m', dataType: 'numberFormatted', sortable: true },
		{ text: '3m Transactions', id: 'totalTransactions3m', dataType: 'numberFormatted', sortable: true }
	];
}

export type PoolAllPackagesTab = 'overview' | 'coins' | 'facilities' | 'miners' | 'packages';
export type PoolAllPackagesBreakdownType = 'coins' | 'algos' | 'facilities' | 'miners';

export type PoolAllPackagesTotals = {
	totalGross: number;
	totalCost: number;
	totalNet: number;
	totalKwh: number;
	marginPct: number;
	avgHashrate: number;
	currentHashrate: number;
	unit: PoolAllPackagesUnit;
	hashrateUnit?: PoolAllPackagesUnit;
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
	avgWorkingMiners: number;
	avgUptime: number;
	totalGross: number;
	totalCost: number;
	totalNet: number;
	totalKwh: number;
	avgHashrate: number;
	unit: PoolAllPackagesUnit;
	hashrateUnit?: PoolAllPackagesUnit;
	marginPct: number;
	production: number;
};

export type PoolAllPackagesPie = { labels: string[]; data: number[] };

export type FacilityUptime = { name: string; upTime: number };

export type CoinChartData = {
	name: string;
	unit: string;
	dm: string;
	coinPerU: number[];
	categories: string[];
	difficulty: number[];
	totalFiatGross: number[];
	expectCoinPerU: number[];
};

export type FacilityChartData = {
	name: string;
	categories: string[];
	activeMiners: number[];
	totalMiners: number[];
	downMiners: number[];
};

export type ConsolidatedFacilityChartData = {
	categories: string[];
	series: Record<string, number[]>;
	borderColors: string[];
};

export type AlgoChartData = {
	name: string;
	dm: string;
	categories: string[];
	series: Record<string, number[]>;
};

export type ChartDisplayData = {
	series: Record<string, number[]> | number[];
	label: string;
	color: string[];
	total: number;
};

export class PoolAllPackagesState {
	totals: PoolAllPackagesTotals = {
		totalGross: 0,
		totalCost: 0,
		totalNet: 0,
		totalKwh: 0,
		marginPct: 0,
		avgHashrate: 0,
		currentHashrate: 0,
		unit: '' as PoolAllPackagesUnit,
		hashrateUnit: '' as PoolAllPackagesUnit,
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
		currentHashrate: 0,
		unit: '' as PoolAllPackagesUnit,
		hashrateUnit: '' as PoolAllPackagesUnit,
		avgProduction: 0,
		totalPackages: 0,
		workers: { total: 0, active: 0, partial: 0, down: 0 }
	};

	revenueCategories: string[] = [];
	revenueSeries: number[] = [];
	costSeries: number[] = [];
	profitSeries: number[] = [];
	ma7fiatSeries: number[] = [];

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

	// Computed chart data
	facilitiesByUptime: FacilityUptime[] = [];
	bestFacility: FacilityUptime | null = null;
	worstFacility: FacilityUptime | null = null;
	bestAlgo: PoolAllPackagesBreakdownRow | null = null;
	worstAlgo: PoolAllPackagesBreakdownRow | null = null;
	bestMiner: PoolAllPackagesBreakdownRow | null = null;
	worstMiner: PoolAllPackagesBreakdownRow | null = null;
	coinCharts: CoinChartData[] = [];
	facilityCharts: FacilityChartData[] = [];
	algoCharts: AlgoChartData[] = [];
}
export const PoolAllPackagesStore = writable<PoolAllPackagesState>(new PoolAllPackagesState());

export type PoolAllPackagesChartType = 'revenue' | 'cost' | 'profit';

export type ClientDropdownItem = { text: string; value: number };

export class PoolAllPackagesUIState {
	tab: PoolAllPackagesTab = 'overview';
	breakdown: PoolAllPackagesBreakdownType = 'coins';
	customStartDate: string = '';
	customEndDate: string = '';
	customRangeDays: number = 90;
	isCustomSelected: boolean = false;

	timeRangeChangeKey: number = 0;

	chartType: PoolAllPackagesChartType = 'revenue';
	showDifficultyType: 1 | 2 = 1;
	facilityChartType: 'percentage' | 'active' | 'down' = 'percentage';
	activeTab: 'coins' | 'algos' | 'facilities' | 'miners' | 'packages' | 'manage' = 'coins';

	selectedClientID: number = 0;
	clientItems: ClientDropdownItem[] = [];
}
export const PoolAllPackagesUIStore = writable<PoolAllPackagesUIState>(new PoolAllPackagesUIState());

export const PoolAllPackagesUIStoreUpdate = async (state: Partial<PoolAllPackagesUIState>, suConfig = { replace: false }): Promise<PoolAllPackagesUIState> => {
	await storeUpdate(PoolAllPackagesUIStore, state, suConfig);
	return get(PoolAllPackagesUIStore) as PoolAllPackagesUIState;
};

export class PoolAllPackagesManageState {
	editModalOpen: boolean = false;
	editPackage: iPoolPackage | undefined = undefined;
	editName: string = '';
	editLocationID: number = 0;
	editCostAdmin: number = 0;
	editCostRemote: number = 0;
	editCostOnsite: number = 0;
	editCostHost: number = 0;
	locations: iAccountNFTLocation[] = [];
	locationsLoaded: boolean = false;
	loading: boolean = false;
	saving: boolean = false;
	editLocationModalOpen: boolean = false;
	editLocation: iAccountNFTLocation | undefined = undefined;
	editLocationName: string = '';
	editLocationCompany: string = '';
	editLocationContactName: string = '';
	editLocationPhone: string = '';
	editLocationAddress1: string = '';
	editLocationAddress2: string = '';
	editLocationCity: string = '';
	editLocationState: string = '';
	editLocationZip: string = '';
	editLocationCountry: string = '';
	editLocationPowerType: ePowerType = ePowerType.None;
	savingLocation: boolean = false;
}
export const PoolAllPackagesManageStore = writable<PoolAllPackagesManageState>(new PoolAllPackagesManageState());

export class PoolAllPackagesManageService {
	loadLocations = async () => {
		await storeUpdate(PoolAllPackagesManageStore, { loading: true });
		const response = await fetch.POSTJSONSILENT('getNFTLocations', {}, {cache: true, cacheMaxAgeSeconds: 60 * 3});
		let res: iAccountNFTLocation[] = [];
		if (response.ok) {
			res = await response.json();
		}
		await storeUpdate(PoolAllPackagesManageStore, { locations: res, locationsLoaded: true, loading: false });
		return res;
	};

	openEditModal = async (pkg: iPoolPackage) => {
		await this.loadLocations();
		const state = new PoolAllPackagesManageState();
		state.editModalOpen = true;
		state.editPackage = pkg;
		state.editName = pkg.name || '';
		state.editLocationID = pkg.locationID || 0;
		state.editCostAdmin = pkg.locationCostAdmin || 0;
		state.editCostRemote = pkg.locationCostRemote || 0;
		state.editCostOnsite = pkg.locationCostOnsite || 0;
		state.editCostHost = pkg.locationCostHost || 0;
		state.locations = get(PoolAllPackagesManageStore).locations;
		await storeUpdate(PoolAllPackagesManageStore, state, { replace: true });
	};

	closeEditModal = async () => {
		await storeUpdate(PoolAllPackagesManageStore, new PoolAllPackagesManageState(), { replace: true });
	};

	savePackage = async (location?: iPoolPackage) => {
		if (!location) {
			throw new Error('Location is required');
		}
		await storeUpdate(PoolAllPackagesManageStore, { saving: true });
		const payload = { ...location, status: eStatus.Updated };
		const response = await fetch.POSTJSONSILENT('saveNFTPoolPackage', payload);
		await storeUpdate(PoolAllPackagesManageStore, { saving: false });

		if (response.ok) {
			await this.closeEditModal();
			const poolAllPackagesService = new PoolAllPackagesService();
			await poolAllPackagesService.init();
			return true;
		}
		return false;
	};

	openEditLocationModal = async (location: iAccountNFTLocation) => {
		const state = get(PoolAllPackagesManageStore);
		state.editLocationModalOpen = true;
		state.editLocation = location;
		state.editLocationName = location.name || '';
		state.editLocationCompany = location.company || '';
		state.editLocationContactName = location.contactName || '';
		state.editLocationPhone = location.phone || '';
		state.editLocationAddress1 = location.address1 || '';
		state.editLocationAddress2 = location.address2 || '';
		state.editLocationCity = location.city || '';
		state.editLocationState = location.state || '';
		state.editLocationZip = location.zip || '';
		state.editLocationCountry = location.country || '';
		state.editLocationPowerType = location.powerType ?? ePowerType.None;
		await storeUpdate(PoolAllPackagesManageStore, state, { replace: false });
	};

	closeEditLocationModal = async () => {
		const state = get(PoolAllPackagesManageStore);
		state.editLocationModalOpen = false;
		state.editLocation = undefined;
		state.editLocationName = '';
		state.editLocationCompany = '';
		state.editLocationContactName = '';
		state.editLocationPhone = '';
		state.editLocationAddress1 = '';
		state.editLocationAddress2 = '';
		state.editLocationCity = '';
		state.editLocationState = '';
		state.editLocationZip = '';
		state.editLocationCountry = '';
		state.editLocationPowerType = ePowerType.None;
		await storeUpdate(PoolAllPackagesManageStore, state, { replace: false });
	};

	saveLocation = async () => {
		const state = get(PoolAllPackagesManageStore);
		if (!state.editLocation) {
			return false;
		}
		await storeUpdate(PoolAllPackagesManageStore, { savingLocation: true });
		const updatedLocation: iAccountNFTLocation = {
			...state.editLocation,
			name: state.editLocationName,
			company: state.editLocationCompany,
			contactName: state.editLocationContactName,
			phone: state.editLocationPhone,
			address1: state.editLocationAddress1,
			address2: state.editLocationAddress2,
			city: state.editLocationCity,
			state: state.editLocationState,
			zip: state.editLocationZip,
			country: state.editLocationCountry,
			powerType: state.editLocationPowerType,
			status: eStatus.Updated
		};
		const response = await fetch.POSTJSONSILENT('saveNFTLocation', [updatedLocation]);
		await storeUpdate(PoolAllPackagesManageStore, { savingLocation: false });

		if (response.ok) {
			await this.closeEditLocationModal();
			await purgeCacheByEndpoint(['getNFTLocations', 'poolPackages']);
			await this.loadLocations();
			const poolService = new PoolService();
			await poolService.poolPackages(true);
			const _PoolStore = get(PoolStore);
			if (_PoolStore.selectedPackageID > 0) {
				const updatedPackage = _PoolStore.poolPackages?.packages?.find((p) => p.id === _PoolStore.selectedPackageID);
				if (updatedPackage) {
					await storeUpdate(PoolStore, { selectedPackage: updatedPackage }, { replace: false });
				}
			}
			return true;
		}
		return false;
	};
}

export class PoolAllPackagesUIData {
	breakdownHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Name', id: 'name', sortable: true },
		{ text: 'Revenue', id: 'totalGross', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Cost', id: 'totalCost', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Net', id: 'totalNet', dataType: 'currency', sortable: true, align: 'end', customCellID: 'net' },
		{ text: 'Margin', id: 'marginPct', dataType: 'number', sortable: true, align: 'end', suffix: '%', customCellID: 'margin' },
		{ text: 'Total kWh', id: 'totalKwh', dataType: 'numberFormatted', sortable: true, align: 'end' },
		{ text: 'Avg Hashrate', id: 'avgHashrate', dataType: 'numberFormatted', sortable: true, align: 'end', customCellID: 'hashrate' }
	];

	breakdownHardwareHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Name', id: 'name', sortable: true },
		{ text: 'Working Miners (Avg)', id: 'workingMiners', dataType: 'numberFormatted', sortable: true, align: 'end', customCellID: 'workingMiners' },
		{ text: 'Total Revenue', id: 'totalGross', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Cost', id: 'totalCost', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Net', id: 'totalNet', dataType: 'currency', sortable: true, align: 'end', customCellID: 'net' },
		{ text: 'Margin', id: 'marginPct', dataType: 'number', sortable: true, align: 'end', suffix: '%', customCellID: 'margin' },
		{ text: 'Avg Hashrate', id: 'avgHashrate', dataType: 'numberFormatted', sortable: true, align: 'end', customCellID: 'hashrate' }
	];

	breakdownFacilitiesHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Name', id: 'name', sortable: true },
		{ text: 'Uptime', id: 'upTime', dataType: 'number', sortable: true, align: 'end', suffix: '%', customCellID: 'uptime' },
		{ text: 'Production', id: 'production', dataType: 'number', sortable: true, align: 'end', suffix: '%', customCellID: 'production' },
		{ text: 'Revenue', id: 'totalGross', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Cost', id: 'totalCost', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Net', id: 'totalNet', dataType: 'currency', sortable: true, align: 'end', customCellID: 'net' },
		{ text: 'Margin', id: 'marginPct', dataType: 'number', sortable: true, align: 'end', suffix: '%', customCellID: 'margin' },
		{ text: 'Total kWh', id: 'totalKwh', dataType: 'numberFormatted', sortable: true, align: 'end' },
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

	managePackagesHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Package', id: 'name', sortable: true },
		{ text: 'Facility', id: 'location', sortable: true },
		{ text: 'Active', id: 'countActive', sortable: true, dataType:'boolean-graphic', maxWidth: 80 },
		{ text: 'Cost Admin', id: 'locationCostAdmin', dataType: 'number', sortable: true, suffix: '¢/kw' },
		{ text: 'Cost Remote', id: 'locationCostRemote', dataType: 'number', sortable: true, suffix: '¢/kw' },
		{ text: 'Cost Onsite', id: 'locationCostOnsite', dataType: 'number', sortable: true, suffix: '¢/kw' },
		{ text: 'Cost Host', id: 'locationCostHost', dataType: 'number', sortable: true, suffix: '¢/kw' },
		{ text: 'Cost Total', id: 'locationCost', dataType: 'number', sortable: true, suffix: '¢/kw', class:'text-end t-6', cellClass:'text-end t-6' },
	];

	manageLocationsHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Location', id: 'name', sortable: true },
		{ text: 'Address', id: 'address1', sortable: true },
		{ text: 'State-Country', id: 'state', sortable: true, customCellID: 'stateCountry' },
		{ text: 'Avg Cost', id: 'avgCost', dataType: 'number', sortable: true, suffix: '¢/kw' },
		{ text: 'Total Units', id: 'totalUnits', dataType: 'number', sortable: true },
		{ text: 'Hosting Spaces', id: 'hostingSpaces', sortable: true }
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

	private sumTotals(data: iPoolPackagesDashboardRevenue[]): {
		gross: number;
		cost: number;
		net: number;
		kwh: number;
		avgHashrate: number;
		unit: PoolAllPackagesUnit;
	} {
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
			{ gross: 0, cost: 0, net: 0, kwh: 0, avgHashrateSum: 0, count: 0, unit: '' as PoolAllPackagesUnit }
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

	private getHashrateMultiplier(unit: string): number {
		const multipliers: Record<string, number> = { H: 1, K: 1e3, M: 1e6, G: 1e9, T: 1e12, P: 1e15, E: 1e18 };
		return multipliers[unit?.toUpperCase()] || 1;
	}

	private normalizeHashrate(totalH: number): { value: number; unit: PoolAllPackagesUnit } {
		if (!totalH) return { value: 0, unit: '' as PoolAllPackagesUnit };
		const units: PoolAllPackagesUnit[] = ['', 'K', 'M', 'G', 'T', 'P'];
		let idx = 0;
		let val = totalH;
		while (val >= 1000 && idx < units.length - 1) {
			val /= 1000;
			idx++;
		}
		return { value: val, unit: units[idx] };
	}

	private sumPackageHashrate(packages: iPoolPackage[], field: 'currentHashrate' | 'dailyHashrate'): { value: number; unit: PoolAllPackagesUnit } {
		if (!packages?.length) return { value: 0, unit: '' as PoolAllPackagesUnit };
		const totalH = packages.reduce((sum, p) => sum + (p[field] || 0) * this.getHashrateMultiplier(p.hashratePresentation), 0);
		return this.normalizeHashrate(totalH);
	}

	private aggregateBreakdown<
		T extends {
			name: string;
			totalFiatGross: number;
			totalFiatCost: number;
			totalFiatNET: number;
			kwUsed: number;
			avghashrate: number;
			unit: PoolAllPackagesUnit;
			hashrateUnit?: PoolAllPackagesUnit;
			production?: number;
			upTime?: number;
			workingMiners?: number;
		}
	>(data: T[]): PoolAllPackagesBreakdownRow[] {
		const grouped = data.reduce(
			(acc, item) => {
				const name = item.name || 'Unknown';
				if (!acc[name]) {
					acc[name] = {
						name,
						totalGross: 0,
						totalCost: 0,
						totalNet: 0,
						totalKwh: 0,
						avgHashrate: 0,
						production: 0,
						upTime: 0,
						workingMiners: 0,
						count: 0,
						unit: item.unit || ('' as PoolAllPackagesUnit),
						hashrateUnit: item.hashrateUnit || item.unit || ('' as PoolAllPackagesUnit)
					};
				}
				acc[name].totalGross += item.totalFiatGross || 0;
				acc[name].totalCost += item.totalFiatCost || 0;
				acc[name].totalNet += item.totalFiatNET || 0;
				acc[name].totalKwh += item.kwUsed || 0;
				acc[name].avgHashrate += item.avghashrate || 0;
				acc[name].workingMiners += item.workingMiners || 0;
				acc[name].production += item.production || 0;
				acc[name].upTime += item.upTime || 0;
				acc[name].hashrateUnit = item.hashrateUnit || item.unit || acc[name].hashrateUnit;
				acc[name].count++;
				return acc;
			},
			{} as Record<
				string,
				{
					name: string;
					totalGross: number;
					totalCost: number;
					totalNet: number;
					totalKwh: number;
					avgHashrate: number;
					production: number;
					upTime: number;
					workingMiners: number;
					count: number;
					unit: PoolAllPackagesUnit;
					hashrateUnit?: PoolAllPackagesUnit;
				}
			>
		);

		return Object.values(grouped)
			.map((g) => ({
				name: g.name,
				totalGross: g.totalGross,
				totalCost: g.totalCost,
				totalNet: g.totalNet,
				totalKwh: g.totalKwh,
				avgHashrate: g.count ? g.avgHashrate / g.count : 0,
				avgUptime: g.count ? g.upTime / g.count : 0,
				avgWorkingMiners: g.count ? g.workingMiners / g.count : 0,
				unit: g.unit,
				hashrateUnit: g.hashrateUnit,
				marginPct: g.totalGross ? (g.totalNet / g.totalGross) * 100 : 0,
				production: g.count ? g.production / g.count : 0
			}))
			.sort((a, b) => b.totalGross - a.totalGross);
	}

	private buildRevenueSeries(data: iPoolPackagesDashboardRevenue[]): { categories: string[]; revenueSeries: number[]; costSeries: number[]; profitSeries: number[]; ma7fiatSeries: number[] } {
		const categories = this.uniqueLabels(data);
		const grossByLabel: Record<string, number> = {};
		const costByLabel: Record<string, number> = {};
		const netByLabel: Record<string, number> = {};
		const ma7fiatByLabel: Record<string, number> = {};
		for (const label of categories) {
			grossByLabel[label] = 0;
			costByLabel[label] = 0;
			netByLabel[label] = 0;
			ma7fiatByLabel[label] = 0;
		}
		for (const item of data) {
			grossByLabel[item.label] += item.totalFiatGross || 0;
			costByLabel[item.label] += item.totalFiatCost || 0;
			netByLabel[item.label] += item.totalFiatNET || 0;
			ma7fiatByLabel[item.label] += item.ma7fiat || 0;
		}
		return {
			categories,
			revenueSeries: categories.map((l) => grossByLabel[l]),
			costSeries: categories.map((l) => costByLabel[l]),
			profitSeries: categories.map((l) => netByLabel[l]),
			ma7fiatSeries: categories.map((l) => ma7fiatByLabel[l])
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

	async setTab(tab: PoolAllPackagesTab) {
		await PoolAllPackagesUIStoreUpdate({ tab }, { replace: false });
	}

	async setBreakdown(breakdown: PoolAllPackagesBreakdownType) {
		await PoolAllPackagesUIStoreUpdate({ breakdown }, { replace: false });
	}

	private computeFacilitiesByUptime(rawFacilities: iPoolPackagesDashboardFacilities[]): FacilityUptime[] {
		const upTimeByFacility: Record<string, number[]> = {};
		rawFacilities.forEach((f) => {
			if (!upTimeByFacility[f.name]) upTimeByFacility[f.name] = [];
			upTimeByFacility[f.name].push(f.upTime || 0);
		});
		return Object.entries(upTimeByFacility).map(([name, upTimes]) => ({
			name,
			upTime: upTimes.reduce((sum, val) => sum + val, 0) / upTimes.length
		}));
	}

	private computeBestWorst<T extends { upTime?: number; totalNet?: number }>(items: T[], key: 'upTime' | 'totalNet', type: 'best' | 'worst'): T | null {
		if (items.length === 0) return null;
		return items.reduce((result, item) => {
			const resultVal = (result as Record<string, number>)[key] || 0;
			const itemVal = (item as Record<string, number>)[key] || 0;
			if (type === 'best') {
				return itemVal > resultVal ? item : result;
			}
			return itemVal < resultVal ? item : result;
		}, items[0]);
	}

	private computeCoinCharts(rawCoins: iPoolPackagesDashboardCoins[]): CoinChartData[] {
		const topCoins = rawCoins.filter((c) => c.dm !== null);
		const coinsByName = topCoins.reduce(
			(acc, coin) => {
				if (!acc[coin.name]) acc[coin.name] = [];
				acc[coin.name].push(coin);
				return acc;
			},
			{} as Record<string, typeof topCoins>
		);

		return Object.entries(coinsByName).map(([name, coins]) => {
			const unit = coins[0]?.unit || '';
			const dm = coins[0]?.dm || '';
			return {
				name,
				unit,
				dm,
				coinPerU: coins.map((c) => c.coinPerU || 0),
				categories: coins.map((c) => c.label),
				difficulty: coins.map((c) => c.difficulty || 0),
				totalFiatGross: coins.map((c) => c.totalFiatGross || 0),
				expectCoinPerU: coins.map((c) => c.expectCoinPerU || 0)
			};
		});
	}

	private computeFacilityCharts(rawFacilities: iPoolPackagesDashboardFacilities[]): FacilityChartData[] {
		const facilitiesByName = rawFacilities.reduce(
			(acc, facility) => {
				if (!acc[facility.name]) acc[facility.name] = [];
				acc[facility.name].push(facility);
				return acc;
			},
			{} as Record<string, typeof rawFacilities>
		);

		return Object.entries(facilitiesByName).map(([name, facilities]) => {
			return {
				name,
				categories: facilities.map((f) => f.label),
				activeMiners: facilities.map((f) => f.activeMiners || 0),
				totalMiners: facilities.map((f) => f.totalMiners || 0),
				downMiners: facilities.map((f) => f.downMiners || 0)
			};
		});
	}

	getConsolidatedFacilityChart(chartType: 'percentage' | 'active' | 'down'): ConsolidatedFacilityChartData {
		const store = get(PoolAllPackagesStore);
		const facilities = store.facilityCharts;

		if (!facilities || facilities.length === 0) {
			return {
				categories: [],
				series: {},
				borderColors: []
			};
		}

		const allCategories: string[] = [];
		const seen = new Set<string>();
		facilities.forEach((facility) => {
			facility.categories.forEach((cat) => {
				if (!seen.has(cat)) {
					seen.add(cat);
					allCategories.push(cat);
				}
			});
		});

		const colorPalette = [
			'#10b981', // green
			'#3b82f6', // blue
			'#f59e0b', // amber
			'#ef4444', // red
			'#8b5cf6', // purple
			'#ec4899', // pink
			'#14b8a6', // teal
			'#f97316', // orange
			'#06b6d4', // cyan
			'#6366f1' // indigo
		];

		const series: Record<string, number[]> = {};
		const borderColors: string[] = [];

		facilities.forEach((facility, index) => {
			const color = colorPalette[index % colorPalette.length];
			borderColors.push(color);

			const dataMap = new Map<string, { active: number; total: number; down: number }>();
			facility.categories.forEach((cat, idx) => {
				dataMap.set(cat, {
					active: facility.activeMiners[idx] || 0,
					total: facility.totalMiners[idx] || 0,
					down: facility.downMiners[idx] || 0
				});
			});

			series[facility.name] = allCategories.map((cat) => {
				const data = dataMap.get(cat);
				if (!data) return 0;

				if (chartType === 'percentage') {
					return data.total > 0 ? Math.round((data.active / data.total) * 100) : 0;
				} else if (chartType === 'active') {
					return data.active;
				} else {
					return data.down;
				}
			});
		});

		return {
			categories: allCategories,
			series,
			borderColors
		};
	}

	private computeAlgoCharts(rawAlgos: iPoolPackagesDashboardAlgos[]): AlgoChartData[] {
		const algosByName = rawAlgos.reduce(
			(acc, algo) => {
				if (!acc[algo.name]) acc[algo.name] = [];
				acc[algo.name].push(algo);
				return acc;
			},
			{} as Record<string, typeof rawAlgos>
		);

		return Object.entries(algosByName)
			.map(([name, algos]) => {
				const allCoins = new Set<string>();
				algos.forEach((algo) => {
					algo.difficulties?.forEach((diff: { ID?: string }) => {
						if (diff.ID) allCoins.add(diff.ID);
					});
				});

				const coinsList = Array.from(allCoins);
				const series: Record<string, number[]> = {};

				coinsList.forEach((coin) => {
					series[coin] = algos.map((algo) => {
						const diff = algo.difficulties?.find((d: { ID?: string }) => d.ID === coin);
						return parseFloat((diff as { Value?: string })?.Value || '0');
					});
				});

				const dm = (algos[0]?.difficulties?.[0] as { Value2?: string })?.Value2 || '';

				return {
					name,
					dm,
					categories: algos.map((a) => a.label),
					series
				};
			})
			.filter((algo) => Object.keys(algo.series).length > 0);
	}

	getChartData(chartType: PoolAllPackagesChartType): ChartDisplayData {
		const store = get(PoolAllPackagesStore);
		if (chartType === 'revenue') {
			return {
				series: { Revenue: store.revenueSeries, '7-Day Avg': store.ma7fiatSeries },
				label: 'Revenue',
				color: ['#10b981', '#3b82f6'],
				total: store.totals.totalGross
			};
		}
		if (chartType === 'cost') {
			return {
				series: store.costSeries,
				label: 'Cost',
				color: ['#FFC908'],
				total: store.totals.totalCost
			};
		}
		return {
			series: store.profitSeries,
			label: 'Profit',
			color: ['profit'],
			total: store.totals.totalNet
		};
	}

	async setChartType(chartType: PoolAllPackagesChartType) {
		await PoolAllPackagesUIStoreUpdate({ chartType }, { replace: false });
	}

	async setShowDifficultyType(type: 1 | 2) {
		await PoolAllPackagesUIStoreUpdate({ showDifficultyType: type }, { replace: false });
	}

	async setActiveTab(tab: 'coins' | 'algos' | 'facilities' | 'miners' | 'packages') {
		await PoolAllPackagesUIStoreUpdate({ activeTab: tab }, { replace: false });
	}

	async recompute() {
		const poolPackages = get(PoolStore).poolPackages;
		if (poolPackages && this.lastPoolPackagesRef !== poolPackages) {
			this.lastPoolPackagesRef = poolPackages;
		}
		const dashboard = poolPackages?.dashboard;
		const packages = poolPackages?.packages || [];
		if (!dashboard) {
			await storeUpdate(PoolAllPackagesStore, new PoolAllPackagesState(), { replace: true });
			return;
		}

		const revenue = dashboard.revenue || [];
		const coins = dashboard.coins || [];
		const algos = dashboard.algos || [];
		const facilities = dashboard.facilities || [];
		const miners = dashboard.miners || [];

		const totalsAgg = this.sumTotals(revenue);
		const marginPct = totalsAgg.gross ? (totalsAgg.net / totalsAgg.gross) * 100 : 0;
		const avgProduction = this.calculateAvgProduction(facilities);
		const avgHashrate = dashboard.avgHashrate || 0;
		const avgHashrateUnit = dashboard.unit || ('' as PoolAllPackagesUnit);
		const currentHashrate = dashboard.currentHashrate || 0;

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

		const coinsBreakdown = this.aggregateBreakdown(coins);
		const algosBreakdown = this.aggregateBreakdown(algos);
		const facilitiesBreakdown = this.aggregateBreakdown(facilities);
		const minersBreakdown = this.aggregateBreakdown(miners);

		const revenueSeries = this.buildRevenueSeries(revenue);

		const packagesDecorated = packages.map((pkg) => {
			const earning30fiat = pkg.coinCodes?.reduce((acc, c) => acc + (c.earning30fiat || 0), 0) || 0;
			const statusDown = Math.max(0, (pkg.countAll || 0) - (pkg.countActive || 0) - (pkg.countPartial || 0));
			return { ...pkg, earning30fiat, statusDown };
		});

		// Compute derived chart data
		const facilitiesByUptime = this.computeFacilitiesByUptime(facilities);
		const bestFacility = this.computeBestWorst(facilitiesByUptime, 'upTime', 'best');
		const worstFacility = this.computeBestWorst(facilitiesByUptime, 'upTime', 'worst');
		const bestAlgo = this.computeBestWorst(algosBreakdown, 'totalNet', 'best');
		const worstAlgo = this.computeBestWorst(algosBreakdown, 'totalNet', 'worst');
		const bestMiner = this.computeBestWorst(minersBreakdown, 'totalNet', 'best');
		const worstMiner = this.computeBestWorst(minersBreakdown, 'totalNet', 'worst');
		const coinCharts = this.computeCoinCharts(coins);
		const facilityCharts = this.computeFacilityCharts(facilities);
		const algoCharts = this.computeAlgoCharts(algos);

		const next = new PoolAllPackagesState();
		next.totals = {
			totalGross: totalsAgg.gross,
			totalCost: totalsAgg.cost,
			totalNet: totalsAgg.net,
			totalKwh: totalsAgg.kwh,
			marginPct,
			avgHashrate: avgHashrate,
			currentHashrate: currentHashrate,
			unit: avgHashrateUnit,
			hashrateUnit: avgHashrateUnit,
			avgProduction: avgProduction,
			totalPackages: packages.length,
			workers: { total: workers.total, active: workers.active, partial: workers.partial, down }
		};
		next.totalsCurrent = {
			totalGross: totalsAgg.gross,
			totalCost: totalsAgg.cost,
			totalNet: totalsAgg.net,
			totalKwh: totalsAgg.kwh,
			marginPct: marginPct,
			avgHashrate: avgHashrate,
			currentHashrate: currentHashrate,
			unit: avgHashrateUnit,
			hashrateUnit: avgHashrateUnit,
			avgProduction: avgProduction,
			totalPackages: packages.length,
			workers: { total: workers.total, active: workers.active, partial: workers.partial, down }
		};
		next.revenueCategories = revenueSeries.categories;
		next.revenueSeries = revenueSeries.revenueSeries;
		next.costSeries = revenueSeries.costSeries;
		next.profitSeries = revenueSeries.profitSeries;
		next.ma7fiatSeries = revenueSeries.ma7fiatSeries;
		next.coins = coinsBreakdown;
		next.algos = algosBreakdown;
		next.facilities = facilitiesBreakdown;
		next.miners = minersBreakdown;
		next.revenueByCoin = this.toPie(coinsBreakdown, 'totalGross', 6);
		next.costByFacility = this.toPie(facilitiesBreakdown, 'totalCost', 6);
		next.costByCoin = this.toPie(coinsBreakdown, 'totalCost', 6);
		next.revenueByFacility = this.toPie(facilitiesBreakdown, 'totalGross', 6);
		next.productionByFacility = this.toPie(facilitiesBreakdown, 'production', 6);
		next.packages = packagesDecorated;

		// Set computed chart data
		next.facilitiesByUptime = facilitiesByUptime;
		next.bestFacility = bestFacility;
		next.worstFacility = worstFacility;
		next.bestAlgo = bestAlgo;
		next.worstAlgo = worstAlgo;
		next.bestMiner = bestMiner;
		next.worstMiner = worstMiner;
		next.coinCharts = coinCharts;
		next.facilityCharts = facilityCharts;
		next.algoCharts = algoCharts;

		await storeUpdate(PoolAllPackagesStore, next, { replace: true });
		await PoolAllPackagesUIStoreUpdate({ timeRangeChangeKey: Date.now() }, { replace: false });
	}
}
