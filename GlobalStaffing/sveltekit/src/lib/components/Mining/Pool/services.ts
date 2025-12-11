import { eAppLockType, eGetNFTStatsType, eResponseType } from '$lib/services/misc/types';
import { accountsIncludingSub, storeUpdate } from '$services/utilities/stores';
import { get, writable } from 'svelte/store';
import { AssetsManagement, AssetsManagementInterface, AssetsManagementInterfaceSearch, AssetDetails } from '../Assets/services';
import fetch from '$services/utilities/fetch';
import { generateCSVFile, generateExcelFile, generatePDFfromBlob, isProduction } from '$services/utilities/general';
import { getParam, pushParams } from '$services/utilities/urls';
import { permissions } from '$services/utilities/permissions';
import { RecurringModals } from '$components/modals/recurringModals';
import { getAccounts } from '$components/Dashboard/services';

export class PoolService {
	ASSETS_MANAGEMENT: AssetsManagement = new AssetsManagement();
	ASSET_DETAILS: AssetDetails = new AssetDetails();
	POOL_PACKAGES: iPoolPackagesResult = {} as iPoolPackagesResult;
	RECURRING_MODALS = new RecurringModals();
	init = async () => {
		const urlId = getParam('id');
		const urlView: 'workers' | 'earnings' | 'payments' = getParam('view') || 'workers';
		let _PoolStore = get(PoolStore);
		if (urlId) {
			_PoolStore.selectedPackageID = Number(urlId);
		}
		if (!_PoolStore.selectedPackageID && this.POOL_PACKAGES.packages.length) {
			_PoolStore.selectedPackageID = this.POOL_PACKAGES.packages[0].id;
		}
		await PoolUIStoreUpdate({ loadingPackages: true, view: urlView }, { replace: false });
		_PoolStore.selectedPackage = this.POOL_PACKAGES.packages.find((i) => i.id === _PoolStore.selectedPackageID) || ({} as iPoolPackage);
		_PoolStore.mode = _PoolStore.selectedPackage.managerID ? 0 : 1;
		_PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
		const machineStats = await this.getNFTStats(_PoolStore.selectedPackageID, _PoolStore.nftStatsType);
		_PoolStore.nftStats = machineStats || ({} as iGetNFTStatsResult);
		await PoolUIStoreUpdate({ loadingPackages: false, loadingAssets: true, nftStatsKey: new Date().getTime() }, { replace: false });
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		await this.viewInit();
		await PoolUIStoreUpdate({ loadingAssets: false }, { replace: false });
	};

