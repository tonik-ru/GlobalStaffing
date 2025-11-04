import { eGetNFTStatsType } from '$lib/services/misc/types';
import { storeUpdate } from '$services/utilities/stores';
import { get, writable } from 'svelte/store';
import { AssetsManagement, AssetsManagementInterface, AssetsManagementInterfaceSearch, AssetDetails } from '../Assets/services';
import fetch from '$services/utilities/fetch';
import { isProduction } from '$services/utilities/general';
import { getParam } from '$services/utilities/urls';
export class PoolService {
	ASSETS_MANAGEMENT: AssetsManagement = new AssetsManagement();
	ASSET_DETAILS: AssetDetails = new AssetDetails();
	POOL_PACKAGES: iPoolPackagesResult = {} as iPoolPackagesResult;
	init = async () => {
		const urlId = getParam('id');
		const assetsManagement = new AssetsManagement();
		const _PoolStore = get(PoolStore);
		if (urlId) {
			_PoolStore.selectedPackageID = Number(urlId);
		}
		if (!_PoolStore.selectedPackageID && this.POOL_PACKAGES.packages.length) {
			_PoolStore.selectedPackageID = this.POOL_PACKAGES.packages[0].id;
		}
		_PoolStore.selectedPackage = this.POOL_PACKAGES.packages.find((i) => i.id === _PoolStore.selectedPackageID) || ({} as iPoolPackage);
		const machineStats = await this.getNFTStats(_PoolStore.selectedPackageID, _PoolStore.nftStatsType);
		const search: Partial<AssetsManagementInterfaceSearch> = { mode: 0, apiParameters: { itemPerPage: 100000, nftId: _PoolStore.selectedPackageID } };
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		_PoolStore.assets = await assetsManagement.loadAssets({ search: search });
		_PoolStore.nftStats = machineStats || ({} as iGetNFTStatsResult);
		await PoolUIStoreUpdate({ loadingAssets: false }, { replace: false });
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		return _PoolStore;
	};

	poolPackages = async () => {
		const request = await fetch.POSTJSONSILENT('poolPackages', {}, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
		if (request.ok) {
			this.POOL_PACKAGES = await request.json();
			if (!isProduction && this.POOL_PACKAGES.packages.length) {
				this.POOL_PACKAGES.packages[0].coinCodes[0].balance = 0.0000041232234;
				this.POOL_PACKAGES.packages[0].coinCodes[0].earning1 = 1000;
				this.POOL_PACKAGES.packages[0].coinCodes[0].earningAvg = 3000;
			}

			await storeUpdate(PoolStore, { poolPackages: this.POOL_PACKAGES }, { replace: false });
			return this.POOL_PACKAGES;
		}
		return undefined;
	};

	getNFTStats = async (nftID: number, type: eGetNFTStatsType) => {
		//type  None = 0 Hourly = 1 Daily = 2
		const request = await fetch.POSTJSONSILENT('GetNFTStatsByGroup', { nftID: nftID, type: type }, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
		if (request.ok) {
			let machineStats: iGetNFTStatsResult = await request.json();
			// STAGE TEST
			if (!isProduction) {
				machineStats.categories = [
					'Aug 18',
					'Aug 19',
					'Aug 20',
					'Aug 21',
					'Aug 22',
					'Aug 23',
					'Aug 24',
					'Aug 25',
					'Aug 26',
					'Aug 27',
					'Aug 28',
					'Aug 29',
					'Aug 30',
					'Aug 31',
					'Sep 01',
					'Sep 02',
					'Sep 03',
					'Sep 04',
					'Sep 05',
					'Sep 06',
					'Sep 07',
					'Sep 08',
					'Sep 09',
					'Sep 10',
					'Sep 11',
					'Sep 12',
					'Sep 13',
					'Sep 14',
					'Sep 15',
					'Sep 16',
					'Sep 17',
					'Sep 18',
					'Sep 19',
					'Sep 20',
					'Sep 21',
					'Sep 22',
					'Sep 23',
					'Sep 24',
					'Sep 25',
					'Sep 26',
					'Sep 27',
					'Sep 28',
					'Sep 29',
					'Sep 30',
					'Oct 01',
					'Oct 02',
					'Oct 03',
					'Oct 04',
					'Oct 05',
					'Oct 06',
					'Oct 07',
					'Oct 08',
					'Oct 09',
					'Oct 10',
					'Oct 11',
					'Oct 12',
					'Oct 13',
					'Oct 14',
					'Oct 15',
					'Oct 16',
					'Oct 17',
					'Oct 18',
					'Oct 19',
					'Oct 20',
					'Oct 21',
					'Oct 22',
					'Oct 23',
					'Oct 24',
					'Oct 25',
					'Oct 26',
					'Oct 27',
					'Oct 28',
					'Oct 29'
				];
				machineStats.hashrateData = [
					2.352785714285, 3.212989166666, 3.477324166666, 4.382195833333, 5.1966576275, 5.393, 5.349541666666, 5.27825, 5.325916666666, 5.292796666666, 5.291291666666, 5.306708333333, 5.310541666666,
					5.1167525, 5.099541666666, 5.244958333333, 5.186470416666, 5.274291666666, 5.379875, 5.344791666666, 5.2151667175, 5.3295, 5.390791666666, 5.3265, 5.180083333333, 5.389250407083,
					5.248041666666, 5.195458333333, 5.2835, 5.314833333333, 5.329912083333, 5.3888725, 5.370582246666, 5.296037765, 5.259125, 5.308625, 5.288625, 5.408458333333, 5.3855, 5.225372083333,
					5.261541819583, 5.21025, 5.216500050833, 5.352833333333, 5.413791666666, 5.325, 5.266041666666, 5.32657125, 5.288405416666, 5.274039625416, 5.375208333333, 5.403416666666, 5.3419018125,
					5.353875, 5.398958333333, 5.369791666666, 5.348791666666, 5.39575, 5.3270104675, 5.31057375, 5.362866180833, 5.341555212916, 5.268519583333, 5.244061351666, 5.321429583333, 5.337541666666,
					5.3555, 5.380714166666, 5.314125, 5.228690709166, 5.335083333333, 5.375708384166, 5.356555555555
				];
			}
			console.log('machineStats', machineStats);
			return machineStats;
		} else {
			return undefined;
		}
	};

	viewInit = async () => {
		const _PoolUIStore = get(PoolUIStore);
		if (_PoolUIStore.view === 'workers') {
			await this.init();
		} else if (_PoolUIStore.view === 'earnings') {
			// await this.earningsInit();
		} else if (_PoolUIStore.view === 'payments') {
			await this.paymentsInit();
		}
	};

	paymentsInit = async () => {
		const _PoolStore = get(PoolStore);
		const response = await fetch.POSTJSON('poolPayout', { nftID: _PoolStore.selectedPackageID });
		if (response.ok) {
			const data = await response.json();
			console.log(data);
		}
	};

	chartReload = async () => {
		const _PoolStore = get(PoolStore);
		await PoolUIStoreUpdate({ loadingNftStats: true });
		const machineStats = await this.getNFTStats(_PoolStore.selectedPackageID, _PoolStore.nftStatsType);
		await storeUpdate(PoolStore, { nftStats: machineStats }, { replace: false });
		await PoolUIStoreUpdate({ loadingNftStats: false, nftStatsKey: new Date().getTime() });
	};

	openAssetDetails = async (assetID: number) => {
		this.ASSET_DETAILS.openDetails(assetID);
	};
}

export class PoolState {
	assets: iGetNFTAssetResult = {} as iGetNFTAssetResult;
	poolPackages: iPoolPackagesResult = {} as iPoolPackagesResult;
	selectedPackageID: number = 0;
	selectedPackage: iPoolPackage = {} as iPoolPackage;
	nftStats: iGetNFTStatsResult = {} as iGetNFTStatsResult;
	nftStatsType: eGetNFTStatsType = eGetNFTStatsType.Hourly;
}
export const PoolStore = writable<PoolState>(new PoolState());

export class PoolUIState {
	view: 'workers' | 'earnings' | 'payments' = 'workers';
	loadingAssets: boolean = false;
	loadingNftStats: boolean = false;
	nftStatsKey: number = 0;
}
export const PoolUIStore = writable<PoolUIState>(new PoolUIState());
export const PoolUIStoreUpdate = async (state: Partial<PoolUIState>, suConfig = { replace: false }): Promise<PoolUIState> => {
	await storeUpdate(PoolUIStore, state, suConfig);
	return get(PoolUIStore) as PoolUIState;
};

export class PoolUIData {
	earningsQuickViewTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Coin', id: 'coinCode' },
		{ text: 'Pending Balance', id: 'balance', dataType: 'numberFormatted', align: 'end' },
		{ text: 'Yesterday Earnings', id: 'earning1', dataType: 'numberFormatted', align: 'end' }
	];

	workersTableHeaders: iDataGridDynamicHeader[] = [
		// { text: 'Miner', id: 'name', sortable: true, maxWidth: 200 },
		{ text: 'Worker', id: 'internalName', sortable: true },
		{ text: 'Address', id: 'address', sortable: true },
		{ text: '1H Hashrate', id: 'currentHashrate', format: '~x~ ~hashratePresentation~', suffix: 'H/S', sortable: true },
		{ text: '1D Hashrate', id: 'avgHashrate', format: '~x~ ~hashratePresentation~', suffix: 'H/S', sortable: true },
		{ text: 'Rejection Rate', id: 'rejectRate', sortable: true },
		{ text: 'Last Share Time', id: 'lastShare', dataType: 'datetime', cellClass: 'fs80', sortable: true },
		{ text: 'Connections/24H', id: 'reconnects', sortable: true }
	];
}