	poolPackages = async (purgeCache: boolean = false) => {
		await PoolUIStoreUpdate({ loadingPackages: true }, { replace: false });
		const request = await fetch.POSTJSONSILENT('poolPackages', {}, { cache: true, cacheMaxAgeSeconds: 60 * 10, forceNewCache: purgeCache });
		if (request.ok) {
			this.POOL_PACKAGES = await request.json();
			await storeUpdate(PoolStore, { poolPackages: this.POOL_PACKAGES }, { replace: false });
			await PoolUIStoreUpdate({ loadingPackages: false }, { replace: false });
			return this.POOL_PACKAGES;
		} else {
			await PoolUIStoreUpdate({ loadingPackages: false }, { replace: false });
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

	viewInit = async (setURL: boolean = false) => {
		const _PoolUIStore = get(PoolUIStore);
		if (setURL) {
			pushParams(new URLSearchParams({ view: _PoolUIStore.view.toString() }));
		}
		if (_PoolUIStore.view === 'workers') {
			await this.workersInit();
		} else if (_PoolUIStore.view === 'earnings') {
			await this.earningsInit();
		} else if (_PoolUIStore.view === 'payments') {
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
		_PoolStore.assets = await assetsManagement.loadAssets({ search: search });
		await PoolUIStoreUpdate({ loadingAssets: false }, { replace: false });
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
	};

	earningsInit = async () => {
		const _PoolStore = get(PoolStore);
		if (!_PoolStore.filterCoinCode) {
			_PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
			await storeUpdate(PoolStore, _PoolStore, { replace: true });
			if (!_PoolStore.filterCoinCode) {
				return;
			}
		}
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		const earningsResponse = await fetch.POSTJSON('poolEarnings', { nftID: _PoolStore.selectedPackageID, coinCode: _PoolStore.filterCoinCode } as PoolEarningsInput, {
			cache: true,
			cacheMaxAgeSeconds: 60
		});
		let earningsRes: PoolEarningsResult | undefined = undefined;
		if (earningsResponse.ok) {
			earningsRes = await earningsResponse.json();
		}
		if (!isProduction) {
			earningsRes = {
				earnings: [
					{
						id: 1,
						poolTypeID: 7,
						createDate: '2025-11-10T03:00:00',
						coinCode: 'LTC',
						coinAmount: 6.1922,
						fiatAmount: 663.403767,
						blockTxID: 'eadb085874f48bd1e0f3dff369808d578abfdd567defab827b85b71086dadab0',
						blockTxURL: 'https://blockexplorer.one/litecoin/mainnet/tx/eadb085874f48bd1e0f3dff369808d578abfdd567defab827b85b71086dadab0'
					},
					{
						id: 2,
						poolTypeID: 7,
						createDate: '2025-11-08T02:00:00',
						coinCode: 'LTC',
						coinAmount: 6.2533,
						fiatAmount: 617.294311,
						blockTxID: '5071db6e94122e9d263a59ae028a4047704000c41f753b3dbe3acd5127785a4a',
						blockTxURL: 'https://blockexplorer.one/litecoin/mainnet/tx/5071db6e94122e9d263a59ae028a4047704000c41f753b3dbe3acd5127785a4a'
					},
					{
						id: 3,
						poolTypeID: 7,
						createDate: '2025-11-07T11:00:00',
						coinCode: 'LTC',
						coinAmount: 6.1881,
						fiatAmount: 562.073204,
						blockTxID: '8103e9d61a471e022179ade189e72626eed18fc14e44ab4f98e7ac59ec2266f1',
						blockTxURL: 'https://blockexplorer.one/litecoin/mainnet/tx/8103e9d61a471e022179ade189e72626eed18fc14e44ab4f98e7ac59ec2266f1'
					}
				]
			};
		}
		const response = await fetch.POSTJSON('blockchainStats', { coinCode: _PoolStore.filterCoinCode } as iBlockchainStatsInput, { cache: true, cacheMaxAgeSeconds: 60 });
		let res: iBlockchainStatsResult | undefined = undefined;
		if (response.ok) {
			res = await response.json();
		}
		if (!isProduction) {
			res = {
				difficultyMeassure: 'M',
				profitMeasure: 'M',
				candles: [
					{
						dt: '2025-11-10T00:00:00',
						label: 'Mon Nov 10',
						difficulty: 112.86,
						profit: 111.79487179,
						rate: 107.86391
					},
					{
						dt: '2025-11-09T00:00:00',
						label: 'Sun Nov 09',
						difficulty: 112.86,
						profit: 114,
						rate: 99.55075666666667
					},
					{
						dt: '2025-11-08T00:00:00',
						label: 'Sat Nov 08',
						difficulty: 114.03183098,
						profit: 106.90140845,
						rate: 100.26270916666667
					},
					{
						dt: '2025-11-07T00:00:00',
						label: 'Fri Nov 07',
						difficulty: 118.06,
						profit: 95.63380281,
						rate: 89.18303545454546
					},
					{
						dt: '2025-11-06T00:00:00',
						label: 'Thu Nov 06',
						difficulty: 118.06,
						profit: 90,
						rate: 87.18705333333334
					},
					{
						dt: '2025-11-05T00:00:00',
						label: 'Wed Nov 05',
						difficulty: 118.06,
						profit: 90,
						rate: 86.689225
					},
					{
						dt: '2025-11-04T00:00:00',
						label: 'Tue Nov 04',
						difficulty: 118.52470588,
						profit: 87.64705882,
						rate: 87.076885
					},
					{
						dt: '2025-11-03T00:00:00',
						label: 'Mon Nov 03',
						difficulty: 118.85,
						profit: 90,
						rate: 93.79963833333333
					},
					{
						dt: '2025-11-02T00:00:00',
						label: 'Sun Nov 02',
						difficulty: 118.85,
						profit: 99.57746478,
						rate: 99.0856475
					},
					{
						dt: '2025-11-01T00:00:00',
						label: 'Sat Nov 01',
						difficulty: 118.58718309,
						profit: 100,
						rate: 95.62114333333334
					},
					{
						dt: '2025-10-31T00:00:00',
						label: 'Fri Oct 31',
						difficulty: 115.74,
						profit: 100,
						rate: 93.7578075
					},
					{
						dt: '2025-10-30T00:00:00',
						label: 'Thu Oct 30',
						difficulty: 115.74,
						profit: 97.39130434,
						rate: 96.65324666666666
					},
					{
						dt: '2025-10-29T00:00:00',
						label: 'Wed Oct 29',
						difficulty: 115.74,
						profit: 100,
						rate: 96.15666083333333
					},
					{
						dt: '2025-10-28T00:00:00',
						label: 'Tue Oct 28',
						difficulty: 111.51,
						profit: 106.9117647,
						rate: 99.3503
					},
					{
						dt: '2025-10-27T00:00:00',
						label: 'Mon Oct 27',
						difficulty: 109.62,
						profit: 110,
						rate: 99.60584083333333
					},
					{
						dt: '2025-10-26T00:00:00',
						label: 'Sun Oct 26',
						difficulty: 109.62,
						profit: 110,
						rate: 96.01708666666667
					},
					{
						dt: '2025-10-25T00:00:00',
						label: 'Sat Oct 25',
						difficulty: 108.85214285,
						profit: 108.28571428,
						rate: 95.7632025
					},
					{
						dt: '2025-10-24T00:00:00',
						label: 'Fri Oct 24',
						difficulty: 107.47,
						profit: 110,
						rate: 94.37201666666667
					},
					{
						dt: '2025-10-23T00:00:00',
						label: 'Thu Oct 23',
						difficulty: 107.47,
						profit: 101.17647058,
						rate: 91.912695
					},
					{
						dt: '2025-10-22T00:00:00',
						label: 'Wed Oct 22',
						difficulty: 107.47,
						profit: 100.14492753,
						rate: 92.62174833333333
					},
					{
						dt: '2025-10-21T00:00:00',
						label: 'Tue Oct 21',
						difficulty: 106.54681159,
						profit: 103.91304347,
						rate: 91.68241833333333
					},
					{
						dt: '2025-10-20T00:00:00',
						label: 'Mon Oct 20',
						difficulty: 106.49,
						profit: 108.85714285,
						rate: 94.0485525
					},
					{
						dt: '2025-10-19T00:00:00',
						label: 'Sun Oct 19',
						difficulty: 106.49,
						profit: 104.36619718,
						rate: 91.41155333333333
					},
					{
						dt: '2025-10-18T00:00:00',
						label: 'Sat Oct 18',
						difficulty: 107.89957142,
						profit: 100,
						rate: 89.72506666666666
					},
					{
						dt: '2025-10-17T00:00:00',
						label: 'Fri Oct 17',
						difficulty: 109.48,
						profit: 98.59154929,
						rate: 91.44965666666667
					},
					{
						dt: '2025-10-16T00:00:00',
						label: 'Thu Oct 16',
						difficulty: 109.48,
						profit: 100.42857142,
						rate: 94.35462166666667
					},
					{
						dt: '2025-10-15T00:00:00',
						label: 'Wed Oct 15',
						difficulty: 109.48,
						profit: 104.57142857,
						rate: 96.867785
					},
					{
						dt: '2025-10-14T00:00:00',
						label: 'Tue Oct 14',
						difficulty: 106.45859154,
						profit: 109.0140845,
						rate: 96.962215
					},
					{
						dt: '2025-10-13T00:00:00',
						label: 'Mon Oct 13',
						difficulty: 106.02,
						profit: 110,
						rate: 97.906515
					},
					{
						dt: '2025-10-12T00:00:00',
						label: 'Sun Oct 12',
						difficulty: 106.02,
						profit: 110,
						rate: 93.82697333333333
					},
					{
						dt: '2025-10-11T00:00:00',
						label: 'Sat Oct 11',
						difficulty: 104.26479166,
						profit: 111.25,
						rate: 99.59548666666667
					},
					{
						dt: '2025-10-10T00:00:00',
						label: 'Fri Oct 10',
						difficulty: 102.65,
						profit: 141.4,
						rate: 129.56251583333332
					},
					{
						dt: '2025-10-09T00:00:00',
						label: 'Thu Oct 09',
						difficulty: 102.65,
						profit: 142.6,
						rate: 118.46823333333333
					},
					{
						dt: '2025-10-08T00:00:00',
						label: 'Wed Oct 08',
						difficulty: 102.46353846,
						profit: 140,
						rate: 116.34355833333333
					},
					{
						dt: '2025-10-07T00:00:00',
						label: 'Tue Oct 07',
						difficulty: 100.63,
						profit: 140,
						rate: 117.70119666666666
					},
					{
						dt: '2025-10-06T00:00:00',
						label: 'Mon Oct 06',
						difficulty: 100.63,
						profit: 141,
						rate: 119.73706416666667
					},
					{
						dt: '2025-10-05T00:00:00',
						label: 'Sun Oct 05',
						difficulty: 100.63,
						profit: 142.89855072,
						rate: 121.03151083333333
					},
					{
						dt: '2025-10-04T00:00:00',
						label: 'Sat Oct 04',
						difficulty: 102.39450704,
						profit: 141.69014084,
						rate: 118.60905
					},
					{
						dt: '2025-10-03T00:00:00',
						label: 'Fri Oct 03',
						difficulty: 103.24,
						profit: 140,
						rate: 117.19425666666666
					},
					{
						dt: '2025-10-02T00:00:00',
						label: 'Thu Oct 02',
						difficulty: 103.24,
						profit: 140,
						rate: 117.27626166666667
					},
					{
						dt: '2025-10-01T00:00:00',
						label: 'Wed Oct 01',
						difficulty: 102.95357142,
						profit: 130.42857142,
						rate: 105.64894666666666
					},
					{
						dt: '2025-09-30T00:00:00',
						label: 'Tue Sep 30',
						difficulty: 99.23,
						profit: 130,
						rate: 105.7727825
					},
					{
						dt: '2025-09-29T00:00:00',
						label: 'Mon Sep 29',
						difficulty: 99.23,
						profit: 130,
						rate: 105.79307666666666
					},
					{
						dt: '2025-09-28T00:00:00',
						label: 'Sun Sep 28',
						difficulty: 99.23,
						profit: 129.85714285,
						rate: 103.31056166666667
					},
					{
						dt: '2025-09-27T00:00:00',
						label: 'Sat Sep 27',
						difficulty: 101.53577464,
						profit: 122.8169014,
						rate: 103.31470333333333
					},
					{
						dt: '2025-09-26T00:00:00',
						label: 'Fri Sep 26',
						difficulty: 102.44,
						profit: 120,
						rate: 102.573345
					},
					{
						dt: '2025-09-25T00:00:00',
						label: 'Thu Sep 25',
						difficulty: 102.44,
						profit: 120,
						rate: 103.61745916666666
					},
					{
						dt: '2025-09-24T00:00:00',
						label: 'Wed Sep 24',
						difficulty: 102.12235294,
						profit: 126.32352941,
						rate: 105.3702125
					},
					{
						dt: '2025-09-23T00:00:00',
						label: 'Tue Sep 23',
						difficulty: 98.84,
						profit: 130,
						rate: 105.4137
					},
					{
						dt: '2025-09-22T00:00:00',
						label: 'Mon Sep 22',
						difficulty: 98.84,
						profit: 130.84507042,
						rate: 110.65166583333334
					},
					{
						dt: '2025-09-21T00:00:00',
						label: 'Sun Sep 21',
						difficulty: 98.84,
						profit: 139.85915492,
						rate: 113.6142
					},
					{
						dt: '2025-09-20T00:00:00',
						label: 'Sat Sep 20',
						difficulty: 98.96277777,
						profit: 140,
						rate: 113.78649333333334
					},
					{
						dt: '2025-09-19T00:00:00',
						label: 'Fri Sep 19',
						difficulty: 99.01,
						profit: 140,
						rate: 116.22759166666667
					},
					{
						dt: '2025-09-18T00:00:00',
						label: 'Thu Sep 18',
						difficulty: 99.01,
						profit: 141.14285714,
						rate: 117.021135
					},
					{
						dt: '2025-09-17T00:00:00',
						label: 'Wed Sep 17',
						difficulty: 99.736,
						profit: 139.14285714,
						rate: 113.80306
					},
					{
						dt: '2025-09-16T00:00:00',
						label: 'Tue Sep 16',
						difficulty: 102.64,
						profit: 135.88235294,
						rate: 112.08136916666666
					},
					{
						dt: '2025-09-15T00:00:00',
						label: 'Mon Sep 15',
						difficulty: 102.64,
						profit: 131.42857142,
						rate: 115.23400583333333
					},
					{
						dt: '2025-09-14T00:00:00',
						label: 'Sun Sep 14',
						difficulty: 102.64,
						profit: 139.85507246,
						rate: 116.01802333333333
					},
					{
						dt: '2025-09-13T00:00:00',
						label: 'Sat Sep 13',
						difficulty: 102.33142857,
						profit: 140,
						rate: 117.27709
					},
					{
						dt: '2025-09-12T00:00:00',
						label: 'Fri Sep 12',
						difficulty: 102.1,
						profit: 140,
						rate: 114.82522333333333
					},
					{
						dt: '2025-09-11T00:00:00',
						label: 'Thu Sep 11',
						difficulty: 102.1,
						profit: 139.6226415,
						rate: 116.35482416666666
					},
					{
						dt: '2025-09-10T00:00:00',
						label: 'Wed Sep 10',
						difficulty: 101.32830769,
						profit: 137.07692307,
						rate: 112.08426833333333
					},
					{
						dt: '2025-09-09T00:00:00',
						label: 'Tue Sep 09',
						difficulty: 95.83,
						profit: 140.29411764,
						rate: 111.9728575
					},
					{
						dt: '2025-09-08T00:00:00',
						label: 'Mon Sep 08',
						difficulty: 95.83,
						profit: 140,
						rate: 112.96478666666667
					},
					{
						dt: '2025-09-07T00:00:00',
						label: 'Sun Sep 07',
						difficulty: 95.83,
						profit: 143.33333333,
						rate: 112.15384833333333
					},
					{
						dt: '2025-09-06T00:00:00',
						label: 'Sat Sep 06',
						difficulty: 98.63661764,
						profit: 140,
						rate: 111.10476416666667
					},
					{
						dt: '2025-09-05T00:00:00',
						label: 'Fri Sep 05',
						difficulty: 99.3,
						profit: 140,
						rate: 110.75065166666667
					},
					{
						dt: '2025-09-04T00:00:00',
						label: 'Thu Sep 04',
						difficulty: 99.3,
						profit: 136.95652173,
						rate: 111.0857125
					},
					{
						dt: '2025-09-03T00:00:00',
						label: 'Wed Sep 03',
						difficulty: 99.59742424,
						profit: 138.03030303,
						rate: 110.72248833333333
					},
					{
						dt: '2025-09-02T00:00:00',
						label: 'Tue Sep 02',
						difficulty: 100.81,
						profit: 130,
						rate: 109.82416083333334
					},
					{
						dt: '2025-09-01T00:00:00',
						label: 'Mon Sep 01',
						difficulty: 100.81,
						profit: 130,
						rate: 107.16893833333333
					},
					{
						dt: '2025-08-31T00:00:00',
						label: 'Sun Aug 31',
						difficulty: 100.81,
						profit: 130,
						rate: 110.74651
					},
					{
						dt: '2025-08-30T00:00:00',
						label: 'Sat Aug 30',
						difficulty: 99.04857142,
						profit: 136.14285714,
						rate: 109.9127925
					},
					{
						dt: '2025-08-29T00:00:00',
						label: 'Fri Aug 29',
						difficulty: 98.07,
						profit: 137.28571428,
						rate: 112.53778083333333
					},
					{
						dt: '2025-08-28T00:00:00',
						label: 'Thu Aug 28',
						difficulty: 98.07,
						profit: 140,
						rate: 112.60860333333333
					},
					{
						dt: '2025-08-27T00:00:00',
						label: 'Wed Aug 27',
						difficulty: 97.7928169,
						profit: 140.14084507,
						rate: 114.16794083333333
					},
					{
						dt: '2025-08-26T00:00:00',
						label: 'Tue Aug 26',
						difficulty: 96.84,
						profit: 140,
						rate: 109.6468975
					},
					{
						dt: '2025-08-25T00:00:00',
						label: 'Mon Aug 25',
						difficulty: 96.84,
						profit: 139.71428571,
						rate: 115.9911025
					},
					{
						dt: '2025-08-24T00:00:00',
						label: 'Sun Aug 24',
						difficulty: 96.84,
						profit: 150,
						rate: 120.64633583333334
					},
					{
						dt: '2025-08-23T00:00:00',
						label: 'Sat Aug 23',
						difficulty: 94.76608695,
						profit: 157.82608695,
						rate: 120.13484
					},
					{
						dt: '2025-08-22T00:00:00',
						label: 'Fri Aug 22',
						difficulty: 94.19,
						profit: 154.49275362,
						rate: 115.31228333333334
					},
					{
						dt: '2025-08-21T00:00:00',
						label: 'Thu Aug 21',
						difficulty: 94.19,
						profit: 150,
						rate: 115.45102916666667
					},
					{
						dt: '2025-08-20T00:00:00',
						label: 'Wed Aug 20',
						difficulty: 92.36628571,
						profit: 152.42857142,
						rate: 113.50817333333333
					},
					{
						dt: '2025-08-19T00:00:00',
						label: 'Tue Aug 19',
						difficulty: 89.28,
						profit: 155.58823529,
						rate: 0
					},
					{
						dt: '2025-08-18T00:00:00',
						label: 'Mon Aug 18',
						difficulty: 89.28,
						profit: 160,
						rate: 0
					},
					{
						dt: '2025-08-17T00:00:00',
						label: 'Sun Aug 17',
						difficulty: 89.87621212,
						profit: 164.69696969,
						rate: 0
					},
					{
						dt: '2025-08-16T00:00:00',
						label: 'Sat Aug 16',
						difficulty: 97.15,
						profit: 150,
						rate: 0
					},
					{
						dt: '2025-08-15T00:00:00',
						label: 'Fri Aug 15',
						difficulty: 97.15,
						profit: 150,
						rate: 0
					},
					{
						dt: '2025-08-14T00:00:00',
						label: 'Thu Aug 14',
						difficulty: 97.15,
						profit: 154.70588235,
						rate: 0
					},
					{
						dt: '2025-08-13T00:00:00',
						label: 'Wed Aug 13',
						difficulty: 96.50283582,
						profit: 164.7761194,
						rate: 0
					},
					{
						dt: '2025-08-12T00:00:00',
						label: 'Tue Aug 12',
						difficulty: 94.44,
						profit: 160.29850746,
						rate: 0
					},
					{
						dt: '2025-08-11T00:00:00',
						label: 'Mon Aug 11',
						difficulty: 94.44,
						profit: 157.54716981,
						rate: 0
					},
					{
						dt: '2025-08-10T00:00:00',
						label: 'Sun Aug 10',
						difficulty: 94.44,
						profit: 160,
						rate: 0
					}
				]
			};
		}
		_PoolStore.blockchainStats = res || ({} as iBlockchainStatsResult);
		_PoolStore.earnings = earningsRes || ({} as PoolEarningsResult);
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		await PoolUIStoreUpdate({ loadingAssets: false, blockchainStatsKey: new Date().getTime() }, { replace: false });
		console.log('earningsInit res', earningsRes, res);
	};

	paymentsInit = async () => {
		const _PoolStore = get(PoolStore);
		if (!_PoolStore.filterCoinCode) {
			_PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
			await storeUpdate(PoolStore, _PoolStore, { replace: true });
		}
		let sendCoinCode: string | undefined = undefined;
		if (_PoolStore.filterCoinCode === 'all') {
			sendCoinCode = undefined;
		} else {
			sendCoinCode = _PoolStore.filterCoinCode;
		}
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		const response = await fetch.POSTJSON('poolPayout', { nftID: _PoolStore.selectedPackageID, coinCode: sendCoinCode }, { cache: true, cacheMaxAgeSeconds: 60 });
		if (response.ok) {
			let data: iPoolPayoutResult = (await response.json()) || { payouts: [] };
			if (!isProduction) {
				data.payouts = [
					{
						id: 32789,
						poolTypeID: 3,
						createDate: '2025-11-09T23:07:57.87',
						transactionDate: '2025-11-09T20:00:39',
						coinCode: 'DOGE',
						coinAmount: 99466.78824245,
						fiatAmount: 17964.553144,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'afd9a8b43b06b0d5ad99c83e87499cef801257a783e8935bf6d94878c746ea0f',
						txURL: 'https://dogechain.info/tx/afd9a8b43b06b0d5ad99c83e87499cef801257a783e8935bf6d94878c746ea0f',
						confirmations: 39
					},
					{
						id: 32754,
						poolTypeID: 3,
						createDate: '2025-11-08T23:52:36.243',
						transactionDate: '2025-11-08T20:00:59',
						coinCode: 'DOGE',
						coinAmount: 88742.46902042,
						fiatAmount: 15446.345325,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'b2b35bf9ca2c5cf64f9fadfced7276cfa20b6e16b85ec926c0d636d4ae77872e',
						txURL: 'https://dogechain.info/tx/b2b35bf9ca2c5cf64f9fadfced7276cfa20b6e16b85ec926c0d636d4ae77872e',
						confirmations: 24
					},
					{
						id: 32670,
						poolTypeID: 3,
						createDate: '2025-11-07T22:11:08.84',
						transactionDate: '2025-11-07T20:01:19',
						coinCode: 'DOGE',
						coinAmount: 77811.5202572,
						fiatAmount: 13893.161868,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '72017a0c8067bb8e1cf55ff1c08d87c649a71893d2b86c93ad2c7027c7404b6b',
						txURL: 'https://dogechain.info/tx/72017a0c8067bb8e1cf55ff1c08d87c649a71893d2b86c93ad2c7027c7404b6b',
						confirmations: 35
					},
					{
						id: 32610,
						poolTypeID: 3,
						createDate: '2025-11-07T00:14:08.903',
						transactionDate: '2025-11-06T20:00:37',
						coinCode: 'DOGE',
						coinAmount: 93838.39373923,
						fiatAmount: 15134.27749,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '9a1295f9f302068ae0fdae06b0c83b733491ff7b4e94c70af6030e50126d0d38',
						txURL: 'https://dogechain.info/tx/9a1295f9f302068ae0fdae06b0c83b733491ff7b4e94c70af6030e50126d0d38',
						confirmations: 25
					},
					{
						id: 32565,
						poolTypeID: 3,
						createDate: '2025-11-06T02:24:57.703',
						transactionDate: '2025-11-05T20:00:57',
						coinCode: 'DOGE',
						coinAmount: 85217.7154344,
						fiatAmount: 14031.722557,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'b537420b5d05efffb0e220b81052f38f0c41235242c2d46023f8cc2c60165c13',
						txURL: 'https://dogechain.info/tx/b537420b5d05efffb0e220b81052f38f0c41235242c2d46023f8cc2c60165c13',
						confirmations: 32
					},
					{
						id: 32525,
						poolTypeID: 1,
						createDate: '2025-11-05T21:49:08.38',
						transactionDate: '2025-11-05T21:23:42',
						coinCode: 'DOGE',
						coinAmount: 31.32831129,
						fiatAmount: 5.17485,
						fromWallet: 'DS9xt3X3LMACdbfxkdqxMTMAVxR2usNDqX,DLJcUuuC4Dsk6xupaqDaRUm35pSLFdHr4S,DArqFsh286V2c8CRbBTqHCTq3tNx5K',
						fromWalletURL: 'https://dogechain.info/address/DS9xt3X3LMACdbfxkdqxMTMAVxR2usNDqX,DLJcUuuC4Dsk6xupaqDaRUm35pSLFdHr4S,DArqFsh286V2c8CRbBTqHCTq3tNx5K',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '1425d8dbd7a588ad153cad9128381a22fe36e4bb568400d3f2d24b45a3bee4fd',
						txURL: 'https://dogechain.info/tx/1425d8dbd7a588ad153cad9128381a22fe36e4bb568400d3f2d24b45a3bee4fd',
						confirmations: 7
					},
					{
						id: 32480,
						poolTypeID: 3,
						createDate: '2025-11-04T23:23:37.13',
						transactionDate: '2025-11-04T20:01:14',
						coinCode: 'DOGE',
						coinAmount: 86616.4469408,
						fiatAmount: 13602.030647,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '5a65f1eae0ed2aebb449e519ae08793ef0e0fe99f8057ccec3cf79e2b30c0f7e',
						txURL: 'https://dogechain.info/tx/5a65f1eae0ed2aebb449e519ae08793ef0e0fe99f8057ccec3cf79e2b30c0f7e',
						confirmations: 16
					},
					{
						id: 32430,
						poolTypeID: 3,
						createDate: '2025-11-03T22:46:42.187',
						transactionDate: '2025-11-03T20:00:59',
						coinCode: 'DOGE',
						coinAmount: 84100.24794379,
						fiatAmount: 14151.976652,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '0300e18ada6835468f49ae3710df1bd470b4003931596a5da0d59c83e1e02a11',
						txURL: 'https://dogechain.info/tx/0300e18ada6835468f49ae3710df1bd470b4003931596a5da0d59c83e1e02a11',
						confirmations: 29
					},
					{
						id: 32379,
						poolTypeID: 3,
						createDate: '2025-11-02T23:47:22.48',
						transactionDate: '2025-11-02T20:01:12',
						coinCode: 'DOGE',
						coinAmount: 77394.35191278,
						fiatAmount: 14116.556232,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '0e4ba4a93678496e0c7a9438c075a8afbffc11566740b4c05c10ca36ba9cf049',
						txURL: 'https://dogechain.info/tx/0e4ba4a93678496e0c7a9438c075a8afbffc11566740b4c05c10ca36ba9cf049',
						confirmations: 23
					},
					{
						id: 32317,
						poolTypeID: 3,
						createDate: '2025-11-02T00:32:05.04',
						transactionDate: '2025-11-01T21:00:27',
						coinCode: 'DOGE',
						coinAmount: 78901.46633376,
						fiatAmount: 14627.617011,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '47ad52c0def13fcd72631704be0f48862c6cf3286c9cb5cc57c1f98d2733cf2c',
						txURL: 'https://dogechain.info/tx/47ad52c0def13fcd72631704be0f48862c6cf3286c9cb5cc57c1f98d2733cf2c',
						confirmations: 20
					},
					{
						id: 32242,
						poolTypeID: 3,
						createDate: '2025-11-01T00:42:49.463',
						transactionDate: '2025-10-31T21:00:41',
						coinCode: 'DOGE',
						coinAmount: 89175.79783497,
						fiatAmount: 16503.761413,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'a354af21b7586dfb1608b0d62cdab925ba47b35cffa33eaa32717eb9edaa6e40',
						txURL: 'https://dogechain.info/tx/a354af21b7586dfb1608b0d62cdab925ba47b35cffa33eaa32717eb9edaa6e40',
						confirmations: 24
					},
					{
						id: 32164,
						poolTypeID: 3,
						createDate: '2025-10-31T00:03:09.907',
						transactionDate: '2025-10-30T21:00:55',
						coinCode: 'DOGE',
						coinAmount: 78293.75286636,
						fiatAmount: 14407.912027,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '6cc28ec769986376f4fd1dfd8a34ba0d69f78c57eb0a6049526df8c7447b93dd',
						txURL: 'https://dogechain.info/tx/6cc28ec769986376f4fd1dfd8a34ba0d69f78c57eb0a6049526df8c7447b93dd',
						confirmations: 13
					},
					{
						id: 32118,
						poolTypeID: 3,
						createDate: '2025-10-30T01:34:03.3',
						transactionDate: '2025-10-29T21:01:05',
						coinCode: 'DOGE',
						coinAmount: 74510.91602465,
						fiatAmount: 14281.176819,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'e1363baeebb8dc08c65c54c71a61ffd36816caa435921e8e097eaff282a7ee8e',
						txURL: 'https://dogechain.info/tx/e1363baeebb8dc08c65c54c71a61ffd36816caa435921e8e097eaff282a7ee8e',
						confirmations: 25
					},
					{
						id: 32030,
						poolTypeID: 3,
						createDate: '2025-10-29T00:21:14.77',
						transactionDate: '2025-10-28T21:01:10',
						coinCode: 'DOGE',
						coinAmount: 89308.00868505,
						fiatAmount: 17187.991765,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '783ad01025c5dda80b06242824afbf7fddb100e2751e682e6739e639ec7f55b1',
						txURL: 'https://dogechain.info/tx/783ad01025c5dda80b06242824afbf7fddb100e2751e682e6739e639ec7f55b1',
						confirmations: 39
					},
					{
						id: 31952,
						poolTypeID: 3,
						createDate: '2025-10-28T00:13:05.183',
						transactionDate: '2025-10-27T21:01:19',
						coinCode: 'DOGE',
						coinAmount: 80841.41681512,
						fiatAmount: 16150.558613,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'fec2c693a75b88a0a7e207375c1f5460127f97b76276f70946da028fcb01917e',
						txURL: 'https://dogechain.info/tx/fec2c693a75b88a0a7e207375c1f5460127f97b76276f70946da028fcb01917e',
						confirmations: 38
					},
					{
						id: 31883,
						poolTypeID: 3,
						createDate: '2025-10-27T00:22:10.983',
						transactionDate: '2025-10-26T21:00:29',
						coinCode: 'DOGE',
						coinAmount: 87992.56649946,
						fiatAmount: 18198.798075,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'a1b7f665816ceacf0e390cb5a6791aa7dd0fd32e02d6daa118e499e0a6961583',
						txURL: 'https://dogechain.info/tx/a1b7f665816ceacf0e390cb5a6791aa7dd0fd32e02d6daa118e499e0a6961583',
						confirmations: 27
					},
					{
						id: 31805,
						poolTypeID: 3,
						createDate: '2025-10-26T00:14:24.997',
						transactionDate: '2025-10-25T21:00:41',
						coinCode: 'DOGE',
						coinAmount: 86419.75203552,
						fiatAmount: 16855.396873,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'd49321c692340b8c9da6a1fb08402d5825035df9894ebfd6976646b4959f92fa',
						txURL: 'https://dogechain.info/tx/d49321c692340b8c9da6a1fb08402d5825035df9894ebfd6976646b4959f92fa',
						confirmations: 21
					},
					{
						id: 31768,
						poolTypeID: 3,
						createDate: '2025-10-25T02:32:55.903',
						transactionDate: '2025-10-24T21:00:50',
						coinCode: 'DOGE',
						coinAmount: 86335.2237036,
						fiatAmount: 17079.556147,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'ba2d4dc5c4657133f94573e833840ae9e238c11bc2dc9431c5c803f3947c5617',
						txURL: 'https://dogechain.info/tx/ba2d4dc5c4657133f94573e833840ae9e238c11bc2dc9431c5c803f3947c5617',
						confirmations: 30
					},
					{
						id: 31672,
						poolTypeID: 3,
						createDate: '2025-10-23T23:42:42.337',
						transactionDate: '2025-10-23T21:00:58',
						coinCode: 'DOGE',
						coinAmount: 90116.54190387,
						fiatAmount: 17487.070649,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '8c88005efc30833e5930f948a0ed04d74082f58a95bd6a1f5cd8686578dfdcec',
						txURL: 'https://dogechain.info/tx/8c88005efc30833e5930f948a0ed04d74082f58a95bd6a1f5cd8686578dfdcec',
						confirmations: 26
					},
					{
						id: 31600,
						poolTypeID: 3,
						createDate: '2025-10-23T00:06:38.473',
						transactionDate: '2025-10-22T21:01:08',
						coinCode: 'DOGE',
						coinAmount: 87966.96482804,
						fiatAmount: 16698.985625,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'e8beae97a1b6caa8081b6b4b3d23c81f55481d1bf083ab7c8b2447dbf85d672b',
						txURL: 'https://dogechain.info/tx/e8beae97a1b6caa8081b6b4b3d23c81f55481d1bf083ab7c8b2447dbf85d672b',
						confirmations: 16
					},
					{
						id: 31526,
						poolTypeID: 3,
						createDate: '2025-10-22T00:48:30.47',
						transactionDate: '2025-10-21T21:01:22',
						coinCode: 'DOGE',
						coinAmount: 90006.8586069,
						fiatAmount: 17382.806186,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '647178b1b1b7483b8354f6ad6a976f23ba05dfcdd096fa8e0e2d963e34678779',
						txURL: 'https://dogechain.info/tx/647178b1b1b7483b8354f6ad6a976f23ba05dfcdd096fa8e0e2d963e34678779',
						confirmations: 20
					},
					{
						id: 31506,
						poolTypeID: 1,
						createDate: '2025-10-21T22:54:53.917',
						transactionDate: '2025-10-21T22:29:17',
						coinCode: 'DOGE',
						coinAmount: 16.71387576,
						fiatAmount: 3.234805,
						fromWallet: 'D7wNfYS5SPdmYJpEkejrPYW1wCATS4amwa',
						fromWalletURL: 'https://dogechain.info/address/D7wNfYS5SPdmYJpEkejrPYW1wCATS4amwa',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'c7bbb08ee551ede0a4f200cc18fd4c56e97169d687a183192d0812b349273a54',
						txURL: 'https://dogechain.info/tx/c7bbb08ee551ede0a4f200cc18fd4c56e97169d687a183192d0812b349273a54',
						confirmations: 18
					},
					{
						id: 31450,
						poolTypeID: 3,
						createDate: '2025-10-20T23:36:24.993',
						transactionDate: '2025-10-20T21:00:29',
						coinCode: 'DOGE',
						coinAmount: 90338.2155484,
						fiatAmount: 17876.99891,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '3038be326aa7dd39f1b47867090de59bc476afb2ec6f45de3c334f64fe90224a',
						txURL: 'https://dogechain.info/tx/3038be326aa7dd39f1b47867090de59bc476afb2ec6f45de3c334f64fe90224a',
						confirmations: 28
					},
					{
						id: 31389,
						poolTypeID: 3,
						createDate: '2025-10-20T00:50:32.543',
						transactionDate: '2025-10-19T21:00:40',
						coinCode: 'DOGE',
						coinAmount: 88213.18790576,
						fiatAmount: 17043.632839,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '2b28e573282e52112bc3a5faf86f3bfafd7e64205ffe11af5c8eb376c3a5de80',
						txURL: 'https://dogechain.info/tx/2b28e573282e52112bc3a5faf86f3bfafd7e64205ffe11af5c8eb376c3a5de80',
						confirmations: 26
					},
					{
						id: 31323,
						poolTypeID: 3,
						createDate: '2025-10-19T00:42:28.31',
						transactionDate: '2025-10-18T21:00:51',
						coinCode: 'DOGE',
						coinAmount: 88589.33862729,
						fiatAmount: 16608.582148,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '6eb94b0b491a4f2e102ecf57068a3b90d3d761d74cfd431bd0b52e4e5445449f',
						txURL: 'https://dogechain.info/tx/6eb94b0b491a4f2e102ecf57068a3b90d3d761d74cfd431bd0b52e4e5445449f',
						confirmations: 21
					},
					{
						id: 31247,
						poolTypeID: 3,
						createDate: '2025-10-18T00:50:32.817',
						transactionDate: '2025-10-17T21:01:02',
						coinCode: 'DOGE',
						coinAmount: 91806.24154824,
						fiatAmount: 17066.205444,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '24be6255079b29c02d261396852e3810d690e291ece3b1f326592313befb10cb',
						txURL: 'https://dogechain.info/tx/24be6255079b29c02d261396852e3810d690e291ece3b1f326592313befb10cb',
						confirmations: 31
					},
					{
						id: 31155,
						poolTypeID: 3,
						createDate: '2025-10-16T23:20:49.7',
						transactionDate: '2025-10-16T21:01:14',
						coinCode: 'DOGE',
						coinAmount: 90711.96176271,
						fiatAmount: 17139.901051,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '4e305683ece8d7c1a6fdf3773c1de73df58fffae02bc1a2b262dce6d62f1f74c',
						txURL: 'https://dogechain.info/tx/4e305683ece8d7c1a6fdf3773c1de73df58fffae02bc1a2b262dce6d62f1f74c',
						confirmations: 21
					},
					{
						id: 31147,
						poolTypeID: 1,
						createDate: '2025-10-16T23:04:47.827',
						transactionDate: '2025-10-16T22:29:03',
						coinCode: 'DOGE',
						coinAmount: 1.21325459,
						fiatAmount: 0.228214,
						fromWallet: 'DFLwLo64zwmY68KwZjpYaVF5av3gYUjSRj',
						fromWalletURL: 'https://dogechain.info/address/DFLwLo64zwmY68KwZjpYaVF5av3gYUjSRj',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '88aba44478714167e2086b0c6d5d2f1a6913695de4ac5c4fe12e62fc1429302a',
						txURL: 'https://dogechain.info/tx/88aba44478714167e2086b0c6d5d2f1a6913695de4ac5c4fe12e62fc1429302a',
						confirmations: 8
					},
					{
						id: 31094,
						poolTypeID: 3,
						createDate: '2025-10-16T00:34:14.937',
						transactionDate: '2025-10-15T21:00:26',
						coinCode: 'DOGE',
						coinAmount: 105212.06072194,
						fiatAmount: 20636.316912,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '90480c9fedec55fcfa60a1b1c6593dc451c7babcfed0e6833a9bd119713fa3fe',
						txURL: 'https://dogechain.info/tx/90480c9fedec55fcfa60a1b1c6593dc451c7babcfed0e6833a9bd119713fa3fe',
						confirmations: 28
					},
					{
						id: 31011,
						poolTypeID: 3,
						createDate: '2025-10-15T00:46:43.38',
						transactionDate: '2025-10-14T21:00:36',
						coinCode: 'DOGE',
						coinAmount: 85837.82672943,
						fiatAmount: 17372.219749,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '7807cd1ca132f61273bcdb874472bf5c98ee4948093b0d4d6501a89939128988',
						txURL: 'https://dogechain.info/tx/7807cd1ca132f61273bcdb874472bf5c98ee4948093b0d4d6501a89939128988',
						confirmations: 19
					},
					{
						id: 30950,
						poolTypeID: 3,
						createDate: '2025-10-14T00:32:49.73',
						transactionDate: '2025-10-13T21:00:48',
						coinCode: 'DOGE',
						coinAmount: 86845.65118572,
						fiatAmount: 18402.097887,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'fa435c2e73fc3ecd56bc84362223825cd46b533aefaf149ce4a2a9dac3f96c59',
						txURL: 'https://dogechain.info/tx/fa435c2e73fc3ecd56bc84362223825cd46b533aefaf149ce4a2a9dac3f96c59',
						confirmations: 31
					},
					{
						id: 30925,
						poolTypeID: 1,
						createDate: '2025-10-13T22:55:16.483',
						transactionDate: '2025-10-13T22:29:02',
						coinCode: 'DOGE',
						coinAmount: 1.12025787,
						fiatAmount: 0.234398,
						fromWallet: 'D6PA11BmaQK8Qc7eFco6EZ5tMqQ6gLCtYZ',
						fromWalletURL: 'https://dogechain.info/address/D6PA11BmaQK8Qc7eFco6EZ5tMqQ6gLCtYZ',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '89451a5f08255651bb028cec5f5e92a1f0e7f7db9545abb32f045804a1a45ef1',
						txURL: 'https://dogechain.info/tx/89451a5f08255651bb028cec5f5e92a1f0e7f7db9545abb32f045804a1a45ef1',
						confirmations: 18
					},
					{
						id: 30876,
						poolTypeID: 3,
						createDate: '2025-10-13T00:30:45.667',
						transactionDate: '2025-10-12T21:00:54',
						coinCode: 'DOGE',
						coinAmount: 90054.0064992,
						fiatAmount: 18581.772368,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '29382465a7eeacd918baf3d6aacd00295754ec4842cd1dca2bdcef8358fd8390',
						txURL: 'https://dogechain.info/tx/29382465a7eeacd918baf3d6aacd00295754ec4842cd1dca2bdcef8358fd8390',
						confirmations: 20
					},
					{
						id: 30803,
						poolTypeID: 3,
						createDate: '2025-10-12T00:07:21.89',
						transactionDate: '2025-10-11T21:01:09',
						coinCode: 'DOGE',
						coinAmount: 89452.4457487,
						fiatAmount: 16297.95712,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'ab69024989202730b25f97ec4d15b14f560a4a36bc35009c4d04f1638065a4a4',
						txURL: 'https://dogechain.info/tx/ab69024989202730b25f97ec4d15b14f560a4a36bc35009c4d04f1638065a4a4',
						confirmations: 22
					},
					{
						id: 30751,
						poolTypeID: 3,
						createDate: '2025-10-11T01:05:56.99',
						transactionDate: '2025-10-10T21:00:20',
						coinCode: 'DOGE',
						coinAmount: 90921.30753753,
						fiatAmount: 17312.120762,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'ac382c95545398625e285bcc4e18b31346aac10e743d2fdb4dab051432b3cf4d',
						txURL: 'https://dogechain.info/tx/ac382c95545398625e285bcc4e18b31346aac10e743d2fdb4dab051432b3cf4d',
						confirmations: 24
					},
					{
						id: 30648,
						poolTypeID: 3,
						createDate: '2025-10-10T00:10:22.953',
						transactionDate: '2025-10-09T21:00:31',
						coinCode: 'DOGE',
						coinAmount: 90566.41510392,
						fiatAmount: 22439.437198,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						toWalletURL: 'https://dogechain.info/address/DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'f302495c65ac7d8d2ed5c0a589bb79193a32032cbe89f654bef0d965eccc1802',
						txURL: 'https://dogechain.info/tx/f302495c65ac7d8d2ed5c0a589bb79193a32032cbe89f654bef0d965eccc1802',
						confirmations: 15
					}
				];

				data.candles = [
					{
						coinCode: 'LTC',
						label: 'Wed Oct 01',
						fiatPerG: 0.12898,
						coinPerG: 0.00122,
						avghashrate: 2785.73529,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Thu Oct 02',
						fiatPerG: 0.14,
						coinPerG: 0.00118,
						avghashrate: 2793.22158,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Fri Oct 03',
						fiatPerG: 0.13755,
						coinPerG: 0.00116,
						avghashrate: 2790.46842,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Sat Oct 04',
						fiatPerG: 0.13917,
						coinPerG: 0.00117,
						avghashrate: 2793.72125,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Sun Oct 05',
						fiatPerG: 0.14174,
						coinPerG: 0.00117,
						avghashrate: 2794.96154,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Mon Oct 06',
						fiatPerG: 0.14186,
						coinPerG: 0.0012,
						avghashrate: 2792.71667,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Tue Oct 07',
						fiatPerG: 0.14119,
						coinPerG: 0.0012,
						avghashrate: 2793.83842,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Wed Oct 08',
						fiatPerG: 0.13995,
						coinPerG: 0.0012,
						avghashrate: 2790.51504,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Thu Oct 09',
						fiatPerG: 0.13846,
						coinPerG: 0.00117,
						avghashrate: 2764.72954,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Fri Oct 10',
						fiatPerG: 0.14963,
						coinPerG: 0.00118,
						avghashrate: 2799.15375,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Sat Oct 11',
						fiatPerG: 0.11161,
						coinPerG: 0.00117,
						avghashrate: 2794.77842,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Sun Oct 12',
						fiatPerG: 0.10711,
						coinPerG: 0.00116,
						avghashrate: 2798.57979,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Mon Oct 13',
						fiatPerG: 0.11183,
						coinPerG: 0.00114,
						avghashrate: 2792.54429,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Tue Oct 14',
						fiatPerG: 0.11272,
						coinPerG: 0.00114,
						avghashrate: 2794.82888,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Wed Oct 15',
						fiatPerG: 0.10961,
						coinPerG: 0.00114,
						avghashrate: 2797.72517,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Thu Oct 16',
						fiatPerG: 0.103175,
						coinPerG: 0.0011,
						avghashrate: 2799.127435,
						kwUsed: 50470.8
					},
					{
						coinCode: 'LTC',
						label: 'Sat Oct 18',
						fiatPerG: 0.09949,
						coinPerG: 0.0011,
						avghashrate: 2795.02154,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Sun Oct 19',
						fiatPerG: 0.10083,
						coinPerG: 0.00111,
						avghashrate: 2798.55333,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Mon Oct 20',
						fiatPerG: 0.105135,
						coinPerG: 0.00113,
						avghashrate: 2802.065625,
						kwUsed: 50470.8
					},
					{
						coinCode: 'LTC',
						label: 'Wed Oct 22',
						fiatPerG: 0.10408,
						coinPerG: 0.00113,
						avghashrate: 2092.90222,
						kwUsed: 25235.4
					},
					{
						coinCode: 'LTC',
						label: 'Fri Nov 07',
						fiatPerG: 0.78529,
						coinPerG: 0.00782,
						avghashrate: 2729.489965,
						kwUsed: 419538.525
					},
					{
						coinCode: 'LTC',
						label: 'Sat Nov 08',
						fiatPerG: 0.22242,
						coinPerG: 0.00222,
						avghashrate: 2818.1651,
						kwUsed: 29441.3
					},
					{
						coinCode: 'LTC',
						label: 'Mon Nov 10',
						fiatPerG: 0.23432,
						coinPerG: 0.0022,
						avghashrate: 2820.03062,
						kwUsed: 36801.625
					}
				];
			}
			_PoolStore.payouts = data;
			await storeUpdate(PoolStore, { payouts: data }, { replace: false });
			await PoolUIStoreUpdate({ loadingAssets: false, payoutsKey: new Date().getTime() }, { replace: false });
			console.log(data);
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
				res = {
					LatestActiveMiners: 0,
					LatestHashrate: 0,
					LatestTimestamp: '0001-01-01T00:00:00',
					categories: [
						'Fri 15',
						'Fri 16',
						'Fri 17',
						'Fri 18',
						'Fri 19',
						'Fri 20',
						'Fri 21',
						'Fri 22',
						'Fri 23',
						'Sat 00',
						'Sat 01',
						'Sat 02',
						'Sat 03',
						'Sat 04',
						'Sat 05',
						'Sat 06',
						'Sat 07',
						'Sat 08',
						'Sat 09',
						'Sat 10',
						'Sat 11',
						'Sat 12',
						'Sat 13',
						'Sat 14',
						'Sat 15',
						'Sat 16',
						'Sat 17',
						'Sat 18',
						'Sat 19',
						'Sat 20',
						'Sat 21',
						'Sat 22',
						'Sat 23',
						'Sun 00',
						'Sun 01',
						'Sun 02',
						'Sun 03',
						'Sun 04',
						'Sun 05',
						'Sun 06',
						'Sun 07',
						'Sun 08',
						'Sun 09',
						'Sun 10',
						'Sun 11',
						'Sun 12',
						'Sun 13',
						'Sun 14',
						'Sun 15',
						'Sun 16',
						'Sun 17',
						'Sun 18',
						'Sun 19',
						'Sun 20',
						'Sun 21',
						'Sun 22',
						'Sun 23',
						'Mon 00',
						'Mon 01',
						'Mon 02',
						'Mon 03',
						'Mon 04',
						'Mon 05',
						'Mon 06',
						'Mon 07',
						'Mon 08',
						'Mon 09',
						'Mon 10',
						'Mon 11',
						'Mon 12',
						'Mon 13',
						'Mon 14'
					],
					hashrateData: [
						22.57, 22.66, 22.67, 22.7, 22.67, 22.72, 22.67, 22.72, 22.72, 22.67, 22.7, 22.62, 22.7, 22.69, 22.68, 22.71, 22.67, 22.67, 22.68, 22.73, 22.67, 22.69, 22.67, 22.69, 22.63, 22.64, 22.65,
						22.66, 22.65, 22.69, 22.67, 22.66, 22.68, 22.7, 22.66, 22.67, 22.7, 22.69, 22.65, 22.71, 22.64, 22.71, 22.69, 22.66, 22.66, 22.68, 22.62, 22.61, 22.6, 22.55, 22.57, 22.64, 22.62, 22.64,
						22.66, 22.65, 22.63, 22.68, 22.66, 22.7, 22.65, 22.66, 22.61, 22.67, 22.66, 22.68, 22.66, 22.67, 22.68, 22.64, 22.66, 22.69
					],
					hashratePresentation: 'T',
					workerHashratePresentation: '',
					activeMinerData: [
						2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516,
						2516, 2516, 2516, 2516, 2516, 2516, 2516, 2516, 2515, 2516, 2515, 2516, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515, 2515,
						2515, 2515, 2515, 2515, 2515, 2515, 2515, 2516, 2516, 2516
					],
					poolURLs: [],
					workers: [],
					assetsCount: 0
				} as any;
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

		if (type !== 'workers') {
			if (!_PoolUIStore.exportDateFrom || !_PoolUIStore.exportDateTo) {
				return;
			}
		}

		const request = await fetch.POSTJSONSILENT(
			apiEndpoint,
			{ nftID: _PoolStore.selectedPackageID, responseType: _PoolUIStore.exportResponseType, fromDt: _PoolUIStore.exportDateFrom || undefined, toDt: _PoolUIStore.exportDateTo || undefined },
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
	mode: 0 | 1 = 0; // Manager = 0 / Owner = 1
	assetsFilters: assetsFilters = {
		activeStatus: 'all',
		highRejectRate: false,
		highReconnects: false
	};
	assets: iGetNFTAssetResult = {} as iGetNFTAssetResult;

	poolPackages: iPoolPackagesResult = {} as iPoolPackagesResult;
	selectedPackageID: number = 0;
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
		{ text: '3M Total', id: 'totalAmount3m', dataType: 'numberFormatted', sortable: true },
		{ text: '3M Transactions', id: 'totalTransactions3m', dataType: 'numberFormatted', sortable: true }
	];
}
