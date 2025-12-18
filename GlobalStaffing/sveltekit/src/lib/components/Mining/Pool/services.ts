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
				machineStats = {
					"LatestActiveMiners": 0,
					"LatestHashrate": 0,
					"LatestTimestamp": "0001-01-01T00:00:00",
					"categories": [
						"Fri 16 PM",
						"Fri 17 PM",
						"Fri 18 PM",
						"Fri 19 PM",
						"Fri 20 PM",
						"Fri 21 PM",
						"Fri 22 PM",
						"Fri 23 PM",
						"Sat 00 AM",
						"Sat 01 AM",
						"Sat 02 AM",
						"Sat 03 AM",
						"Sat 04 AM",
						"Sat 05 AM",
						"Sat 06 AM",
						"Sat 07 AM",
						"Sat 08 AM",
						"Sat 09 AM",
						"Sat 10 AM",
						"Sat 11 AM",
						"Sat 12 PM",
						"Sat 13 PM",
						"Sat 14 PM",
						"Sat 15 PM",
						"Sat 16 PM",
						"Sat 17 PM",
						"Sat 18 PM",
						"Sat 19 PM",
						"Sat 20 PM",
						"Sat 21 PM",
						"Sat 22 PM",
						"Sat 23 PM",
						"Sun 00 AM",
						"Sun 01 AM",
						"Sun 02 AM",
						"Sun 03 AM",
						"Sun 04 AM",
						"Sun 05 AM",
						"Sun 06 AM",
						"Sun 07 AM",
						"Sun 08 AM",
						"Sun 09 AM",
						"Sun 10 AM",
						"Sun 11 AM",
						"Sun 12 PM",
						"Sun 13 PM",
						"Sun 14 PM",
						"Sun 15 PM",
						"Sun 16 PM",
						"Sun 17 PM",
						"Sun 18 PM",
						"Sun 19 PM",
						"Sun 20 PM",
						"Sun 21 PM",
						"Sun 22 PM",
						"Sun 23 PM",
						"Mon 00 AM",
						"Mon 01 AM",
						"Mon 02 AM",
						"Mon 03 AM",
						"Mon 04 AM",
						"Mon 05 AM",
						"Mon 06 AM",
						"Mon 07 AM",
						"Mon 08 AM",
						"Mon 09 AM",
						"Mon 10 AM",
						"Mon 11 AM",
						"Mon 12 PM",
						"Mon 13 PM",
						"Mon 14 PM"
					],
					"hashrateData": [
						8977,
						8821,
						9006,
						8975,
						8955,
						8958,
						8964,
						8882,
						8675,
						8780,
						8873,
						8921,
						8913,
						8877,
						8860,
						8879,
						8909,
						8883,
						8934,
						8897,
						8745,
						8760,
						8915,
						8885,
						8950,
						8922,
						8903,
						8931,
						8913,
						8908,
						8903,
						8906,
						8733,
						8746,
						8932,
						8920,
						8873,
						8602,
						8885,
						8881,
						8898,
						8876,
						8846,
						8869,
						8611,
						8687,
						8885,
						8868,
						8874,
						8841,
						8814,
						5943,
						465,
						22,
						22,
						22,
						42,
						43,
						42,
						43,
						42,
						43,
						42,
						41,
						42,
						2851,
						6978,
						7564,
						7662,
						8055,
						8256
					],
					"hashratePresentation": "T",
					"workerHashratePresentation": "",
					"activeMinerData": [
						417,
						417,
						417,
						417,
						417,
						416,
						416,
						416,
						416,
						415,
						415,
						415,
						415,
						415,
						414,
						414,
						414,
						414,
						414,
						414,
						414,
						414,
						414,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						413,
						412,
						412,
						412,
						412,
						412,
						412,
						412,
						412,
						412,
						396,
						1,
						1,
						1,
						1,
						2,
						2,
						2,
						2,
						2,
						2,
						2,
						2,
						2,
						331,
						345,
						371,
						384,
						384
					],
					"rejectRateData": [
						0.16,
						0.051,
						0.001,
						0.267,
						0.043,
						0.069,
						0.194,
						0.254,
						0.607,
						0.247,
						0.245,
						0.175,
						0.18,
						0.626,
						0.401,
						0.355,
						0.011,
						0.405,
						0.006,
						0.016,
						0.621,
						0.26,
						0.005,
						0.018,
						0.011,
						0,
						0.119,
						0.036,
						0.012,
						0.009,
						0.329,
						0.144,
						0.272,
						0.439,
						0,
						0,
						0,
						0.032,
						0.103,
						0.001,
						0.115,
						0.072,
						0.478,
						0.141,
						0.469,
						0.21,
						0.001,
						0.002,
						0.11,
						0.437,
						0.406,
						3.481,
						2.368,
						0,
						0,
						0.697,
						0.294,
						0,
						0.097,
						0,
						0,
						0,
						0,
						0.24,
						0.285,
						0.208,
						0.185,
						1.89,
						0.701,
						0.33,
						0.018
					],
					"poolURLs": [],
					"workers": [],
					"assetsCount": 0
				} as any
			}
			console.log('machineStats', machineStats);
			return machineStats;
		} else {
			return undefined;
		}
	};

	viewInit = async (setURL: boolean = false, config:{tabSwitch?: boolean} = {}) => {
		const {tabSwitch = false} = config;
		const _PoolUIStore = get(PoolUIStore);
		const _PoolStore = get(PoolStore);
		if (setURL) {
			pushParams(new URLSearchParams({ view: _PoolUIStore.view.toString() }));
		}

		// _PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
		// await storeUpdate(PoolStore, _PoolStore, { replace: true });

		if (_PoolUIStore.view === 'workers') {
			await this.workersInit();
		} else if (_PoolUIStore.view === 'earnings') {
			if (_PoolStore.filterCoinCode === 'all') {
				_PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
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
						"id": 34871,
						"poolTypeID": 7,
						"createDate": "2025-12-12T02:14:39.66",
						"transactionDate": "2025-12-12T02:00:07",
						"coinCode": "DOGE",
						"coinAmount": 9952.54612739,
						"fiatAmount": 1402.06,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "4956ff284a1da618b2146f5288aca2a3ca0471838f60bdfe11d4e11ef45cb25e",
						"txURL": "https://dogechain.info/tx/4956ff284a1da618b2146f5288aca2a3ca0471838f60bdfe11d4e11ef45cb25e",
						"confirmations": 7
					},
					{
						"id": 34755,
						"poolTypeID": 7,
						"createDate": "2025-12-10T08:53:21.85",
						"transactionDate": "2025-12-10T02:04:57",
						"coinCode": "DOGE",
						"coinAmount": 9956.13688646455,
						"fiatAmount": 1453.74,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DHJjrbh7R85uKZLwzUbLNtKfiQxXfmgGZJ",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DHJjrbh7R85uKZLwzUbLNtKfiQxXfmgGZJ",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "6e0aa9330a62f7a602c2732dbb8205adb13de0a3e97d0cc1134badc81a9fc4de",
						"txURL": "https://dogechain.info/tx/6e0aa9330a62f7a602c2732dbb8205adb13de0a3e97d0cc1134badc81a9fc4de",
						"confirmations": 375
					},
					{
						"id": 34672,
						"poolTypeID": 7,
						"createDate": "2025-12-09T02:04:45.727",
						"transactionDate": "2025-12-09T02:00:57",
						"coinCode": "DOGE",
						"coinAmount": 29874.412822151753,
						"fiatAmount": 4188.84,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DCzq9q5NFk79P1kfLHXGmko339W7eUMf2U",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DCzq9q5NFk79P1kfLHXGmko339W7eUMf2U",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "c6dd21c366afbcf61749df9c810c12b99fec9dd5bff17b1c2e4d3cd3259acada",
						"txURL": "https://dogechain.info/tx/c6dd21c366afbcf61749df9c810c12b99fec9dd5bff17b1c2e4d3cd3259acada",
						"confirmations": 18
					},
					{
						"id": 34624,
						"poolTypeID": 7,
						"createDate": "2025-12-08T02:08:42.357",
						"transactionDate": "2025-12-08T02:04:02",
						"coinCode": "DOGE",
						"coinAmount": 9958.16888678765,
						"fiatAmount": 1414.9,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "d767970ba0688758b7b56279a3610b49c98793cfceb9573d65a5ed5d8db19e5f",
						"txURL": "https://dogechain.info/tx/d767970ba0688758b7b56279a3610b49c98793cfceb9573d65a5ed5d8db19e5f",
						"confirmations": 16
					},
					{
						"id": 34559,
						"poolTypeID": 7,
						"createDate": "2025-12-07T02:14:18.033",
						"transactionDate": "2025-12-07T02:07:25",
						"coinCode": "DOGE",
						"coinAmount": 9969.5982093758,
						"fiatAmount": 1395.39,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DKA8aKYe9CdVSD6JUUdCqfbshX9eZVpRUn",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DKA8aKYe9CdVSD6JUUdCqfbshX9eZVpRUn",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "bf022e10222d6d3edef93b0088078d4dc6af63b2b6544deef6d74da18a0d9bde",
						"txURL": "https://dogechain.info/tx/bf022e10222d6d3edef93b0088078d4dc6af63b2b6544deef6d74da18a0d9bde",
						"confirmations": 18
					},
					{
						"id": 34492,
						"poolTypeID": 7,
						"createDate": "2025-12-06T02:19:57.17",
						"transactionDate": "2025-12-06T02:04:24",
						"coinCode": "DOGE",
						"coinAmount": 9955.30708967765,
						"fiatAmount": 1387.12,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D6kacmqPvzjHiAgeQmer4Wdf4Q9EgeoxSH",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D6kacmqPvzjHiAgeQmer4Wdf4Q9EgeoxSH",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "3d879432ed008db23c5187d0ca522f8025b0b6e05f954da9447a4abf618ba205",
						"txURL": "https://dogechain.info/tx/3d879432ed008db23c5187d0ca522f8025b0b6e05f954da9447a4abf618ba205",
						"confirmations": 14
					},
					{
						"id": 34344,
						"poolTypeID": 7,
						"createDate": "2025-12-04T02:11:33.127",
						"transactionDate": "2025-12-04T02:05:06",
						"coinCode": "DOGE",
						"coinAmount": 9962.0619734282,
						"fiatAmount": 1489.47,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "daade77b7b75deb8f197e45a76fa930baedb60bc19c35278c170e7c4c3ada054",
						"txURL": "https://dogechain.info/tx/daade77b7b75deb8f197e45a76fa930baedb60bc19c35278c170e7c4c3ada054",
						"confirmations": 12
					},
					{
						"id": 34280,
						"poolTypeID": 7,
						"createDate": "2025-12-03T02:16:51.903",
						"transactionDate": "2025-12-03T02:01:46",
						"coinCode": "DOGE",
						"coinAmount": 9979.8473558472,
						"fiatAmount": 1503.71,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D8YS9VFw7pYCBK3D9ejY1ndbxSFFfzDky5",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D8YS9VFw7pYCBK3D9ejY1ndbxSFFfzDky5",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "6bc42e27b4721c9471bcb9b5e161f48b1360d188a516beb9d7a5b8cff8d04729",
						"txURL": "https://dogechain.info/tx/6bc42e27b4721c9471bcb9b5e161f48b1360d188a516beb9d7a5b8cff8d04729",
						"confirmations": 14
					},
					{
						"id": 34213,
						"poolTypeID": 7,
						"createDate": "2025-12-02T02:22:13.02",
						"transactionDate": "2025-12-02T02:07:28",
						"coinCode": "DOGE",
						"coinAmount": 9951.0259857726,
						"fiatAmount": 1349.5,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DKzQscUhcKGXA7ZV6Ymr7WqaEdoAFoGBTv",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DKzQscUhcKGXA7ZV6Ymr7WqaEdoAFoGBTv",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "154627c831cd76ec1fd5068029aec8005b5b74a83aa8728e36c57c48e48d504b",
						"txURL": "https://dogechain.info/tx/154627c831cd76ec1fd5068029aec8005b5b74a83aa8728e36c57c48e48d504b",
						"confirmations": 10
					},
					{
						"id": 34146,
						"poolTypeID": 7,
						"createDate": "2025-12-01T02:12:46.733",
						"transactionDate": "2025-12-01T02:02:18",
						"coinCode": "DOGE",
						"coinAmount": 9950.43008875,
						"fiatAmount": 1364.15,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "8f20f79fbd33a1f5d5727c63df9557f41eeb2ecd3b1ddad3d36ccfcc30444cab",
						"txURL": "https://dogechain.info/tx/8f20f79fbd33a1f5d5727c63df9557f41eeb2ecd3b1ddad3d36ccfcc30444cab",
						"confirmations": 20
					},
					{
						"id": 34109,
						"poolTypeID": 7,
						"createDate": "2025-11-30T02:20:59.3",
						"transactionDate": "2025-11-30T02:07:41",
						"coinCode": "DOGE",
						"coinAmount": 9953.47372580145,
						"fiatAmount": 1482.71,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DRFiUc9kBDVanwRRhJ5pUMMrrWdMvK2tCq",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DRFiUc9kBDVanwRRhJ5pUMMrrWdMvK2tCq",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "2520686fa38dea54fe49a17518a089f37c883406acadb577b41fc9bf2715229d",
						"txURL": "https://dogechain.info/tx/2520686fa38dea54fe49a17518a089f37c883406acadb577b41fc9bf2715229d",
						"confirmations": 11
					},
					{
						"id": 33953,
						"poolTypeID": 7,
						"createDate": "2025-11-28T02:09:45.133",
						"transactionDate": "2025-11-28T02:07:22",
						"coinCode": "DOGE",
						"coinAmount": 29879.2266004212,
						"fiatAmount": 4495.47,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DF7WYuxd58D9YKpFnRAPij5xvytJ72Jkob",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DF7WYuxd58D9YKpFnRAPij5xvytJ72Jkob",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "527e70959f504fadbfc7e1b69af48d85cdd146abb37cfcb36d2c362d5725e12a",
						"txURL": "https://dogechain.info/tx/527e70959f504fadbfc7e1b69af48d85cdd146abb37cfcb36d2c362d5725e12a",
						"confirmations": 17
					},
					{
						"id": 33875,
						"poolTypeID": 7,
						"createDate": "2025-11-27T02:10:20.78",
						"transactionDate": "2025-11-27T02:08:12",
						"coinCode": "DOGE",
						"coinAmount": 9967.76979947525,
						"fiatAmount": 1540.07,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "df6ae89b9455915c2a42959b0a2efe3e6d11e090448ded38854758d562414e6e",
						"txURL": "https://dogechain.info/tx/df6ae89b9455915c2a42959b0a2efe3e6d11e090448ded38854758d562414e6e",
						"confirmations": 14
					},
					{
						"id": 33755,
						"poolTypeID": 7,
						"createDate": "2025-11-25T02:20:57.493",
						"transactionDate": "2025-11-25T02:07:13",
						"coinCode": "DOGE",
						"coinAmount": 9909.7892832708,
						"fiatAmount": 1492.46,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D9aeQwE92M5dmgghprnjxJESsodtptqkEp",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D9aeQwE92M5dmgghprnjxJESsodtptqkEp",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "a40b3e89441e7e34e93fd7ffa143eeabdb6576ff4877eeb5fb63c0e9e8eff5ca",
						"txURL": "https://dogechain.info/tx/a40b3e89441e7e34e93fd7ffa143eeabdb6576ff4877eeb5fb63c0e9e8eff5ca",
						"confirmations": 10
					},
					{
						"id": 33584,
						"poolTypeID": 7,
						"createDate": "2025-11-22T02:12:39.157",
						"transactionDate": "2025-11-22T02:06:06",
						"coinCode": "DOGE",
						"coinAmount": 19805.5658218176,
						"fiatAmount": 2760.59,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DGwaZeJEBiTHcAd1FDNvR1sbuvYyzrpwBY",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DGwaZeJEBiTHcAd1FDNvR1sbuvYyzrpwBY",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "2420c6f305665d9c21664a4d6d39cc346c8cfeb469aae2f8d618c764cbff0cd3",
						"txURL": "https://dogechain.info/tx/2420c6f305665d9c21664a4d6d39cc346c8cfeb469aae2f8d618c764cbff0cd3",
						"confirmations": 15
					},
					{
						"id": 33398,
						"poolTypeID": 7,
						"createDate": "2025-11-20T02:08:18.07",
						"transactionDate": "2025-11-20T02:01:18",
						"coinCode": "DOGE",
						"coinAmount": 9916.8554297439,
						"fiatAmount": 1561.06,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "334baeed5d98d265b2e3d3f52c60f2b263f7805d5783502c65fe8b0fd11a4369",
						"txURL": "https://dogechain.info/tx/334baeed5d98d265b2e3d3f52c60f2b263f7805d5783502c65fe8b0fd11a4369",
						"confirmations": 18
					},
					{
						"id": 33293,
						"poolTypeID": 7,
						"createDate": "2025-11-18T02:05:46.607",
						"transactionDate": "2025-11-18T02:02:00",
						"coinCode": "DOGE",
						"coinAmount": 29714.6775978756,
						"fiatAmount": 4536.34,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D9HRG4udahsyo31Zs8EsBCj1CrbFgo4Tef",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D9HRG4udahsyo31Zs8EsBCj1CrbFgo4Tef",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "003b32a4e41770733b9086a94ab039fc8ee9311c9f0c21788189f3c3e70306e2",
						"txURL": "https://dogechain.info/tx/003b32a4e41770733b9086a94ab039fc8ee9311c9f0c21788189f3c3e70306e2",
						"confirmations": 17
					},
					{
						"id": 33196,
						"poolTypeID": 7,
						"createDate": "2025-11-16T02:11:03.147",
						"transactionDate": "2025-11-16T02:00:14",
						"coinCode": "DOGE",
						"coinAmount": 29728.4178908376,
						"fiatAmount": 4817.98,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D5uZsMWt984uLkZV7gXzfdTBNFVyoU1EQi",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D5uZsMWt984uLkZV7gXzfdTBNFVyoU1EQi",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "0cd157865a85ed4390ab5f5f7ba64b0e1580c17a1d4d1286e475b3e1bf36b0b7",
						"txURL": "https://dogechain.info/tx/0cd157865a85ed4390ab5f5f7ba64b0e1580c17a1d4d1286e475b3e1bf36b0b7",
						"confirmations": 17
					},
					{
						"id": 33140,
						"poolTypeID": 7,
						"createDate": "2025-11-15T02:10:19.02",
						"transactionDate": "2025-11-15T02:09:03",
						"coinCode": "DOGE",
						"coinAmount": 29753.9574575166,
						"fiatAmount": 4836.02,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "93737cd1ecfbca02c968bd58d6412b423270487fc24f8a928ecbfd5c476d0e09",
						"txURL": "https://dogechain.info/tx/93737cd1ecfbca02c968bd58d6412b423270487fc24f8a928ecbfd5c476d0e09",
						"confirmations": 16
					},
					{
						"id": 33055,
						"poolTypeID": 7,
						"createDate": "2025-11-14T00:14:59.287",
						"transactionDate": "2025-11-14T00:00:02",
						"coinCode": "DOGE",
						"coinAmount": 9900.4820127444,
						"fiatAmount": 1600.99,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DSkcsMB4VY47D4RvCZ73Evkdz1kcekEfLK",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DSkcsMB4VY47D4RvCZ73Evkdz1kcekEfLK",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "7ea9f3d09758bb6e6f9947024462db46d4258e556050da6ec07cb0345d70609e",
						"txURL": "https://dogechain.info/tx/7ea9f3d09758bb6e6f9947024462db46d4258e556050da6ec07cb0345d70609e",
						"confirmations": 15
					},
					{
						"id": 32989,
						"poolTypeID": 7,
						"createDate": "2025-11-13T00:14:35.943",
						"transactionDate": "2025-11-13T00:05:20",
						"coinCode": "DOGE",
						"coinAmount": 19852.3930235796,
						"fiatAmount": 3433.88,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DGw8JmpbZ4LBFKXjeSBcXguQxwsqFXwNpY",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DGw8JmpbZ4LBFKXjeSBcXguQxwsqFXwNpY",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "7ae54faaf54de84afa0d00ae911bef46e30f67aa9718799c7fe311beb75d87ec",
						"txURL": "https://dogechain.info/tx/7ae54faaf54de84afa0d00ae911bef46e30f67aa9718799c7fe311beb75d87ec",
						"confirmations": 7
					},
					{
						"id": 32832,
						"poolTypeID": 7,
						"createDate": "2025-11-10T04:01:05.437",
						"transactionDate": "2025-11-10T03:54:28",
						"coinCode": "DOGE",
						"coinAmount": 9916.0138913715,
						"fiatAmount": 1781.8859,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "4edf996065a64f775de68e52c17ea22c11a614a04220ca7521a6ea96e9f212d6",
						"txURL": "https://dogechain.info/tx/4edf996065a64f775de68e52c17ea22c11a614a04220ca7521a6ea96e9f212d6",
						"confirmations": 15
					},
					{
						"id": 32712,
						"poolTypeID": 7,
						"createDate": "2025-11-08T16:18:37.34",
						"transactionDate": "2025-11-08T16:07:36",
						"coinCode": "DOGE",
						"coinAmount": 9925.8799912668,
						"fiatAmount": 1731.1782,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D8F1SkyN36FDpW5h5ZUmjGapYN6sA2B4eV",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D8F1SkyN36FDpW5h5ZUmjGapYN6sA2B4eV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "9129a67fe24ac22d0018450af43fdc59eaea3a31a71bc5245f28dafb94465584",
						"txURL": "https://dogechain.info/tx/9129a67fe24ac22d0018450af43fdc59eaea3a31a71bc5245f28dafb94465584",
						"confirmations": 7
					},
					{
						"id": 32648,
						"poolTypeID": 7,
						"createDate": "2025-11-07T12:24:48.49",
						"transactionDate": "2025-11-07T12:19:34",
						"coinCode": "DOGE",
						"coinAmount": 168429.53210560282,
						"fiatAmount": 29651.013,
						"fromWallet": "DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"fromWalletURL": "https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "3a8a9f325cebd7260becaf1d9242a2dcee277b8bba9edb884945a2ff4693235d",
						"txURL": "https://dogechain.info/tx/3a8a9f325cebd7260becaf1d9242a2dcee277b8bba9edb884945a2ff4693235d",
						"confirmations": 19
					},
					{
						"id": 31536,
						"poolTypeID": 3,
						"createDate": "2025-10-22T00:49:32.297",
						"transactionDate": "2025-10-21T21:01:19",
						"coinCode": "DOGE",
						"coinAmount": 8313.2390808,
						"fiatAmount": 1605.5157,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "cb86152e6b0d2c6ba681eff9622eb556a3bd29d04009b2fa7fddd41c50e01ceb",
						"txURL": "https://dogechain.info/tx/cb86152e6b0d2c6ba681eff9622eb556a3bd29d04009b2fa7fddd41c50e01ceb",
						"confirmations": 22
					},
					{
						"id": 31458,
						"poolTypeID": 3,
						"createDate": "2025-10-20T23:37:07.27",
						"transactionDate": "2025-10-20T21:00:31",
						"coinCode": "DOGE",
						"coinAmount": 11155.1884637,
						"fiatAmount": 2207.4965,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "3038be326aa7dd39f1b47867090de59bc476afb2ec6f45de3c334f64fe90224a",
						"txURL": "https://dogechain.info/tx/3038be326aa7dd39f1b47867090de59bc476afb2ec6f45de3c334f64fe90224a",
						"confirmations": 29
					},
					{
						"id": 31405,
						"poolTypeID": 3,
						"createDate": "2025-10-20T00:51:21.57",
						"transactionDate": "2025-10-19T21:00:42",
						"coinCode": "DOGE",
						"coinAmount": 10912.83670916,
						"fiatAmount": 2108.4646,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "2603212a08f9c52bb698d025c68cb385edb948d880ebae7c346c0a98c0a520a8",
						"txURL": "https://dogechain.info/tx/2603212a08f9c52bb698d025c68cb385edb948d880ebae7c346c0a98c0a520a8",
						"confirmations": 26
					},
					{
						"id": 31339,
						"poolTypeID": 3,
						"createDate": "2025-10-19T00:43:18.133",
						"transactionDate": "2025-10-18T21:00:51",
						"coinCode": "DOGE",
						"coinAmount": 11043.09825798,
						"fiatAmount": 2070.3417,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "6eb94b0b491a4f2e102ecf57068a3b90d3d761d74cfd431bd0b52e4e5445449f",
						"txURL": "https://dogechain.info/tx/6eb94b0b491a4f2e102ecf57068a3b90d3d761d74cfd431bd0b52e4e5445449f",
						"confirmations": 24
					},
					{
						"id": 31255,
						"poolTypeID": 3,
						"createDate": "2025-10-18T00:50:56.557",
						"transactionDate": "2025-10-17T21:01:04",
						"coinCode": "DOGE",
						"coinAmount": 11322.16376358,
						"fiatAmount": 2104.7193,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "5962bad5fc5efca31f4945d6a646f397450fdde151826ac278681c2a28f1aa80",
						"txURL": "https://dogechain.info/tx/5962bad5fc5efca31f4945d6a646f397450fdde151826ac278681c2a28f1aa80",
						"confirmations": 31
					},
					{
						"id": 31170,
						"poolTypeID": 3,
						"createDate": "2025-10-16T23:21:50.837",
						"transactionDate": "2025-10-16T21:01:14",
						"coinCode": "DOGE",
						"coinAmount": 11231.02186455,
						"fiatAmount": 2122.0862,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "4e305683ece8d7c1a6fdf3773c1de73df58fffae02bc1a2b262dce6d62f1f74c",
						"txURL": "https://dogechain.info/tx/4e305683ece8d7c1a6fdf3773c1de73df58fffae02bc1a2b262dce6d62f1f74c",
						"confirmations": 21
					},
					{
						"id": 31104,
						"poolTypeID": 3,
						"createDate": "2025-10-16T00:34:48.777",
						"transactionDate": "2025-10-15T21:00:23",
						"coinCode": "DOGE",
						"coinAmount": 13072.72434026,
						"fiatAmount": 2564.0871,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "4ce204118d9cc4767e8f7999a5ec41bdd87fff106235be3e3aae9878c389b662",
						"txURL": "https://dogechain.info/tx/4ce204118d9cc4767e8f7999a5ec41bdd87fff106235be3e3aae9878c389b662",
						"confirmations": 28
					},
					{
						"id": 31021,
						"poolTypeID": 3,
						"createDate": "2025-10-15T00:47:42.43",
						"transactionDate": "2025-10-14T21:00:36",
						"coinCode": "DOGE",
						"coinAmount": 10685.3034794,
						"fiatAmount": 2162.5366,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "7807cd1ca132f61273bcdb874472bf5c98ee4948093b0d4d6501a89939128988",
						"txURL": "https://dogechain.info/tx/7807cd1ca132f61273bcdb874472bf5c98ee4948093b0d4d6501a89939128988",
						"confirmations": 23
					},
					{
						"id": 30968,
						"poolTypeID": 3,
						"createDate": "2025-10-14T00:33:43.317",
						"transactionDate": "2025-10-13T21:00:49",
						"coinCode": "DOGE",
						"coinAmount": 10755.24929787,
						"fiatAmount": 2278.976,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "b7daf258784ae2fa9eac1c7f737aff6901140998a66d06d1845b4b138c2fdfce",
						"txURL": "https://dogechain.info/tx/b7daf258784ae2fa9eac1c7f737aff6901140998a66d06d1845b4b138c2fdfce",
						"confirmations": 27
					},
					{
						"id": 30896,
						"poolTypeID": 3,
						"createDate": "2025-10-13T00:31:47.463",
						"transactionDate": "2025-10-12T21:00:54",
						"coinCode": "DOGE",
						"coinAmount": 11144.21994835,
						"fiatAmount": 2299.5019,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "29382465a7eeacd918baf3d6aacd00295754ec4842cd1dca2bdcef8358fd8390",
						"txURL": "https://dogechain.info/tx/29382465a7eeacd918baf3d6aacd00295754ec4842cd1dca2bdcef8358fd8390",
						"confirmations": 22
					},
					{
						"id": 30810,
						"poolTypeID": 3,
						"createDate": "2025-10-12T00:08:04.34",
						"transactionDate": "2025-10-11T21:01:07",
						"coinCode": "DOGE",
						"coinAmount": 11043.78421782,
						"fiatAmount": 2012.1431,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "2fd00edf2558a9ff581d0bbcc8a89220bf064b4f2075d625d92c13656917578d",
						"txURL": "https://dogechain.info/tx/2fd00edf2558a9ff581d0bbcc8a89220bf064b4f2075d625d92c13656917578d",
						"confirmations": 22
					},
					{
						"id": 30755,
						"poolTypeID": 3,
						"createDate": "2025-10-11T01:06:06.88",
						"transactionDate": "2025-10-10T21:00:19",
						"coinCode": "DOGE",
						"coinAmount": 11175.71563665,
						"fiatAmount": 2127.9428,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "ac382c95545398625e285bcc4e18b31346aac10e743d2fdb4dab051432b3cf4d",
						"txURL": "https://dogechain.info/tx/ac382c95545398625e285bcc4e18b31346aac10e743d2fdb4dab051432b3cf4d",
						"confirmations": 25
					},
					{
						"id": 30656,
						"poolTypeID": 3,
						"createDate": "2025-10-10T00:11:08.433",
						"transactionDate": "2025-10-09T21:00:34",
						"coinCode": "DOGE",
						"coinAmount": 11216.05378362,
						"fiatAmount": 2778.9764,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "160c9981a7e47954ab3fc836e581eaf29ac674e34afac121ff08ad249a1d9a81",
						"txURL": "https://dogechain.info/tx/160c9981a7e47954ab3fc836e581eaf29ac674e34afac121ff08ad249a1d9a81",
						"confirmations": 15
					},
					{
						"id": 30589,
						"poolTypeID": 3,
						"createDate": "2025-10-09T00:34:40.047",
						"transactionDate": "2025-10-08T21:00:45",
						"coinCode": "DOGE",
						"coinAmount": 12180.0725625,
						"fiatAmount": 3057.863,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "62d55773fd56127fa325e2243a488ad0024e52b70d68889c5af241a9ce9ea400",
						"txURL": "https://dogechain.info/tx/62d55773fd56127fa325e2243a488ad0024e52b70d68889c5af241a9ce9ea400",
						"confirmations": 15
					},
					{
						"id": 30542,
						"poolTypeID": 3,
						"createDate": "2025-10-08T00:12:10.03",
						"transactionDate": "2025-10-07T21:00:55",
						"coinCode": "DOGE",
						"coinAmount": 12128.62792033,
						"fiatAmount": 3009.0161,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "227ae24115625934d9c920c983bd4675d3849e4fcd8fb45bdf46c41917c117c9",
						"txURL": "https://dogechain.info/tx/227ae24115625934d9c920c983bd4675d3849e4fcd8fb45bdf46c41917c117c9",
						"confirmations": 28
					},
					{
						"id": 30475,
						"poolTypeID": 3,
						"createDate": "2025-10-07T00:18:12.973",
						"transactionDate": "2025-10-06T21:01:11",
						"coinCode": "DOGE",
						"coinAmount": 11418.40093245,
						"fiatAmount": 3015.9638,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "01383e3be0d20b08412555ffd4d54b7e791a6153796f9fa3cc48b53cb7bb3e3d",
						"txURL": "https://dogechain.info/tx/01383e3be0d20b08412555ffd4d54b7e791a6153796f9fa3cc48b53cb7bb3e3d",
						"confirmations": 33
					},
					{
						"id": 30389,
						"poolTypeID": 3,
						"createDate": "2025-10-06T00:52:15.443",
						"transactionDate": "2025-10-05T21:00:24",
						"coinCode": "DOGE",
						"coinAmount": 11625.37877536,
						"fiatAmount": 2927.5265,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "7cd39600cb451c741c82222b5ad01d15e438ade13a6cca027836479ee03d554b",
						"txURL": "https://dogechain.info/tx/7cd39600cb451c741c82222b5ad01d15e438ade13a6cca027836479ee03d554b",
						"confirmations": 23
					},
					{
						"id": 30311,
						"poolTypeID": 3,
						"createDate": "2025-10-05T00:24:46.583",
						"transactionDate": "2025-10-04T21:00:31",
						"coinCode": "DOGE",
						"coinAmount": 10802.47456944,
						"fiatAmount": 2695.9132,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "49e181d7859f5ecdeac560a3e2c2eeb73826b5b73e7ce1886e772f2e92bbde66",
						"txURL": "https://dogechain.info/tx/49e181d7859f5ecdeac560a3e2c2eeb73826b5b73e7ce1886e772f2e92bbde66",
						"confirmations": 15
					},
					{
						"id": 30226,
						"poolTypeID": 3,
						"createDate": "2025-10-04T00:01:38.85",
						"transactionDate": "2025-10-03T21:00:41",
						"coinCode": "DOGE",
						"coinAmount": 11237.01070934,
						"fiatAmount": 2862.7842,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "63c24f4138d196e920446e01cba06ed119f56c4245b0580a86e94b967b878b3c",
						"txURL": "https://dogechain.info/tx/63c24f4138d196e920446e01cba06ed119f56c4245b0580a86e94b967b878b3c",
						"confirmations": 11
					},
					{
						"id": 30150,
						"poolTypeID": 3,
						"createDate": "2025-10-03T00:11:20.817",
						"transactionDate": "2025-10-02T21:00:55",
						"coinCode": "DOGE",
						"coinAmount": 11872.79634268,
						"fiatAmount": 3073.2539,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "f6b5fbfbf2169ccc7cfdd6f500e219a7a73abb490f96a70e9da780048884ffed",
						"txURL": "https://dogechain.info/tx/f6b5fbfbf2169ccc7cfdd6f500e219a7a73abb490f96a70e9da780048884ffed",
						"confirmations": 11
					},
					{
						"id": 30104,
						"poolTypeID": 3,
						"createDate": "2025-10-02T03:11:11.11",
						"transactionDate": "2025-10-01T21:01:08",
						"coinCode": "DOGE",
						"coinAmount": 11908.34886384,
						"fiatAmount": 2952.1521,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "fd5b2e29ef8bc0f7058b4467937a27af654107c5e0c9b1f7dceece8e368f7757",
						"txURL": "https://dogechain.info/tx/fd5b2e29ef8bc0f7058b4467937a27af654107c5e0c9b1f7dceece8e368f7757",
						"confirmations": 16
					},
					{
						"id": 29996,
						"poolTypeID": 3,
						"createDate": "2025-10-01T00:36:23.97",
						"transactionDate": "2025-09-30T21:01:19",
						"coinCode": "DOGE",
						"coinAmount": 10289.32356484,
						"fiatAmount": 2382.4484,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "78d4aa8b47c451eaee0f3c9033cf55fa84c2e3f5a8671415226cee04b02db924",
						"txURL": "https://dogechain.info/tx/78d4aa8b47c451eaee0f3c9033cf55fa84c2e3f5a8671415226cee04b02db924",
						"confirmations": 16
					},
					{
						"id": 29941,
						"poolTypeID": 3,
						"createDate": "2025-09-30T00:29:12.247",
						"transactionDate": "2025-09-29T21:00:30",
						"coinCode": "DOGE",
						"coinAmount": 12358.64138925,
						"fiatAmount": 2869.8615,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "9c69dfc698586cdb6516025efaf533414d70f7998fb6bb53c9df5a3247372ad2",
						"txURL": "https://dogechain.info/tx/9c69dfc698586cdb6516025efaf533414d70f7998fb6bb53c9df5a3247372ad2",
						"confirmations": 21
					},
					{
						"id": 29841,
						"poolTypeID": 3,
						"createDate": "2025-09-29T00:32:00.237",
						"transactionDate": "2025-09-28T21:00:42",
						"coinCode": "DOGE",
						"coinAmount": 12789.35320242,
						"fiatAmount": 2993.6094,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "d60fb37af4613c9159ae2f77ede5ff78c2cd07ff39944cca76434a7bca82718b",
						"txURL": "https://dogechain.info/tx/d60fb37af4613c9159ae2f77ede5ff78c2cd07ff39944cca76434a7bca82718b",
						"confirmations": 33
					},
					{
						"id": 29772,
						"poolTypeID": 3,
						"createDate": "2025-09-27T23:52:55.273",
						"transactionDate": "2025-09-27T21:00:53",
						"coinCode": "DOGE",
						"coinAmount": 10941.68082724,
						"fiatAmount": 2490.5113,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "70c689625f544447ff12dd84a6e8a6a845baf97819f2cb99da79a1836e1e2032",
						"txURL": "https://dogechain.info/tx/70c689625f544447ff12dd84a6e8a6a845baf97819f2cb99da79a1836e1e2032",
						"confirmations": 17
					},
					{
						"id": 29739,
						"poolTypeID": 3,
						"createDate": "2025-09-27T00:34:28.813",
						"transactionDate": "2025-09-26T21:01:03",
						"coinCode": "DOGE",
						"coinAmount": 11778.64708608,
						"fiatAmount": 2719.3431,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "8794c10d31f99da067dd11f69718af26ea4798a89c536d7fe2d98b5f2566a8c4",
						"txURL": "https://dogechain.info/tx/8794c10d31f99da067dd11f69718af26ea4798a89c536d7fe2d98b5f2566a8c4",
						"confirmations": 28
					},
					{
						"id": 29632,
						"poolTypeID": 3,
						"createDate": "2025-09-25T23:22:08.283",
						"transactionDate": "2025-09-25T21:01:13",
						"coinCode": "DOGE",
						"coinAmount": 10973.6398167,
						"fiatAmount": 2473.3581,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "1d3e136dceb6c8797954999996bb2dd9b39d910d743276723b2266a87e389325",
						"txURL": "https://dogechain.info/tx/1d3e136dceb6c8797954999996bb2dd9b39d910d743276723b2266a87e389325",
						"confirmations": 27
					},
					{
						"id": 29571,
						"poolTypeID": 3,
						"createDate": "2025-09-25T00:36:43.307",
						"transactionDate": "2025-09-24T21:00:28",
						"coinCode": "DOGE",
						"coinAmount": 12046.2213344,
						"fiatAmount": 2861.598,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "89066033532221e6b545151086d2d8dcf5d74de8c56b12d903aa1b7157eb0553",
						"txURL": "https://dogechain.info/tx/89066033532221e6b545151086d2d8dcf5d74de8c56b12d903aa1b7157eb0553",
						"confirmations": 25
					},
					{
						"id": 29480,
						"poolTypeID": 3,
						"createDate": "2025-09-23T23:11:35.073",
						"transactionDate": "2025-09-23T21:00:39",
						"coinCode": "DOGE",
						"coinAmount": 12012.27807795,
						"fiatAmount": 2861.9327,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "c79752b3946156b28cd3787289ce2489fafde26b9641e900fe90e8900b75bdde",
						"txURL": "https://dogechain.info/tx/c79752b3946156b28cd3787289ce2489fafde26b9641e900fe90e8900b75bdde",
						"confirmations": 24
					},
					{
						"id": 29426,
						"poolTypeID": 3,
						"createDate": "2025-09-23T02:51:43.833",
						"transactionDate": "2025-09-22T21:00:49",
						"coinCode": "DOGE",
						"coinAmount": 12646.54364848,
						"fiatAmount": 3016.949,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "a66316171344c3d3f7bd03d187b5696249b464c95499664994502ab0ed31e561",
						"txURL": "https://dogechain.info/tx/a66316171344c3d3f7bd03d187b5696249b464c95499664994502ab0ed31e561",
						"confirmations": 24
					},
					{
						"id": 29341,
						"poolTypeID": 3,
						"createDate": "2025-09-22T00:13:59.71",
						"transactionDate": "2025-09-21T21:01:05",
						"coinCode": "DOGE",
						"coinAmount": 11537.5538658,
						"fiatAmount": 2871.6408,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "558a6fc4e92689832571ec57cacef28b7c756a0b2a76cb34394893f436d6dc5a",
						"txURL": "https://dogechain.info/tx/558a6fc4e92689832571ec57cacef28b7c756a0b2a76cb34394893f436d6dc5a",
						"confirmations": 25
					},
					{
						"id": 29307,
						"poolTypeID": 3,
						"createDate": "2025-09-21T01:07:48.977",
						"transactionDate": "2025-09-20T21:01:15",
						"coinCode": "DOGE",
						"coinAmount": 11885.923315,
						"fiatAmount": 3170.6863,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "4b61590b5bdcef3c897da1c31ecf6d9e0d83ae6a646bc8672b7d762b934c6263",
						"txURL": "https://dogechain.info/tx/4b61590b5bdcef3c897da1c31ecf6d9e0d83ae6a646bc8672b7d762b934c6263",
						"confirmations": 34
					},
					{
						"id": 29214,
						"poolTypeID": 3,
						"createDate": "2025-09-20T00:12:02.003",
						"transactionDate": "2025-09-19T21:00:29",
						"coinCode": "DOGE",
						"coinAmount": 11334.27613052,
						"fiatAmount": 2998.5367,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "44b45e207769f5dff6683ea99cb07f2fe3dff243305ed4463a24562b50c45776",
						"txURL": "https://dogechain.info/tx/44b45e207769f5dff6683ea99cb07f2fe3dff243305ed4463a24562b50c45776",
						"confirmations": 26
					},
					{
						"id": 29139,
						"poolTypeID": 3,
						"createDate": "2025-09-19T00:04:14.553",
						"transactionDate": "2025-09-18T21:00:42",
						"coinCode": "DOGE",
						"coinAmount": 10874.6236599,
						"fiatAmount": 3043.5599,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "a5512d23a420c1b4b111f360952bc67d508f5f1f119b977ed1fdfdac8a96d0b2",
						"txURL": "https://dogechain.info/tx/a5512d23a420c1b4b111f360952bc67d508f5f1f119b977ed1fdfdac8a96d0b2",
						"confirmations": 29
					},
					{
						"id": 29066,
						"poolTypeID": 3,
						"createDate": "2025-09-18T00:13:19.29",
						"transactionDate": "2025-09-17T21:00:53",
						"coinCode": "DOGE",
						"coinAmount": 12259.89774054,
						"fiatAmount": 3438.8222,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "65c800766b44064556971b46fb299e9166901808c76117db38bd2cfcbdd2fe3d",
						"txURL": "https://dogechain.info/tx/65c800766b44064556971b46fb299e9166901808c76117db38bd2cfcbdd2fe3d",
						"confirmations": 23
					},
					{
						"id": 28981,
						"poolTypeID": 3,
						"createDate": "2025-09-17T00:05:59.477",
						"transactionDate": "2025-09-16T21:01:07",
						"coinCode": "DOGE",
						"coinAmount": 11365.25858083,
						"fiatAmount": 3043.8817,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "87f8a136ef5649f66ab55770ee91eb5817f9a2fcf696ab6b3b33cdf2a2e31160",
						"txURL": "https://dogechain.info/tx/87f8a136ef5649f66ab55770ee91eb5817f9a2fcf696ab6b3b33cdf2a2e31160",
						"confirmations": 29
					},
					{
						"id": 28908,
						"poolTypeID": 3,
						"createDate": "2025-09-15T23:55:23.643",
						"transactionDate": "2025-09-15T21:00:18",
						"coinCode": "DOGE",
						"coinAmount": 11313.38060712,
						"fiatAmount": 3018.6765,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "91b5a43e4c8a9f1fe5ef57f17bc307078f3ab6b43fde16fdb840784ea45b251a",
						"txURL": "https://dogechain.info/tx/91b5a43e4c8a9f1fe5ef57f17bc307078f3ab6b43fde16fdb840784ea45b251a",
						"confirmations": 35
					},
					{
						"id": 28846,
						"poolTypeID": 3,
						"createDate": "2025-09-15T00:21:44.487",
						"transactionDate": "2025-09-14T21:00:30",
						"coinCode": "DOGE",
						"coinAmount": 12602.0420694,
						"fiatAmount": 3480.1606,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "5ff2c23aa3b9eb0378b84e7eccd96632d9f116e6ad224cf1c5099d6dbe635cf2",
						"txURL": "https://dogechain.info/tx/5ff2c23aa3b9eb0378b84e7eccd96632d9f116e6ad224cf1c5099d6dbe635cf2",
						"confirmations": 37
					},
					{
						"id": 28756,
						"poolTypeID": 3,
						"createDate": "2025-09-13T23:25:07.743",
						"transactionDate": "2025-09-13T21:00:44",
						"coinCode": "DOGE",
						"coinAmount": 11364.27868128,
						"fiatAmount": 3218.817,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "1aafb118e40de77d5be5004d5ec893f4cd35ba7122ceb955f681d981cb85eb81",
						"txURL": "https://dogechain.info/tx/1aafb118e40de77d5be5004d5ec893f4cd35ba7122ceb955f681d981cb85eb81",
						"confirmations": 29
					},
					{
						"id": 28688,
						"poolTypeID": 3,
						"createDate": "2025-09-13T00:07:06.19",
						"transactionDate": "2025-09-12T21:00:57",
						"coinCode": "DOGE",
						"coinAmount": 12078.37379034,
						"fiatAmount": 3361.7881,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "ceb0152b5874f3370bb7105c8eb8b4ae99bf697a7ba808b157b17a776af96de7",
						"txURL": "https://dogechain.info/tx/ceb0152b5874f3370bb7105c8eb8b4ae99bf697a7ba808b157b17a776af96de7",
						"confirmations": 27
					},
					{
						"id": 28603,
						"poolTypeID": 3,
						"createDate": "2025-09-11T23:23:05.16",
						"transactionDate": "2025-09-11T21:01:10",
						"coinCode": "DOGE",
						"coinAmount": 11841.51123247,
						"fiatAmount": 3079.9278,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "2f22707b21bc89c984f3476a95fd34b67e8a475e630731a2d6ed072d41b98243",
						"txURL": "https://dogechain.info/tx/2f22707b21bc89c984f3476a95fd34b67e8a475e630731a2d6ed072d41b98243",
						"confirmations": 21
					},
					{
						"id": 28546,
						"poolTypeID": 3,
						"createDate": "2025-09-11T00:49:53.153",
						"transactionDate": "2025-09-10T21:00:25",
						"coinCode": "DOGE",
						"coinAmount": 11734.3533945,
						"fiatAmount": 2868.9906,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "0109bf4c21b37adb99b07b49a50372f1d324d5f1fac53d598a17798a765dc093",
						"txURL": "https://dogechain.info/tx/0109bf4c21b37adb99b07b49a50372f1d324d5f1fac53d598a17798a765dc093",
						"confirmations": 22
					},
					{
						"id": 28455,
						"poolTypeID": 3,
						"createDate": "2025-09-09T22:59:43.043",
						"transactionDate": "2025-09-09T21:00:39",
						"coinCode": "DOGE",
						"coinAmount": 12642.20409966,
						"fiatAmount": 2996.0903,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "a681976aafa5304cbed519427299f31fba043a4fc17a2f79d3552b1d1c5b38fa",
						"txURL": "https://dogechain.info/tx/a681976aafa5304cbed519427299f31fba043a4fc17a2f79d3552b1d1c5b38fa",
						"confirmations": 8
					},
					{
						"id": 28395,
						"poolTypeID": 3,
						"createDate": "2025-09-09T02:55:45.373",
						"transactionDate": "2025-09-08T21:00:52",
						"coinCode": "DOGE",
						"coinAmount": 12190.40104826,
						"fiatAmount": 2881.7567,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "4eaf0770cf7495cf05b404f0712a1feb35c705ab2c00b12ca3038ca1f97039c4",
						"txURL": "https://dogechain.info/tx/4eaf0770cf7495cf05b404f0712a1feb35c705ab2c00b12ca3038ca1f97039c4",
						"confirmations": 35
					},
					{
						"id": 28331,
						"poolTypeID": 3,
						"createDate": "2025-09-07T23:51:28.057",
						"transactionDate": "2025-09-07T21:01:06",
						"coinCode": "DOGE",
						"coinAmount": 12349.1350632,
						"fiatAmount": 2794.6993,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "d5df1d208713dc0a451e76637f5cfc3ac5006f15d792e9b47e8dd037ba720b53",
						"txURL": "https://dogechain.info/tx/d5df1d208713dc0a451e76637f5cfc3ac5006f15d792e9b47e8dd037ba720b53",
						"confirmations": 18
					},
					{
						"id": 28286,
						"poolTypeID": 3,
						"createDate": "2025-09-07T02:20:53.653",
						"transactionDate": "2025-09-06T21:00:21",
						"coinCode": "DOGE",
						"coinAmount": 11877.15330318,
						"fiatAmount": 2560.4025,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "30fc3efd597b9261d33d0190181ad557dc14bcf85cf0c33eb4ef83af1c1eaf0e",
						"txURL": "https://dogechain.info/tx/30fc3efd597b9261d33d0190181ad557dc14bcf85cf0c33eb4ef83af1c1eaf0e",
						"confirmations": 24
					},
					{
						"id": 28192,
						"poolTypeID": 3,
						"createDate": "2025-09-06T00:44:27.077",
						"transactionDate": "2025-09-05T21:00:38",
						"coinCode": "DOGE",
						"coinAmount": 12874.28366752,
						"fiatAmount": 2788.3786,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "5882c270faef1ace02c5d35e2c3b2f93892ad8cbb3f1e6e378f20464dfc65a68",
						"txURL": "https://dogechain.info/tx/5882c270faef1ace02c5d35e2c3b2f93892ad8cbb3f1e6e378f20464dfc65a68",
						"confirmations": 19
					},
					{
						"id": 28106,
						"poolTypeID": 3,
						"createDate": "2025-09-04T23:55:03.95",
						"transactionDate": "2025-09-04T21:00:51",
						"coinCode": "DOGE",
						"coinAmount": 11495.43364215,
						"fiatAmount": 2436.769,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "b5b7233c226e2db9bf843e3579b17d6521dad398cb732841c01744d0c57c4e24",
						"txURL": "https://dogechain.info/tx/b5b7233c226e2db9bf843e3579b17d6521dad398cb732841c01744d0c57c4e24",
						"confirmations": 27
					},
					{
						"id": 28029,
						"poolTypeID": 3,
						"createDate": "2025-09-03T23:58:48.207",
						"transactionDate": "2025-09-03T21:01:07",
						"coinCode": "DOGE",
						"coinAmount": 12345.49735454,
						"fiatAmount": 2690.1059,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "d4f9b4d100269a0fd49511abe1bde309d46ca6e821aecc0993eb8291264bccb2",
						"txURL": "https://dogechain.info/tx/d4f9b4d100269a0fd49511abe1bde309d46ca6e821aecc0993eb8291264bccb2",
						"confirmations": 27
					},
					{
						"id": 27952,
						"poolTypeID": 3,
						"createDate": "2025-09-02T23:38:04.373",
						"transactionDate": "2025-09-02T21:01:15",
						"coinCode": "DOGE",
						"coinAmount": 13610.73887687,
						"fiatAmount": 2884.4494,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "f655f6a73fd921b9c26871dc64717e9180b9581bb61aa4745f74343cb0d19ccd",
						"txURL": "https://dogechain.info/tx/f655f6a73fd921b9c26871dc64717e9180b9581bb61aa4745f74343cb0d19ccd",
						"confirmations": 31
					},
					{
						"id": 27870,
						"poolTypeID": 3,
						"createDate": "2025-09-01T23:12:38.53",
						"transactionDate": "2025-09-01T21:00:25",
						"coinCode": "DOGE",
						"coinAmount": 12506.62085364,
						"fiatAmount": 2616.1019,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "ceb478ab7a4bc0a78a1ac08cc0bde0cbbd4b83fb7601830b5f73636b8d3c2ef4",
						"txURL": "https://dogechain.info/tx/ceb478ab7a4bc0a78a1ac08cc0bde0cbbd4b83fb7601830b5f73636b8d3c2ef4",
						"confirmations": 28
					},
					{
						"id": 27820,
						"poolTypeID": 3,
						"createDate": "2025-08-31T23:51:30.36",
						"transactionDate": "2025-08-31T21:00:39",
						"coinCode": "DOGE",
						"coinAmount": 11416.44321642,
						"fiatAmount": 2415.4005,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "f7fb1031a01a4e10fd0c91c00906a893acbb94389021d234539272eee7a9256b",
						"txURL": "https://dogechain.info/tx/f7fb1031a01a4e10fd0c91c00906a893acbb94389021d234539272eee7a9256b",
						"confirmations": 27
					},
					{
						"id": 27748,
						"poolTypeID": 3,
						"createDate": "2025-08-30T23:58:53.82",
						"transactionDate": "2025-08-30T21:00:53",
						"coinCode": "DOGE",
						"coinAmount": 12116.71064472,
						"fiatAmount": 2629.1071,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "480add765273aae8d593460e469dc16958c2fd327b9a0e0daee9e606a3005345",
						"txURL": "https://dogechain.info/tx/480add765273aae8d593460e469dc16958c2fd327b9a0e0daee9e606a3005345",
						"confirmations": 35
					},
					{
						"id": 27672,
						"poolTypeID": 3,
						"createDate": "2025-08-30T00:20:59.463",
						"transactionDate": "2025-08-29T21:01:05",
						"coinCode": "DOGE",
						"coinAmount": 10995.5026382,
						"fiatAmount": 2338.0814,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "510a9ac50e12bd6bd9a562db1d979f3a90920d5de3c84793b3f5b323c849c62f",
						"txURL": "https://dogechain.info/tx/510a9ac50e12bd6bd9a562db1d979f3a90920d5de3c84793b3f5b323c849c62f",
						"confirmations": 18
					},
					{
						"id": 27609,
						"poolTypeID": 3,
						"createDate": "2025-08-29T00:45:40.62",
						"transactionDate": "2025-08-28T21:00:18",
						"coinCode": "DOGE",
						"coinAmount": 11774.32415211,
						"fiatAmount": 2586.9176,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "b1169c477c9e1a8e5121853de651f5a79d031034762f524f1458b04d96378595",
						"txURL": "https://dogechain.info/tx/b1169c477c9e1a8e5121853de651f5a79d031034762f524f1458b04d96378595",
						"confirmations": 21
					},
					{
						"id": 27539,
						"poolTypeID": 3,
						"createDate": "2025-08-28T03:13:47.3",
						"transactionDate": "2025-08-27T21:00:34",
						"coinCode": "DOGE",
						"coinAmount": 11387.49093012,
						"fiatAmount": 2496.9373,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "1460072cffd6e82e2de77b8b34250cf33ee509658679ad2c66c2e848df61d221",
						"txURL": "https://dogechain.info/tx/1460072cffd6e82e2de77b8b34250cf33ee509658679ad2c66c2e848df61d221",
						"confirmations": 15
					},
					{
						"id": 27450,
						"poolTypeID": 3,
						"createDate": "2025-08-27T01:11:17.277",
						"transactionDate": "2025-08-26T21:00:45",
						"coinCode": "DOGE",
						"coinAmount": 11942.8485764,
						"fiatAmount": 2577.2555,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "1241b8da1c07593f99014d82167c0f447de66e8c1fa50b6698fc3c941a139c68",
						"txURL": "https://dogechain.info/tx/1241b8da1c07593f99014d82167c0f447de66e8c1fa50b6698fc3c941a139c68",
						"confirmations": 24
					},
					{
						"id": 27388,
						"poolTypeID": 3,
						"createDate": "2025-08-26T00:24:23.727",
						"transactionDate": "2025-08-25T21:00:58",
						"coinCode": "DOGE",
						"coinAmount": 11449.19887167,
						"fiatAmount": 2389.8062,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "b78a17db1a164a350cdcafb529e380d1c497fca097665ef1a8b513d9e6809b93",
						"txURL": "https://dogechain.info/tx/b78a17db1a164a350cdcafb529e380d1c497fca097665ef1a8b513d9e6809b93",
						"confirmations": 38
					},
					{
						"id": 27311,
						"poolTypeID": 3,
						"createDate": "2025-08-25T00:32:06.52",
						"transactionDate": "2025-08-24T21:01:15",
						"coinCode": "DOGE",
						"coinAmount": 12457.90187148,
						"fiatAmount": 2836.8104,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "2e1d63272a8eb8018b3db2d8cb271de45d2681d55763a4b67af8bcaab8e3ef4a",
						"txURL": "https://dogechain.info/tx/2e1d63272a8eb8018b3db2d8cb271de45d2681d55763a4b67af8bcaab8e3ef4a",
						"confirmations": 28
					},
					{
						"id": 27222,
						"poolTypeID": 3,
						"createDate": "2025-08-23T23:46:20.287",
						"transactionDate": "2025-08-23T21:00:30",
						"coinCode": "DOGE",
						"coinAmount": 12347.66177199,
						"fiatAmount": 2907.7993,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "150e7f23e1c8ca84de7e5ca86d6b105b14bec7680e13a57dad1abbaeebdf9523",
						"txURL": "https://dogechain.info/tx/150e7f23e1c8ca84de7e5ca86d6b105b14bec7680e13a57dad1abbaeebdf9523",
						"confirmations": 39
					},
					{
						"id": 27178,
						"poolTypeID": 3,
						"createDate": "2025-08-23T02:36:22.21",
						"transactionDate": "2025-08-22T21:00:44",
						"coinCode": "DOGE",
						"coinAmount": 12435.94867662,
						"fiatAmount": 2912.7678,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "79dc358c26e41e202d9703c7f059e592c41338b38a57d572194abf3863643977",
						"txURL": "https://dogechain.info/tx/79dc358c26e41e202d9703c7f059e592c41338b38a57d572194abf3863643977",
						"confirmations": 20
					},
					{
						"id": 27085,
						"poolTypeID": 3,
						"createDate": "2025-08-21T23:51:27.947",
						"transactionDate": "2025-08-21T21:00:58",
						"coinCode": "DOGE",
						"coinAmount": 11554.769915,
						"fiatAmount": 2483.3725,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "3fb4bd85f2e2b8eb7c30ed1796a864887fed9ce2f9ea897825f515cb155a9b03",
						"txURL": "https://dogechain.info/tx/3fb4bd85f2e2b8eb7c30ed1796a864887fed9ce2f9ea897825f515cb155a9b03",
						"confirmations": 29
					},
					{
						"id": 27006,
						"poolTypeID": 3,
						"createDate": "2025-08-21T00:14:54.08",
						"transactionDate": "2025-08-20T21:01:13",
						"coinCode": "DOGE",
						"coinAmount": 12655.3861863,
						"fiatAmount": 2792.9899,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "488bea0f706aa7f409693b26eb5dc20454c8163e388f85458ce146cc17796cfe",
						"txURL": "https://dogechain.info/tx/488bea0f706aa7f409693b26eb5dc20454c8163e388f85458ce146cc17796cfe",
						"confirmations": 34
					},
					{
						"id": 26937,
						"poolTypeID": 3,
						"createDate": "2025-08-20T00:05:35.87",
						"transactionDate": "2025-08-19T21:00:30",
						"coinCode": "DOGE",
						"coinAmount": 11451.1819035,
						"fiatAmount": 2392.2073,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "95d3d13e6dc6b7d6a2a5cbf21eacfb92ba7a7929126734c52b1a96f39410fb79",
						"txURL": "https://dogechain.info/tx/95d3d13e6dc6b7d6a2a5cbf21eacfb92ba7a7929126734c52b1a96f39410fb79",
						"confirmations": 24
					},
					{
						"id": 26899,
						"poolTypeID": 3,
						"createDate": "2025-08-19T08:34:02.797",
						"transactionDate": "2025-08-18T21:00:45",
						"coinCode": "DOGE",
						"coinAmount": 12257.98242069,
						"fiatAmount": 2722.4647,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "1ef00537b47df2be091b375a3d1fab20163a2c5ac2f698a10f0392eee117e766",
						"txURL": "https://dogechain.info/tx/1ef00537b47df2be091b375a3d1fab20163a2c5ac2f698a10f0392eee117e766",
						"confirmations": 507
					},
					{
						"id": 26797,
						"poolTypeID": 3,
						"createDate": "2025-08-17T23:56:05.577",
						"transactionDate": "2025-08-17T21:01:00",
						"coinCode": "DOGE",
						"coinAmount": 14467.12539544,
						"fiatAmount": 3324.0595,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "c358e0451f5017df0bed78e2987c3bb7b46868d948ea88f95840d05a556ee418",
						"txURL": "https://dogechain.info/tx/c358e0451f5017df0bed78e2987c3bb7b46868d948ea88f95840d05a556ee418",
						"confirmations": 34
					},
					{
						"id": 26734,
						"poolTypeID": 3,
						"createDate": "2025-08-17T01:04:51.717",
						"transactionDate": "2025-08-16T21:01:10",
						"coinCode": "DOGE",
						"coinAmount": 14034.90363638,
						"fiatAmount": 3212.6705,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "c1db223d03574b1d2595f84f63724033fb0d4c08169c4a46aa3fed0bc1e1bb70",
						"txURL": "https://dogechain.info/tx/c1db223d03574b1d2595f84f63724033fb0d4c08169c4a46aa3fed0bc1e1bb70",
						"confirmations": 20
					},
					{
						"id": 26658,
						"poolTypeID": 3,
						"createDate": "2025-08-16T00:36:59.683",
						"transactionDate": "2025-08-15T21:00:29",
						"coinCode": "DOGE",
						"coinAmount": 13529.06918379,
						"fiatAmount": 3152.1641,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "cabc75220090d0854ff70cb0ec28f6247215d05a9ee08225c0e2c52260208fb3",
						"txURL": "https://dogechain.info/tx/cabc75220090d0854ff70cb0ec28f6247215d05a9ee08225c0e2c52260208fb3",
						"confirmations": 18
					},
					{
						"id": 26553,
						"poolTypeID": 3,
						"createDate": "2025-08-14T23:19:42.753",
						"transactionDate": "2025-08-14T21:00:46",
						"coinCode": "DOGE",
						"coinAmount": 13580.89576164,
						"fiatAmount": 3037.7048,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "f4d2fb9d25c204986252bb000bf53cdfd98d54c3049733008eaafbf2d3db2054",
						"txURL": "https://dogechain.info/tx/f4d2fb9d25c204986252bb000bf53cdfd98d54c3049733008eaafbf2d3db2054",
						"confirmations": 19
					},
					{
						"id": 26492,
						"poolTypeID": 3,
						"createDate": "2025-08-13T23:33:04.993",
						"transactionDate": "2025-08-13T21:01:02",
						"coinCode": "DOGE",
						"coinAmount": 13802.18967168,
						"fiatAmount": 3370.1991,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "3ba0d8729cbed2cbbb801b8adae597a70977faaa1433ec6d2f980a562292d189",
						"txURL": "https://dogechain.info/tx/3ba0d8729cbed2cbbb801b8adae597a70977faaa1433ec6d2f980a562292d189",
						"confirmations": 18
					},
					{
						"id": 26420,
						"poolTypeID": 3,
						"createDate": "2025-08-12T23:23:14.603",
						"transactionDate": "2025-08-12T21:00:20",
						"coinCode": "DOGE",
						"coinAmount": 12456.9389997,
						"fiatAmount": 2898.1978,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "151bad576fac6da1d406378752130571cea70adf323e4d14a14f0c6fe6c868b7",
						"txURL": "https://dogechain.info/tx/151bad576fac6da1d406378752130571cea70adf323e4d14a14f0c6fe6c868b7",
						"confirmations": 17
					},
					{
						"id": 26348,
						"poolTypeID": 3,
						"createDate": "2025-08-11T23:13:40.153",
						"transactionDate": "2025-08-11T21:00:35",
						"coinCode": "DOGE",
						"coinAmount": 12920.4763051,
						"fiatAmount": 2889.7501,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "4f6e353a9589d7c678f5e250bca195024f0b56186cdfe0e03fc9d12964a448c5",
						"txURL": "https://dogechain.info/tx/4f6e353a9589d7c678f5e250bca195024f0b56186cdfe0e03fc9d12964a448c5",
						"confirmations": 15
					},
					{
						"id": 26295,
						"poolTypeID": 3,
						"createDate": "2025-08-11T01:16:45.65",
						"transactionDate": "2025-08-10T21:00:52",
						"coinCode": "DOGE",
						"coinAmount": 12245.50535022,
						"fiatAmount": 2839.9847,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "cd12a8d08fe8f272c91750452e3767e02ca2e8fd6f13a534f8a4749cbfeeaab6",
						"txURL": "https://dogechain.info/tx/cd12a8d08fe8f272c91750452e3767e02ca2e8fd6f13a534f8a4749cbfeeaab6",
						"confirmations": 29
					},
					{
						"id": 26217,
						"poolTypeID": 3,
						"createDate": "2025-08-09T23:26:54.563",
						"transactionDate": "2025-08-09T21:01:10",
						"coinCode": "DOGE",
						"coinAmount": 13389.40150834,
						"fiatAmount": 3221.5868,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "9bc975b58d46c060e9be0fcd9a526778cbf6e5627a3f83bd2bd57222f6c0a123",
						"txURL": "https://dogechain.info/tx/9bc975b58d46c060e9be0fcd9a526778cbf6e5627a3f83bd2bd57222f6c0a123",
						"confirmations": 39
					},
					{
						"id": 26173,
						"poolTypeID": 3,
						"createDate": "2025-08-09T11:46:25.33",
						"transactionDate": "2025-08-08T21:00:26",
						"coinCode": "DOGE",
						"coinAmount": 13236.4692324,
						"fiatAmount": 3017.7011,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "8ccab12343fb324d4794d70a26df8a2e5f99623ebb3b19287a884e472ebf8017",
						"txURL": "https://dogechain.info/tx/8ccab12343fb324d4794d70a26df8a2e5f99623ebb3b19287a884e472ebf8017",
						"confirmations": 575
					},
					{
						"id": 26070,
						"poolTypeID": 3,
						"createDate": "2025-08-08T00:46:37.007",
						"transactionDate": "2025-08-07T21:00:46",
						"coinCode": "DOGE",
						"coinAmount": 13374.2510106,
						"fiatAmount": 2942.2681,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "348456d4b88af0aa1dae9e8addc26b1fc1502fd660eb54586a67db210d4c0e12",
						"txURL": "https://dogechain.info/tx/348456d4b88af0aa1dae9e8addc26b1fc1502fd660eb54586a67db210d4c0e12",
						"confirmations": 20
					},
					{
						"id": 26002,
						"poolTypeID": 3,
						"createDate": "2025-08-06T23:57:07.13",
						"transactionDate": "2025-08-06T21:01:00",
						"coinCode": "DOGE",
						"coinAmount": 11264.75721294,
						"fiatAmount": 2300.7756,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "ddd5ecbdf31b38699ee0b9d44f963c30ec7db2e5c21a46862be79f6393365d40",
						"txURL": "https://dogechain.info/tx/ddd5ecbdf31b38699ee0b9d44f963c30ec7db2e5c21a46862be79f6393365d40",
						"confirmations": 21
					},
					{
						"id": 25926,
						"poolTypeID": 3,
						"createDate": "2025-08-05T23:43:53.47",
						"transactionDate": "2025-08-05T21:00:16",
						"coinCode": "DOGE",
						"coinAmount": 12731.6088596,
						"fiatAmount": 2499.8487,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "8ff0383ef3945a75cb20c8e7ec3e7f71284dc27de0534c8703d80cbf9825a26d",
						"txURL": "https://dogechain.info/tx/8ff0383ef3945a75cb20c8e7ec3e7f71284dc27de0534c8703d80cbf9825a26d",
						"confirmations": 12
					},
					{
						"id": 25854,
						"poolTypeID": 3,
						"createDate": "2025-08-05T00:03:04.307",
						"transactionDate": "2025-08-04T21:00:37",
						"coinCode": "DOGE",
						"coinAmount": 13306.20034563,
						"fiatAmount": 2768.4321,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "3da44e861f7feb6162d092021414206f2b94b789f409e0639ae9a33cda6a7efa",
						"txURL": "https://dogechain.info/tx/3da44e861f7feb6162d092021414206f2b94b789f409e0639ae9a33cda6a7efa",
						"confirmations": 28
					},
					{
						"id": 25760,
						"poolTypeID": 3,
						"createDate": "2025-08-03T23:22:32.043",
						"transactionDate": "2025-08-03T21:00:55",
						"coinCode": "DOGE",
						"coinAmount": 13370.02406025,
						"fiatAmount": 2683.8371,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "fe37dd4a690b4e59c97a8cc7c9cf64c0194db5963ad5bafee9a7c7797718d683",
						"txURL": "https://dogechain.info/tx/fe37dd4a690b4e59c97a8cc7c9cf64c0194db5963ad5bafee9a7c7797718d683",
						"confirmations": 29
					},
					{
						"id": 25712,
						"poolTypeID": 3,
						"createDate": "2025-08-03T00:14:18.747",
						"transactionDate": "2025-08-02T21:01:11",
						"coinCode": "DOGE",
						"coinAmount": 14135.43899928,
						"fiatAmount": 2726.6528,
						"fromWallet": "AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"fromWalletURL": "https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV",
						"toWallet": "DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"toWalletURL": "https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK",
						"txID": "d52ffd53e89d77b3542713fe5619d2d19659e7516233b16b8e02f944fded721d",
						"txURL": "https://dogechain.info/tx/d52ffd53e89d77b3542713fe5619d2d19659e7516233b16b8e02f944fded721d",
						"confirmations": 25
					},
					{
						"id": 34870,
						"poolTypeID": 7,
						"createDate": "2025-12-12T02:14:39.52",
						"transactionDate": "2025-12-12T02:00:04",
						"coinCode": "LTC",
						"coinAmount": 6.2625681682,
						"fiatAmount": 521.82,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "10310957d84e36916c1fa0390e6f386e5049ede4a930e9751d0147e0c9ceed9c",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/10310957d84e36916c1fa0390e6f386e5049ede4a930e9751d0147e0c9ceed9c",
						"confirmations": 7
					},
					{
						"id": 34754,
						"poolTypeID": 7,
						"createDate": "2025-12-10T08:53:19.963",
						"transactionDate": "2025-12-10T02:04:55",
						"coinCode": "LTC",
						"coinAmount": 6.2226278931,
						"fiatAmount": 525.09,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "eb4f54c2e9d023546e9671c2bab73bc4b39f59d7d3a92b853c67ca5f848268e8",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/eb4f54c2e9d023546e9671c2bab73bc4b39f59d7d3a92b853c67ca5f848268e8",
						"confirmations": 142
					},
					{
						"id": 34671,
						"poolTypeID": 7,
						"createDate": "2025-12-09T02:04:44.623",
						"transactionDate": "2025-12-09T02:00:55",
						"coinCode": "LTC",
						"coinAmount": 12.466696285,
						"fiatAmount": 1041.03,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "22ae051af820bf861ca4eae75cfe63144c803dd0031e1e388d50f3668ac43ef3",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/22ae051af820bf861ca4eae75cfe63144c803dd0031e1e388d50f3668ac43ef3",
						"confirmations": 8
					},
					{
						"id": 34108,
						"poolTypeID": 7,
						"createDate": "2025-11-30T02:20:59.217",
						"transactionDate": "2025-11-30T02:07:39",
						"coinCode": "LTC",
						"coinAmount": 6.2229968192,
						"fiatAmount": 522.38,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "70c57942015de11a91bf3ad1901d823f9180f6ff93a83bd154304e7704f6a370",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/70c57942015de11a91bf3ad1901d823f9180f6ff93a83bd154304e7704f6a370",
						"confirmations": 12
					},
					{
						"id": 33754,
						"poolTypeID": 7,
						"createDate": "2025-11-25T02:20:56.92",
						"transactionDate": "2025-11-25T02:07:10",
						"coinCode": "LTC",
						"coinAmount": 6.1972073658,
						"fiatAmount": 522.82,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "44edb948485bbb9fbb0cc494e830fd26e3849a440dab03478f0921a91059a76b",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/44edb948485bbb9fbb0cc494e830fd26e3849a440dab03478f0921a91059a76b",
						"confirmations": 7
					},
					{
						"id": 33583,
						"poolTypeID": 7,
						"createDate": "2025-11-22T02:12:38.893",
						"transactionDate": "2025-11-22T02:06:04",
						"coinCode": "LTC",
						"coinAmount": 6.1924170924,
						"fiatAmount": 514.12,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "8db2096991fef6e88810a1bfc6a36d4f6d59139730f8fde02136392ffbeda9e4",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/8db2096991fef6e88810a1bfc6a36d4f6d59139730f8fde02136392ffbeda9e4",
						"confirmations": 9
					},
					{
						"id": 33292,
						"poolTypeID": 7,
						"createDate": "2025-11-18T02:05:46.47",
						"transactionDate": "2025-11-18T02:01:58",
						"coinCode": "LTC",
						"coinAmount": 6.1904936412,
						"fiatAmount": 585.64,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "136692b875b704b004d90e3f09d4650622b35a3b1ae494064951c5e80e6c8ff9",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/136692b875b704b004d90e3f09d4650622b35a3b1ae494064951c5e80e6c8ff9",
						"confirmations": 12
					},
					{
						"id": 33139,
						"poolTypeID": 7,
						"createDate": "2025-11-15T02:10:18.867",
						"transactionDate": "2025-11-15T02:09:02",
						"coinCode": "LTC",
						"coinAmount": 12.4009100325,
						"fiatAmount": 1281.27,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "baa281f9e4e34b08c7ed9aff3e305b909d8563568a3ef3228f94f0878b5a3cf5",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/baa281f9e4e34b08c7ed9aff3e305b909d8563568a3ef3228f94f0878b5a3cf5",
						"confirmations": 7
					},
					{
						"id": 32988,
						"poolTypeID": 7,
						"createDate": "2025-11-13T00:14:35.81",
						"transactionDate": "2025-11-13T00:05:18",
						"coinCode": "LTC",
						"coinAmount": 6.2011322604,
						"fiatAmount": 612.41,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "fd4f939cc3d7c5b8e5a9a87e6bedb5ab32c2a95ecb9e58674ee5378bd258f43e",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/fd4f939cc3d7c5b8e5a9a87e6bedb5ab32c2a95ecb9e58674ee5378bd258f43e",
						"confirmations": 10
					},
					{
						"id": 32831,
						"poolTypeID": 7,
						"createDate": "2025-11-10T04:01:05.29",
						"transactionDate": "2025-11-10T03:53:53",
						"coinCode": "LTC",
						"coinAmount": 6.1922069946,
						"fiatAmount": 660.7937,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "8ddd11173b315f19c4fb484f54c567d489ca2bda6d06306797a13d47bfeffd9b",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/8ddd11173b315f19c4fb484f54c567d489ca2bda6d06306797a13d47bfeffd9b",
						"confirmations": 14
					},
					{
						"id": 32711,
						"poolTypeID": 7,
						"createDate": "2025-11-08T16:18:37.307",
						"transactionDate": "2025-11-08T16:06:08",
						"coinCode": "LTC",
						"coinAmount": 6.2532871236,
						"fiatAmount": 626.8135,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "dc8355343469c645744a78d3678d0ca58500716a2539ae00eaf4ee9d90b7a2db",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/dc8355343469c645744a78d3678d0ca58500716a2539ae00eaf4ee9d90b7a2db",
						"confirmations": 8
					},
					{
						"id": 32647,
						"poolTypeID": 7,
						"createDate": "2025-11-07T12:09:09.343",
						"transactionDate": "2025-11-07T12:05:26",
						"coinCode": "LTC",
						"coinAmount": 37.2047368769,
						"fiatAmount": 3805.8287,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63,ltc1qsc4ngruw75kh8a4z8zwwafk3yg44tcs376jejq",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63,ltc1qsc4ngruw75kh8a4z8zwwafk3yg44tcs376jejq",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "5814d7a3302543d1befd2a1d7898494ea39edcd36ea2604e9a577d703a0e1da0",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/5814d7a3302543d1befd2a1d7898494ea39edcd36ea2604e9a577d703a0e1da0",
						"confirmations": 9
					},
					{
						"id": 32646,
						"poolTypeID": 7,
						"createDate": "2025-11-07T07:17:08.14",
						"transactionDate": "2025-11-07T02:07:36",
						"coinCode": "LTC",
						"coinAmount": 6.1880117805,
						"fiatAmount": 553.5898,
						"fromWallet": "LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "205597d9ad91e3879e5fb5d0df35b7836345a6441b5eab8dfcddf0a869856efc",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/205597d9ad91e3879e5fb5d0df35b7836345a6441b5eab8dfcddf0a869856efc",
						"confirmations": 8
					},
					{
						"id": 31547,
						"poolTypeID": 3,
						"createDate": "2025-10-22T01:05:46.89",
						"transactionDate": "2025-10-21T21:01:12",
						"coinCode": "LTC",
						"coinAmount": 2.3664216,
						"fiatAmount": 217.8217,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "54b4d9278f3300ed49631d55bf4875412af03086d77ea0a16851fbf66d816c30",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/54b4d9278f3300ed49631d55bf4875412af03086d77ea0a16851fbf66d816c30",
						"confirmations": 12
					},
					{
						"id": 31470,
						"poolTypeID": 3,
						"createDate": "2025-10-20T23:53:23.97",
						"transactionDate": "2025-10-20T21:00:22",
						"coinCode": "LTC",
						"coinAmount": 3.17359558,
						"fiatAmount": 295.0901,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "545a24f59f0bf8f784ddff2657665731bd0588024bd4f3f64ba19a8aabbccd67",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/545a24f59f0bf8f784ddff2657665731bd0588024bd4f3f64ba19a8aabbccd67",
						"confirmations": 12
					},
					{
						"id": 31404,
						"poolTypeID": 3,
						"createDate": "2025-10-20T00:51:21.547",
						"transactionDate": "2025-10-19T21:00:32",
						"coinCode": "LTC",
						"coinAmount": 3.17602931,
						"fiatAmount": 294.101,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "45c4b84bcbbbb3f0b65ff7f47af93a7eb3d445009268729588ce640eecd09c13",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/45c4b84bcbbbb3f0b65ff7f47af93a7eb3d445009268729588ce640eecd09c13",
						"confirmations": 12
					},
					{
						"id": 31338,
						"poolTypeID": 3,
						"createDate": "2025-10-19T00:43:18.11",
						"transactionDate": "2025-10-18T21:00:43",
						"coinCode": "LTC",
						"coinAmount": 3.11687786,
						"fiatAmount": 282.1793,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "9a651dd08c8dd0ed0b104bc45da4d978d39690f856bd01c66f39c3510ef18e5b",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/9a651dd08c8dd0ed0b104bc45da4d978d39690f856bd01c66f39c3510ef18e5b",
						"confirmations": 7
					},
					{
						"id": 31254,
						"poolTypeID": 3,
						"createDate": "2025-10-18T00:50:56.527",
						"transactionDate": "2025-10-17T21:00:54",
						"coinCode": "LTC",
						"coinAmount": 3.08253846,
						"fiatAmount": 278.0709,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "7acda4dee037a76e1ca2c6232c6f60340c85ca9a7f6ad97ef01023afa74f1f1d",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/7acda4dee037a76e1ca2c6232c6f60340c85ca9a7f6ad97ef01023afa74f1f1d",
						"confirmations": 15
					},
					{
						"id": 31183,
						"poolTypeID": 3,
						"createDate": "2025-10-16T23:53:40.753",
						"transactionDate": "2025-10-16T21:01:05",
						"coinCode": "LTC",
						"coinAmount": 3.08629345,
						"fiatAmount": 283.318,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "78ce32180f50f112c6cfe5a3d2f25743c9699ae8097a9b73f8473f534b345e1f",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/78ce32180f50f112c6cfe5a3d2f25743c9699ae8097a9b73f8473f534b345e1f",
						"confirmations": 11
					},
					{
						"id": 31103,
						"poolTypeID": 3,
						"createDate": "2025-10-16T00:34:48.753",
						"transactionDate": "2025-10-15T21:00:16",
						"coinCode": "LTC",
						"coinAmount": 3.08755889,
						"fiatAmount": 294.2909,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "1b43f6e848a73dfdae6d8f15e2526c1ed8ce283bb7614c53b3a091432a5e680b",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/1b43f6e848a73dfdae6d8f15e2526c1ed8ce283bb7614c53b3a091432a5e680b",
						"confirmations": 15
					},
					{
						"id": 31029,
						"poolTypeID": 3,
						"createDate": "2025-10-15T01:03:34.393",
						"transactionDate": "2025-10-14T21:00:29",
						"coinCode": "LTC",
						"coinAmount": 3.1810966,
						"fiatAmount": 306.657,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "17d7a3914f9a4e3dc362a9a9f34ed4c6bc33f2a07f5f8b828a745d8f0dc28345",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/17d7a3914f9a4e3dc362a9a9f34ed4c6bc33f2a07f5f8b828a745d8f0dc28345",
						"confirmations": 11
					},
					{
						"id": 30967,
						"poolTypeID": 3,
						"createDate": "2025-10-14T00:33:43.3",
						"transactionDate": "2025-10-13T21:00:35",
						"coinCode": "LTC",
						"coinAmount": 3.18108527,
						"fiatAmount": 315.0405,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "63c7cdef6018e6d9fabf8f64e91aa2a4f9f5d0d0d634232c18c071e2295e40e0",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/63c7cdef6018e6d9fabf8f64e91aa2a4f9f5d0d0d634232c18c071e2295e40e0",
						"confirmations": 12
					},
					{
						"id": 30895,
						"poolTypeID": 3,
						"createDate": "2025-10-13T00:31:47.437",
						"transactionDate": "2025-10-12T21:00:47",
						"coinCode": "LTC",
						"coinAmount": 3.17952067,
						"fiatAmount": 312.3005,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "fd3f319328f7301a2c6f039435a2c999c86ce6d0739314299642c6683fbbbdc5",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/fd3f319328f7301a2c6f039435a2c999c86ce6d0739314299642c6683fbbbdc5",
						"confirmations": 9
					},
					{
						"id": 30832,
						"poolTypeID": 3,
						"createDate": "2025-10-12T00:23:54.14",
						"transactionDate": "2025-10-11T21:01:00",
						"coinCode": "LTC",
						"coinAmount": 3.25391403,
						"fiatAmount": 299.7471,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "24c973223f0702c4bf9635092bad88287b217f31fd28fec76733fb8a23a056ed",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/24c973223f0702c4bf9635092bad88287b217f31fd28fec76733fb8a23a056ed",
						"confirmations": 15
					},
					{
						"id": 30754,
						"poolTypeID": 3,
						"createDate": "2025-10-11T01:06:06.86",
						"transactionDate": "2025-10-10T21:00:12",
						"coinCode": "LTC",
						"coinAmount": 3.27637515,
						"fiatAmount": 311.9311,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "e9b9fc311e2cbbee96d3b5f630e1703e2536b32e9818bf6e2be3838c5de3e0a2",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/e9b9fc311e2cbbee96d3b5f630e1703e2536b32e9818bf6e2be3838c5de3e0a2",
						"confirmations": 9
					},
					{
						"id": 30671,
						"poolTypeID": 3,
						"createDate": "2025-10-10T00:27:25.463",
						"transactionDate": "2025-10-09T21:00:23",
						"coinCode": "LTC",
						"coinAmount": 3.29013018,
						"fiatAmount": 418.8429,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "4994697462dd2a21fd90fed7551ab16da3ed5b63552fa6fdc3f38428e0daf7c7",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/4994697462dd2a21fd90fed7551ab16da3ed5b63552fa6fdc3f38428e0daf7c7",
						"confirmations": 7
					},
					{
						"id": 30588,
						"poolTypeID": 3,
						"createDate": "2025-10-09T00:34:40.01",
						"transactionDate": "2025-10-08T21:00:36",
						"coinCode": "LTC",
						"coinAmount": 3.24801935,
						"fiatAmount": 382.8123,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "72e0b7999b56fa85dd83d25ca0b913e17cccb20068813143bbcf7b5716fda61a",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/72e0b7999b56fa85dd83d25ca0b913e17cccb20068813143bbcf7b5716fda61a",
						"confirmations": 7
					},
					{
						"id": 30541,
						"poolTypeID": 3,
						"createDate": "2025-10-08T00:12:09.987",
						"transactionDate": "2025-10-07T21:00:48",
						"coinCode": "LTC",
						"coinAmount": 3.33478909,
						"fiatAmount": 390.5253,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "ad4704711cf4bc7061fab859f3bca2d5eb3c87dfe1b3e766a7d6ab3e32a25fb9",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/ad4704711cf4bc7061fab859f3bca2d5eb3c87dfe1b3e766a7d6ab3e32a25fb9",
						"confirmations": 13
					},
					{
						"id": 30474,
						"poolTypeID": 3,
						"createDate": "2025-10-07T00:18:12.953",
						"transactionDate": "2025-10-06T21:01:02",
						"coinCode": "LTC",
						"coinAmount": 3.34360203,
						"fiatAmount": 394.453,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "6f881a352586d029145ff1f68f7aecf6b3485e6e57d832398acd79ac22ef90cf",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/6f881a352586d029145ff1f68f7aecf6b3485e6e57d832398acd79ac22ef90cf",
						"confirmations": 10
					},
					{
						"id": 30406,
						"poolTypeID": 3,
						"createDate": "2025-10-06T01:09:06.653",
						"transactionDate": "2025-10-05T21:00:13",
						"coinCode": "LTC",
						"coinAmount": 3.34832338,
						"fiatAmount": 396.1874,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "f078a92e3806f4a8c074012517153b33ad1abe847fbc97152d75509a945d7035",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/f078a92e3806f4a8c074012517153b33ad1abe847fbc97152d75509a945d7035",
						"confirmations": 18
					},
					{
						"id": 30319,
						"poolTypeID": 3,
						"createDate": "2025-10-05T00:40:38.25",
						"transactionDate": "2025-10-04T21:00:24",
						"coinCode": "LTC",
						"coinAmount": 3.27943976,
						"fiatAmount": 396.1685,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "cdbd342a59fe9483af6c3ab6fc5a1d423d8e2c3d4b9f5c29ef689beff3f0b598",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/cdbd342a59fe9483af6c3ab6fc5a1d423d8e2c3d4b9f5c29ef689beff3f0b598",
						"confirmations": 7
					},
					{
						"id": 30260,
						"poolTypeID": 3,
						"createDate": "2025-10-04T00:17:55.73",
						"transactionDate": "2025-10-03T21:00:35",
						"coinCode": "LTC",
						"coinAmount": 3.26088529,
						"fiatAmount": 388.7909,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "e15a194896ee62e4f613d14627b45e1bc7c6975a066e0248f7aa0bf0a8c36d0f",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/e15a194896ee62e4f613d14627b45e1bc7c6975a066e0248f7aa0bf0a8c36d0f",
						"confirmations": 8
					},
					{
						"id": 30160,
						"poolTypeID": 3,
						"createDate": "2025-10-03T00:27:17.637",
						"transactionDate": "2025-10-02T21:00:47",
						"coinCode": "LTC",
						"coinAmount": 3.25014956,
						"fiatAmount": 383.8418,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "ad7a21710d99543b5b098f8bc7305d9c344d0c6ec7c5d779e502115e15aa990c",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/ad7a21710d99543b5b098f8bc7305d9c344d0c6ec7c5d779e502115e15aa990c",
						"confirmations": 9
					},
					{
						"id": 30103,
						"poolTypeID": 3,
						"createDate": "2025-10-02T03:11:11.093",
						"transactionDate": "2025-10-01T21:00:57",
						"coinCode": "LTC",
						"coinAmount": 3.29506056,
						"fiatAmount": 391.0437,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "eae0728054e1d674496efe3a544121bdd9b1c05d580cdb7e2f9970867a963f01",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/eae0728054e1d674496efe3a544121bdd9b1c05d580cdb7e2f9970867a963f01",
						"confirmations": 10
					},
					{
						"id": 30012,
						"poolTypeID": 3,
						"createDate": "2025-10-01T00:53:02.827",
						"transactionDate": "2025-09-30T21:01:10",
						"coinCode": "LTC",
						"coinAmount": 3.38798932,
						"fiatAmount": 359.314,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "a4eb02f510dce293cb4e89aa5cfe9c084429b8c78af0d12acf9ae6d6ffb3a6a2",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/a4eb02f510dce293cb4e89aa5cfe9c084429b8c78af0d12acf9ae6d6ffb3a6a2",
						"confirmations": 14
					},
					{
						"id": 29953,
						"poolTypeID": 3,
						"createDate": "2025-09-30T00:45:28.88",
						"transactionDate": "2025-09-29T21:00:20",
						"coinCode": "LTC",
						"coinAmount": 3.38500175,
						"fiatAmount": 359.4122,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "b7b3aefcca8841c1d26308049384e2462a98658b741ad1e891a481086f113b51",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/b7b3aefcca8841c1d26308049384e2462a98658b741ad1e891a481086f113b51",
						"confirmations": 15
					},
					{
						"id": 29840,
						"poolTypeID": 3,
						"createDate": "2025-09-29T00:32:00.207",
						"transactionDate": "2025-09-28T21:00:32",
						"coinCode": "LTC",
						"coinAmount": 3.38880583,
						"fiatAmount": 359.7852,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "1cc38342b22eb84a30b7072f970ace4c07052f20932bb6e6e6518de8c51790fa",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/1cc38342b22eb84a30b7072f970ace4c07052f20932bb6e6e6518de8c51790fa",
						"confirmations": 8
					},
					{
						"id": 29787,
						"poolTypeID": 3,
						"createDate": "2025-09-28T00:24:49.813",
						"transactionDate": "2025-09-27T21:00:43",
						"coinCode": "LTC",
						"coinAmount": 3.29866772,
						"fiatAmount": 341.0741,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "4e2580f3a1f6806f3569d78bdb781c5dc3eae45f65a8be2e87b6429d5c1c017a",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/4e2580f3a1f6806f3569d78bdb781c5dc3eae45f65a8be2e87b6429d5c1c017a",
						"confirmations": 8
					},
					{
						"id": 29738,
						"poolTypeID": 3,
						"createDate": "2025-09-27T00:34:28.787",
						"transactionDate": "2025-09-26T21:00:55",
						"coinCode": "LTC",
						"coinAmount": 3.28645287,
						"fiatAmount": 339.8452,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "d1a5256fdb2e676ba5646ed42068ab53975370a1e9d61c402c3834846e315349",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/d1a5256fdb2e676ba5646ed42068ab53975370a1e9d61c402c3834846e315349",
						"confirmations": 10
					},
					{
						"id": 29631,
						"poolTypeID": 3,
						"createDate": "2025-09-25T23:22:08.27",
						"transactionDate": "2025-09-25T21:01:06",
						"coinCode": "LTC",
						"coinAmount": 3.27083154,
						"fiatAmount": 336.9669,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "a599c36f7912e9c74c54bdcdcdbdeae7508febdc116bb89d4b69cbeed5bc0eb4",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/a599c36f7912e9c74c54bdcdcdbdeae7508febdc116bb89d4b69cbeed5bc0eb4",
						"confirmations": 13
					},
					{
						"id": 29570,
						"poolTypeID": 3,
						"createDate": "2025-09-25T00:36:43.267",
						"transactionDate": "2025-09-24T21:00:18",
						"coinCode": "LTC",
						"coinAmount": 3.2985272,
						"fiatAmount": 344.9941,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "bb4a7057e9b9301d7162f07012ae9ad295fa5f19353b89cf081955c06594cb37",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/bb4a7057e9b9301d7162f07012ae9ad295fa5f19353b89cf081955c06594cb37",
						"confirmations": 8
					},
					{
						"id": 29496,
						"poolTypeID": 3,
						"createDate": "2025-09-23T23:27:48.093",
						"transactionDate": "2025-09-23T21:00:29",
						"coinCode": "LTC",
						"coinAmount": 3.39042565,
						"fiatAmount": 360.985,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "85e4e1c318952df1a1593723c9a3a0551c5f7b2f88704311b996a700e1a65c10",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/85e4e1c318952df1a1593723c9a3a0551c5f7b2f88704311b996a700e1a65c10",
						"confirmations": 9
					},
					{
						"id": 29425,
						"poolTypeID": 3,
						"createDate": "2025-09-23T02:51:43.817",
						"transactionDate": "2025-09-22T21:00:41",
						"coinCode": "LTC",
						"coinAmount": 3.39869488,
						"fiatAmount": 357.164,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "2dc19728723a3e46de0229ac9d7d7ffb70d6c0812266fbdb682867fe66267d59",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/2dc19728723a3e46de0229ac9d7d7ffb70d6c0812266fbdb682867fe66267d59",
						"confirmations": 16
					},
					{
						"id": 29353,
						"poolTypeID": 3,
						"createDate": "2025-09-22T00:30:15.147",
						"transactionDate": "2025-09-21T21:00:55",
						"coinCode": "LTC",
						"coinAmount": 3.40340822,
						"fiatAmount": 379.3274,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "d3de1c4da7802915df63fdf6f1bd32aea20d8385adcbcd98fe81b0a38761594a",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/d3de1c4da7802915df63fdf6f1bd32aea20d8385adcbcd98fe81b0a38761594a",
						"confirmations": 8
					},
					{
						"id": 29306,
						"poolTypeID": 3,
						"createDate": "2025-09-21T01:07:48.953",
						"transactionDate": "2025-09-20T21:01:08",
						"coinCode": "LTC",
						"coinAmount": 3.39597809,
						"fiatAmount": 385.4009,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "d1f31b14b43f72de2c914b29f1af94f8fe697499b1db9d85e920307e1c2a1aff",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/d1f31b14b43f72de2c914b29f1af94f8fe697499b1db9d85e920307e1c2a1aff",
						"confirmations": 8
					},
					{
						"id": 29213,
						"poolTypeID": 3,
						"createDate": "2025-09-20T00:12:01.963",
						"transactionDate": "2025-09-19T21:00:20",
						"coinCode": "LTC",
						"coinAmount": 3.38033884,
						"fiatAmount": 384.0965,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "866140eb8e7726c47d8ff7472d03261cd007ec1710f15ff53d8155e55a5ffd4d",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/866140eb8e7726c47d8ff7472d03261cd007ec1710f15ff53d8155e55a5ffd4d",
						"confirmations": 15
					},
					{
						"id": 29138,
						"poolTypeID": 3,
						"createDate": "2025-09-19T00:04:14.45",
						"transactionDate": "2025-09-18T21:00:32",
						"coinCode": "LTC",
						"coinAmount": 3.36259235,
						"fiatAmount": 397.8813,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "357deffbc2bc3766992daa578b78b304bec1ea5770d3ebf495f2e1b99229705e",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/357deffbc2bc3766992daa578b78b304bec1ea5770d3ebf495f2e1b99229705e",
						"confirmations": 16
					},
					{
						"id": 29065,
						"poolTypeID": 3,
						"createDate": "2025-09-18T00:13:19.27",
						"transactionDate": "2025-09-17T21:00:45",
						"coinCode": "LTC",
						"coinAmount": 3.31169577,
						"fiatAmount": 386.4878,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "370873fc0ca0b4037b36097e6291160a5c141e8d3d48831faa469d0c95caadea",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/370873fc0ca0b4037b36097e6291160a5c141e8d3d48831faa469d0c95caadea",
						"confirmations": 9
					},
					{
						"id": 28989,
						"poolTypeID": 3,
						"createDate": "2025-09-17T00:21:43.26",
						"transactionDate": "2025-09-16T21:01:00",
						"coinCode": "LTC",
						"coinAmount": 3.17731579,
						"fiatAmount": 363.5187,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "2f17810d18635b96f44eb799139c0e881d5594e0f9df6bcce10ddf5af66b5a5d",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/2f17810d18635b96f44eb799139c0e881d5594e0f9df6bcce10ddf5af66b5a5d",
						"confirmations": 12
					},
					{
						"id": 28907,
						"poolTypeID": 3,
						"createDate": "2025-09-15T23:55:23.61",
						"transactionDate": "2025-09-15T21:00:11",
						"coinCode": "LTC",
						"coinAmount": 3.25003752,
						"fiatAmount": 367.5261,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "5c7d4ee51ef4bc7bab446b3cce655ef52cd557ffe4812c3b034ed56b243e83cd",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/5c7d4ee51ef4bc7bab446b3cce655ef52cd557ffe4812c3b034ed56b243e83cd",
						"confirmations": 15
					},
					{
						"id": 28845,
						"poolTypeID": 3,
						"createDate": "2025-09-15T00:21:44.463",
						"transactionDate": "2025-09-14T21:00:23",
						"coinCode": "LTC",
						"coinAmount": 3.25634162,
						"fiatAmount": 373.5002,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "045c8beaee1ebca2a2a8af3188a7b5113e76906dbf9e1c5c27d14a3a67eb90c8",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/045c8beaee1ebca2a2a8af3188a7b5113e76906dbf9e1c5c27d14a3a67eb90c8",
						"confirmations": 15
					},
					{
						"id": 28755,
						"poolTypeID": 3,
						"createDate": "2025-09-13T23:25:07.723",
						"transactionDate": "2025-09-13T21:00:36",
						"coinCode": "LTC",
						"coinAmount": 3.27312174,
						"fiatAmount": 384.0262,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "46f7954e544193e0f4b49fa0aee8295042937b1a836a65ad3687a332df5fdd95",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/46f7954e544193e0f4b49fa0aee8295042937b1a836a65ad3687a332df5fdd95",
						"confirmations": 10
					},
					{
						"id": 28727,
						"poolTypeID": 3,
						"createDate": "2025-09-13T00:23:50.55",
						"transactionDate": "2025-09-12T21:00:49",
						"coinCode": "LTC",
						"coinAmount": 3.28127514,
						"fiatAmount": 385.8798,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "0ed0d6113a5da51b9fe2d4baad99d2cc9cf100f9204bed6e5c212799316195c7",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/0ed0d6113a5da51b9fe2d4baad99d2cc9cf100f9204bed6e5c212799316195c7",
						"confirmations": 14
					},
					{
						"id": 28629,
						"poolTypeID": 3,
						"createDate": "2025-09-11T23:55:52.27",
						"transactionDate": "2025-09-11T21:01:02",
						"coinCode": "LTC",
						"coinAmount": 3.28292521,
						"fiatAmount": 378.5575,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "e7b9a3b5c8f40cc69dcdddcf2b1a6b203667a905f78a94953f0f6ae2f064c4e0",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/e7b9a3b5c8f40cc69dcdddcf2b1a6b203667a905f78a94953f0f6ae2f064c4e0",
						"confirmations": 19
					},
					{
						"id": 28557,
						"poolTypeID": 3,
						"createDate": "2025-09-11T01:06:09.06",
						"transactionDate": "2025-09-10T21:00:15",
						"coinCode": "LTC",
						"coinAmount": 3.32889458,
						"fiatAmount": 387.7102,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "61aaefb0739c602e3e7613861cf961af46f5c3fe8f5f48d7199e035166461c4e",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/61aaefb0739c602e3e7613861cf961af46f5c3fe8f5f48d7199e035166461c4e",
						"confirmations": 12
					},
					{
						"id": 28478,
						"poolTypeID": 3,
						"createDate": "2025-09-09T23:16:08.75",
						"transactionDate": "2025-09-09T21:00:29",
						"coinCode": "LTC",
						"coinAmount": 3.48366054,
						"fiatAmount": 388.4263,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "bca81f2787f1a5f42093398ac1ade918b0fbf20aa7e6cb09eef3dd7aaee3c3f9",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/bca81f2787f1a5f42093398ac1ade918b0fbf20aa7e6cb09eef3dd7aaee3c3f9",
						"confirmations": 11
					},
					{
						"id": 28394,
						"poolTypeID": 3,
						"createDate": "2025-09-09T02:55:45.353",
						"transactionDate": "2025-09-08T21:00:43",
						"coinCode": "LTC",
						"coinAmount": 3.48895279,
						"fiatAmount": 392.0205,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "8ac6239b7bb1747076c3d8b596770fe66f603c214dcd7a8d49b9ffac6338203a",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/8ac6239b7bb1747076c3d8b596770fe66f603c214dcd7a8d49b9ffac6338203a",
						"confirmations": 14
					},
					{
						"id": 28330,
						"poolTypeID": 3,
						"createDate": "2025-09-07T23:51:28.04",
						"transactionDate": "2025-09-07T21:00:57",
						"coinCode": "LTC",
						"coinAmount": 3.49240245,
						"fiatAmount": 396.4061,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "6198a2363489efafcd75387a268f0035c3c30f9bed812273a11027e45eb1c5ce",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/6198a2363489efafcd75387a268f0035c3c30f9bed812273a11027e45eb1c5ce",
						"confirmations": 15
					},
					{
						"id": 28285,
						"poolTypeID": 3,
						"createDate": "2025-09-07T02:20:53.54",
						"transactionDate": "2025-09-06T21:00:13",
						"coinCode": "LTC",
						"coinAmount": 3.36367978,
						"fiatAmount": 376.528,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "10e660a15a7befc12e0463e28c8105ba6ff58c5b79993fd47128b5d8afb977ab",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/10e660a15a7befc12e0463e28c8105ba6ff58c5b79993fd47128b5d8afb977ab",
						"confirmations": 8
					},
					{
						"id": 28191,
						"poolTypeID": 3,
						"createDate": "2025-09-06T00:44:27.05",
						"transactionDate": "2025-09-05T21:00:27",
						"coinCode": "LTC",
						"coinAmount": 3.36670598,
						"fiatAmount": 375.8628,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "2680c767ec53970fe8285f5c76dc7729d074f010dda6392db314f5e5613e02c1",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/2680c767ec53970fe8285f5c76dc7729d074f010dda6392db314f5e5613e02c1",
						"confirmations": 8
					},
					{
						"id": 28118,
						"poolTypeID": 3,
						"createDate": "2025-09-05T00:11:15.933",
						"transactionDate": "2025-09-04T21:00:43",
						"coinCode": "LTC",
						"coinAmount": 3.36418895,
						"fiatAmount": 373.9795,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "8b996a0b56611bf48c9fbce6284669a55ac24af298b65ee0987448ec43143610",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/8b996a0b56611bf48c9fbce6284669a55ac24af298b65ee0987448ec43143610",
						"confirmations": 14
					},
					{
						"id": 28046,
						"poolTypeID": 3,
						"createDate": "2025-09-04T00:15:04.267",
						"transactionDate": "2025-09-03T21:00:53",
						"coinCode": "LTC",
						"coinAmount": 3.35293247,
						"fiatAmount": 375.7485,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "2e175821c48e7e85c44626a618309552b68be40d5d39f9629781795136013425",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/2e175821c48e7e85c44626a618309552b68be40d5d39f9629781795136013425",
						"confirmations": 12
					},
					{
						"id": 27959,
						"poolTypeID": 3,
						"createDate": "2025-09-02T23:53:49.48",
						"transactionDate": "2025-09-02T21:01:05",
						"coinCode": "LTC",
						"coinAmount": 3.32699557,
						"fiatAmount": 367.304,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "f13d93966159333f78ce6631dc985f7c9553683e88f928015a3086a9addc209c",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/f13d93966159333f78ce6631dc985f7c9553683e88f928015a3086a9addc209c",
						"confirmations": 8
					},
					{
						"id": 27889,
						"poolTypeID": 3,
						"createDate": "2025-09-01T23:28:54.84",
						"transactionDate": "2025-09-01T21:00:17",
						"coinCode": "LTC",
						"coinAmount": 3.31038138,
						"fiatAmount": 359.3864,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "ede997bfc2c22f67cb08ae98b7c28dc14752a6652a5443dd97b18083a70aac35",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/ede997bfc2c22f67cb08ae98b7c28dc14752a6652a5443dd97b18083a70aac35",
						"confirmations": 9
					},
					{
						"id": 27797,
						"poolTypeID": 3,
						"createDate": "2025-08-31T23:18:57.88",
						"transactionDate": "2025-08-31T21:00:32",
						"coinCode": "LTC",
						"coinAmount": 3.29764391,
						"fiatAmount": 356.7948,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "fdf06d5681cd40d8d0a44ac7a3e195be0e5c65c6dde9732f18678c06b508196d",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/fdf06d5681cd40d8d0a44ac7a3e195be0e5c65c6dde9732f18678c06b508196d",
						"confirmations": 7
					},
					{
						"id": 27747,
						"poolTypeID": 3,
						"createDate": "2025-08-30T23:58:53.803",
						"transactionDate": "2025-08-30T21:00:43",
						"coinCode": "LTC",
						"coinAmount": 3.35829009,
						"fiatAmount": 372.1776,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "173aaf1ceab6dc16641a6a7d0c2f9570651fc176b9791485f799decec7ac3338",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/173aaf1ceab6dc16641a6a7d0c2f9570651fc176b9791485f799decec7ac3338",
						"confirmations": 11
					},
					{
						"id": 27671,
						"poolTypeID": 3,
						"createDate": "2025-08-30T00:20:59.447",
						"transactionDate": "2025-08-29T21:00:57",
						"coinCode": "LTC",
						"coinAmount": 3.37285357,
						"fiatAmount": 367.0612,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "c3dba6578331cc4ceabd1f2d615e0c0a9eb3940aa9291f272b851766becdbe95",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/c3dba6578331cc4ceabd1f2d615e0c0a9eb3940aa9291f272b851766becdbe95",
						"confirmations": 8
					},
					{
						"id": 27608,
						"poolTypeID": 3,
						"createDate": "2025-08-29T00:45:40.6",
						"transactionDate": "2025-08-28T21:00:10",
						"coinCode": "LTC",
						"coinAmount": 3.39219941,
						"fiatAmount": 380.5171,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "3892e10ae571f76c17638cbb685f6641d2a637d1b43ecc99c8cc0e694eaa37fe",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/3892e10ae571f76c17638cbb685f6641d2a637d1b43ecc99c8cc0e694eaa37fe",
						"confirmations": 12
					},
					{
						"id": 27522,
						"poolTypeID": 3,
						"createDate": "2025-08-28T02:40:55.817",
						"transactionDate": "2025-08-27T21:00:25",
						"coinCode": "LTC",
						"coinAmount": 3.42583963,
						"fiatAmount": 383.7472,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "b05785f68f673e14dd008a2bd50e5827705360d3e356b028fa2ed217d8dfe84e",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/b05785f68f673e14dd008a2bd50e5827705360d3e356b028fa2ed217d8dfe84e",
						"confirmations": 13
					},
					{
						"id": 27449,
						"poolTypeID": 3,
						"createDate": "2025-08-27T01:11:17.26",
						"transactionDate": "2025-08-26T21:00:37",
						"coinCode": "LTC",
						"coinAmount": 3.45169034,
						"fiatAmount": 387.8909,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "f50ceba9c675336385d0edd2a500d9e8fb09741b2db745ed3d91b56aaead67ab",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/f50ceba9c675336385d0edd2a500d9e8fb09741b2db745ed3d91b56aaead67ab",
						"confirmations": 15
					},
					{
						"id": 27387,
						"poolTypeID": 3,
						"createDate": "2025-08-26T00:24:23.7",
						"transactionDate": "2025-08-25T21:00:50",
						"coinCode": "LTC",
						"coinAmount": 3.38633507,
						"fiatAmount": 369.7892,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "3395b38060878e95a3c42ed915b85327d0a2d129f2024340a3a19419b9ca33f7",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/3395b38060878e95a3c42ed915b85327d0a2d129f2024340a3a19419b9ca33f7",
						"confirmations": 12
					},
					{
						"id": 27310,
						"poolTypeID": 3,
						"createDate": "2025-08-25T00:32:06.497",
						"transactionDate": "2025-08-24T21:01:05",
						"coinCode": "LTC",
						"coinAmount": 3.44712282,
						"fiatAmount": 400.9163,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "e6f0a02a18af203564860315769c4e6eaff63cbb85295aeff553637dbbc6ae62",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/e6f0a02a18af203564860315769c4e6eaff63cbb85295aeff553637dbbc6ae62",
						"confirmations": 11
					},
					{
						"id": 27221,
						"poolTypeID": 3,
						"createDate": "2025-08-23T23:46:20.27",
						"transactionDate": "2025-08-23T21:00:20",
						"coinCode": "LTC",
						"coinAmount": 3.54512253,
						"fiatAmount": 428.2948,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "aa60a23e2e1f339aff8c182e9d663a824d433d26d0659a353414310608b2fc09",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/aa60a23e2e1f339aff8c182e9d663a824d433d26d0659a353414310608b2fc09",
						"confirmations": 9
					},
					{
						"id": 27189,
						"poolTypeID": 3,
						"createDate": "2025-08-23T02:52:32.983",
						"transactionDate": "2025-08-22T21:00:34",
						"coinCode": "LTC",
						"coinAmount": 3.55922973,
						"fiatAmount": 431.4099,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "68e3dd76b902b45046afd50cb92cc32c41a85860b611db60f0ad33bcae38c9a9",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/68e3dd76b902b45046afd50cb92cc32c41a85860b611db60f0ad33bcae38c9a9",
						"confirmations": 23
					},
					{
						"id": 27084,
						"poolTypeID": 3,
						"createDate": "2025-08-21T23:51:27.93",
						"transactionDate": "2025-08-21T21:00:50",
						"coinCode": "LTC",
						"coinAmount": 3.55531382,
						"fiatAmount": 406.271,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "2b4e2a49636a343637cfd74acc16a4cf98c13a837a0b1f03d81983ee8623e2d6",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/2b4e2a49636a343637cfd74acc16a4cf98c13a837a0b1f03d81983ee8623e2d6",
						"confirmations": 14
					},
					{
						"id": 27005,
						"poolTypeID": 3,
						"createDate": "2025-08-21T00:14:54.06",
						"transactionDate": "2025-08-20T21:01:05",
						"coinCode": "LTC",
						"coinAmount": 3.6293049,
						"fiatAmount": 420.0051,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "b8dd07a7f9bb84bb2953996fe5261b40a6ba6a86b0a8dddb21f31bc775041f63",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/b8dd07a7f9bb84bb2953996fe5261b40a6ba6a86b0a8dddb21f31bc775041f63",
						"confirmations": 10
					},
					{
						"id": 26936,
						"poolTypeID": 3,
						"createDate": "2025-08-20T00:05:35.84",
						"transactionDate": "2025-08-19T21:00:21",
						"coinCode": "LTC",
						"coinAmount": 3.75448587,
						"fiatAmount": 422.8481,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "f33b78bae60a72a72af37d87e1eac979b742e17ae96da7ba6b9e176c46ff7a23",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/f33b78bae60a72a72af37d87e1eac979b742e17ae96da7ba6b9e176c46ff7a23",
						"confirmations": 9
					},
					{
						"id": 26855,
						"poolTypeID": 3,
						"createDate": "2025-08-18T23:51:53.263",
						"transactionDate": "2025-08-18T21:00:35",
						"coinCode": "LTC",
						"coinAmount": 3.74518253,
						"fiatAmount": 439.5545,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "c901bcbc153ba93bb031e456d6fe31d34f6891eb52af1232d31e5de2c5d1f209",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/c901bcbc153ba93bb031e456d6fe31d34f6891eb52af1232d31e5de2c5d1f209",
						"confirmations": 10
					},
					{
						"id": 26796,
						"poolTypeID": 3,
						"createDate": "2025-08-17T23:56:05.553",
						"transactionDate": "2025-08-17T21:00:50",
						"coinCode": "LTC",
						"coinAmount": 3.68307673,
						"fiatAmount": 438.7332,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "96cf9a28c1230ccf33b772c9154908def5c0a63b10a3e0f6056d1ee7e5d780dd",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/96cf9a28c1230ccf33b772c9154908def5c0a63b10a3e0f6056d1ee7e5d780dd",
						"confirmations": 19
					},
					{
						"id": 26733,
						"poolTypeID": 3,
						"createDate": "2025-08-17T01:04:51.7",
						"transactionDate": "2025-08-16T21:01:04",
						"coinCode": "LTC",
						"coinAmount": 3.45602158,
						"fiatAmount": 412.6708,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "68d7f2b6dcb134006f15731a3c02a3f0e39d8aca24731bb29d30bf43dc05b780",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/68d7f2b6dcb134006f15731a3c02a3f0e39d8aca24731bb29d30bf43dc05b780",
						"confirmations": 9
					},
					{
						"id": 26669,
						"poolTypeID": 3,
						"createDate": "2025-08-16T00:53:12.98",
						"transactionDate": "2025-08-15T21:00:22",
						"coinCode": "LTC",
						"coinAmount": 3.47880411,
						"fiatAmount": 415.9012,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "3862c24c4ddd3ec6d415ac143188eb2c366ad9188446852794ffb521c68fa4fb",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/3862c24c4ddd3ec6d415ac143188eb2c366ad9188446852794ffb521c68fa4fb",
						"confirmations": 10
					},
					{
						"id": 26588,
						"poolTypeID": 3,
						"createDate": "2025-08-15T00:24:50.717",
						"transactionDate": "2025-08-14T21:00:39",
						"coinCode": "LTC",
						"coinAmount": 3.46098261,
						"fiatAmount": 419.0772,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "b9adb6aa479f4b824df8b20f80ca41f8236ffcf9a1072aafd2a333c9041ef85a",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/b9adb6aa479f4b824df8b20f80ca41f8236ffcf9a1072aafd2a333c9041ef85a",
						"confirmations": 9
					},
					{
						"id": 26514,
						"poolTypeID": 3,
						"createDate": "2025-08-14T00:05:56.203",
						"transactionDate": "2025-08-13T21:00:53",
						"coinCode": "LTC",
						"coinAmount": 3.50665388,
						"fiatAmount": 459.2151,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "903bc9580b73a0bdd9ead3be93cb8749fef68e149c2d34496a72e6deb116afdb",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/903bc9580b73a0bdd9ead3be93cb8749fef68e149c2d34496a72e6deb116afdb",
						"confirmations": 12
					},
					{
						"id": 26433,
						"poolTypeID": 3,
						"createDate": "2025-08-12T23:55:32.107",
						"transactionDate": "2025-08-12T21:00:11",
						"coinCode": "LTC",
						"coinAmount": 3.54898547,
						"fiatAmount": 457.6827,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "c829bbeb277b1ab3a6a011601fae6d698ce64a3c76404ee5c3076e7e69035943",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/c829bbeb277b1ab3a6a011601fae6d698ce64a3c76404ee5c3076e7e69035943",
						"confirmations": 17
					},
					{
						"id": 26369,
						"poolTypeID": 3,
						"createDate": "2025-08-11T23:47:00.17",
						"transactionDate": "2025-08-11T21:00:27",
						"coinCode": "LTC",
						"coinAmount": 3.56328635,
						"fiatAmount": 427.5052,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "54f37850ede2e59c003503bb8f1685e6382eb93421a30bb3d82a08ca35f4de8b",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/54f37850ede2e59c003503bb8f1685e6382eb93421a30bb3d82a08ca35f4de8b",
						"confirmations": 20
					},
					{
						"id": 26294,
						"poolTypeID": 3,
						"createDate": "2025-08-11T01:16:45.63",
						"transactionDate": "2025-08-10T21:00:44",
						"coinCode": "LTC",
						"coinAmount": 3.55870542,
						"fiatAmount": 437.9102,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "e2032668294df5031b04d3ebbc5c77fc57662240da497ebc382df55aaec1c4ad",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/e2032668294df5031b04d3ebbc5c77fc57662240da497ebc382df55aaec1c4ad",
						"confirmations": 13
					},
					{
						"id": 26216,
						"poolTypeID": 3,
						"createDate": "2025-08-09T23:26:54.537",
						"transactionDate": "2025-08-09T21:01:02",
						"coinCode": "LTC",
						"coinAmount": 3.60123763,
						"fiatAmount": 433.9839,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "b5d5db8b92bd8e8b81d23b64c8f4f018fdbbd07f814b062e1e3a14340da396ce",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/b5d5db8b92bd8e8b81d23b64c8f4f018fdbbd07f814b062e1e3a14340da396ce",
						"confirmations": 7
					},
					{
						"id": 26172,
						"poolTypeID": 3,
						"createDate": "2025-08-09T11:46:25.27",
						"transactionDate": "2025-08-08T21:00:19",
						"coinCode": "LTC",
						"coinAmount": 3.60470295,
						"fiatAmount": 448.0993,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "7d713028c7046560b4a2ee1ec034586ee7b52addd92182619be095365d2ca9ab",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/7d713028c7046560b4a2ee1ec034586ee7b52addd92182619be095365d2ca9ab",
						"confirmations": 223
					},
					{
						"id": 26077,
						"poolTypeID": 3,
						"createDate": "2025-08-08T01:02:16.017",
						"transactionDate": "2025-08-07T21:00:36",
						"coinCode": "LTC",
						"coinAmount": 3.55320165,
						"fiatAmount": 430.6601,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "7d24634ab14bf9630057c9f8755cac3e68a1429c456498acaabd71ae225903c7",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/7d24634ab14bf9630057c9f8755cac3e68a1429c456498acaabd71ae225903c7",
						"confirmations": 9
					},
					{
						"id": 26001,
						"poolTypeID": 3,
						"createDate": "2025-08-06T23:57:07.107",
						"transactionDate": "2025-08-06T21:00:53",
						"coinCode": "LTC",
						"coinAmount": 3.68852561,
						"fiatAmount": 436.3193,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "bd73e1381e345f9bf584af6fc8d7bd61d43182a24f0d8be02a961157ebe4d40b",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/bd73e1381e345f9bf584af6fc8d7bd61d43182a24f0d8be02a961157ebe4d40b",
						"confirmations": 8
					},
					{
						"id": 25925,
						"poolTypeID": 3,
						"createDate": "2025-08-05T23:43:53.453",
						"transactionDate": "2025-08-05T21:00:10",
						"coinCode": "LTC",
						"coinAmount": 3.81185894,
						"fiatAmount": 449.1371,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "b5538434c23109a1364e52ec1e6324aa5ea848d429204a2d297a4ca35a89ebd1",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/b5538434c23109a1364e52ec1e6324aa5ea848d429204a2d297a4ca35a89ebd1",
						"confirmations": 7
					},
					{
						"id": 25853,
						"poolTypeID": 3,
						"createDate": "2025-08-05T00:03:04.237",
						"transactionDate": "2025-08-04T21:00:28",
						"coinCode": "LTC",
						"coinAmount": 3.78124477,
						"fiatAmount": 454.8778,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "ba5ab17607fe0311b91f08e501ec75466c5512006d3ef926b656d774ba1cd488",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/ba5ab17607fe0311b91f08e501ec75466c5512006d3ef926b656d774ba1cd488",
						"confirmations": 7
					},
					{
						"id": 25779,
						"poolTypeID": 3,
						"createDate": "2025-08-03T23:38:47.91",
						"transactionDate": "2025-08-03T21:00:46",
						"coinCode": "LTC",
						"coinAmount": 3.73986687,
						"fiatAmount": 412.8668,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "1fbcd594abfde981cef59089edfd26f6672b6c1ae9c2e745d7d5af9514388a6e",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/1fbcd594abfde981cef59089edfd26f6672b6c1ae9c2e745d7d5af9514388a6e",
						"confirmations": 12
					},
					{
						"id": 25711,
						"poolTypeID": 3,
						"createDate": "2025-08-03T00:14:18.73",
						"transactionDate": "2025-08-02T21:01:03",
						"coinCode": "LTC",
						"coinAmount": 3.63940242,
						"fiatAmount": 387.2378,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "0162096c310f087e3c48d7b8e5f50223b242bd2583e28a4d0c12c4961b29b24f",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/0162096c310f087e3c48d7b8e5f50223b242bd2583e28a4d0c12c4961b29b24f",
						"confirmations": 14
					},
					{
						"id": 25625,
						"poolTypeID": 3,
						"createDate": "2025-08-02T01:23:28.227",
						"transactionDate": "2025-08-01T21:00:19",
						"coinCode": "LTC",
						"coinAmount": 3.63989933,
						"fiatAmount": 387.9887,
						"fromWallet": "MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"fromWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw",
						"toWallet": "La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"toWalletURL": "https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez",
						"txID": "8d2b68534fe84e7b9596fa683edf58f69f03c7100cb3338547d489d6a5600ff3",
						"txURL": "https://blockexplorer.one/litecoin/mainnet/tx/8d2b68534fe84e7b9596fa683edf58f69f03c7100cb3338547d489d6a5600ff3",
						"confirmations": 16
					}
				]

				data.candles = [
					{
						"coinCode": "",
						"label": "Wed Oct 01",
						"fiatPerG": 0.98421,
						"coinPerG": 0,
						"avghashrate": 2785.73529,
						"kwUsed": 25235.4,
						"costPerG": 0.760938
					},
					{
						"coinCode": "",
						"label": "Thu Oct 02",
						"fiatPerG": 1.1969,
						"coinPerG": 0,
						"avghashrate": 2793.22158,
						"kwUsed": 25235.4,
						"costPerG": 0.758899
					},
					{
						"coinCode": "",
						"label": "Fri Oct 03",
						"fiatPerG": 1.23889,
						"coinPerG": 0,
						"avghashrate": 2790.46842,
						"kwUsed": 25235.4,
						"costPerG": 0.759647
					},
					{
						"coinCode": "",
						"label": "Sat Oct 04",
						"fiatPerG": 1.16389,
						"coinPerG": 0,
						"avghashrate": 2793.72125,
						"kwUsed": 25235.4,
						"costPerG": 0.758763
					},
					{
						"coinCode": "",
						"label": "Sun Oct 05",
						"fiatPerG": 1.1063,
						"coinPerG": 0,
						"avghashrate": 2794.96154,
						"kwUsed": 25235.4,
						"costPerG": 0.758426
					},
					{
						"coinCode": "",
						"label": "Mon Oct 06",
						"fiatPerG": 1.19013,
						"coinPerG": 0,
						"avghashrate": 2792.71667,
						"kwUsed": 25235.4,
						"costPerG": 0.759036
					},
					{
						"coinCode": "",
						"label": "Tue Oct 07",
						"fiatPerG": 1.2207,
						"coinPerG": 0,
						"avghashrate": 2793.83842,
						"kwUsed": 25235.4,
						"costPerG": 0.758731
					},
					{
						"coinCode": "",
						"label": "Wed Oct 08",
						"fiatPerG": 1.21825,
						"coinPerG": 0,
						"avghashrate": 2790.51504,
						"kwUsed": 25235.4,
						"costPerG": 0.759635
					},
					{
						"coinCode": "",
						"label": "Thu Oct 09",
						"fiatPerG": 1.24449,
						"coinPerG": 0,
						"avghashrate": 2764.72954,
						"kwUsed": 25235.4,
						"costPerG": 0.76672
					},
					{
						"coinCode": "",
						"label": "Fri Oct 10",
						"fiatPerG": 1.14242,
						"coinPerG": 0,
						"avghashrate": 2799.15375,
						"kwUsed": 25235.4,
						"costPerG": 0.75729
					},
					{
						"coinCode": "",
						"label": "Sat Oct 11",
						"fiatPerG": 0.87301,
						"coinPerG": 0,
						"avghashrate": 2794.77842,
						"kwUsed": 25235.4,
						"costPerG": 0.758476
					},
					{
						"coinCode": "",
						"label": "Sun Oct 12",
						"fiatPerG": 0.8261,
						"coinPerG": 0,
						"avghashrate": 2798.57979,
						"kwUsed": 25235.4,
						"costPerG": 0.757446
					},
					{
						"coinCode": "",
						"label": "Mon Oct 13",
						"fiatPerG": 0.93527,
						"coinPerG": 0,
						"avghashrate": 2792.54429,
						"kwUsed": 25235.4,
						"costPerG": 0.759083
					},
					{
						"coinCode": "",
						"label": "Tue Oct 14",
						"fiatPerG": 0.92815,
						"coinPerG": 0,
						"avghashrate": 2794.82888,
						"kwUsed": 25235.4,
						"costPerG": 0.758462
					},
					{
						"coinCode": "",
						"label": "Wed Oct 15",
						"fiatPerG": 0.88257,
						"coinPerG": 0,
						"avghashrate": 2797.72517,
						"kwUsed": 25235.4,
						"costPerG": 0.757677
					},
					{
						"coinCode": "",
						"label": "Thu Oct 16",
						"fiatPerG": 0.940285,
						"coinPerG": 0,
						"avghashrate": 2799.127435,
						"kwUsed": 50470.8,
						"costPerG": 1.514595
					},
					{
						"coinCode": "",
						"label": "Sat Oct 18",
						"fiatPerG": 0.85251,
						"coinPerG": 0,
						"avghashrate": 2795.02154,
						"kwUsed": 25235.4,
						"costPerG": 0.75841
					},
					{
						"coinCode": "",
						"label": "Sun Oct 19",
						"fiatPerG": 0.84062,
						"coinPerG": 0,
						"avghashrate": 2798.55333,
						"kwUsed": 25235.4,
						"costPerG": 0.757453
					},
					{
						"coinCode": "",
						"label": "Mon Oct 20",
						"fiatPerG": 0.87528,
						"coinPerG": 0,
						"avghashrate": 2802.065625,
						"kwUsed": 50470.8,
						"costPerG": 1.513007
					},
					{
						"coinCode": "",
						"label": "Wed Oct 22",
						"fiatPerG": 0.8712,
						"coinPerG": 0,
						"avghashrate": 2092.90222,
						"kwUsed": 25235.4,
						"costPerG": 1.012839
					},
					{
						"coinCode": "",
						"label": "Fri Nov 07",
						"fiatPerG": 11.88831,
						"coinPerG": 0,
						"avghashrate": 2670.53659,
						"kwUsed": 419538.525,
						"costPerG": 13.196312
					},
					{
						"coinCode": "",
						"label": "Sat Nov 08",
						"fiatPerG": 0.83671,
						"coinPerG": 0,
						"avghashrate": 2818.1651,
						"kwUsed": 29441.3,
						"costPerG": 0.877545
					},
					{
						"coinCode": "",
						"label": "Mon Nov 10",
						"fiatPerG": 0.86619,
						"coinPerG": 0,
						"avghashrate": 2820.03062,
						"kwUsed": 36801.625,
						"costPerG": 1.096206
					},
					{
						"coinCode": "",
						"label": "Thu Nov 13",
						"fiatPerG": 1.44004,
						"coinPerG": 0,
						"avghashrate": 2808.39763,
						"kwUsed": 72551.775,
						"costPerG": 2.170044
					},
					{
						"coinCode": "",
						"label": "Fri Nov 14",
						"fiatPerG": 0.56909,
						"coinPerG": 0,
						"avghashrate": 2813.2624,
						"kwUsed": 25235.4,
						"costPerG": 0.753493
					},
					{
						"coinCode": "",
						"label": "Sat Nov 15",
						"fiatPerG": 2.17307,
						"coinPerG": 0,
						"avghashrate": 2808.60412,
						"kwUsed": 27338.35,
						"costPerG": 0.817637
					},
					{
						"coinCode": "",
						"label": "Sun Nov 16",
						"fiatPerG": 1.72137,
						"coinPerG": 0,
						"avghashrate": 2807.34113,
						"kwUsed": 25235.4,
						"costPerG": 0.755082
					},
					{
						"coinCode": "",
						"label": "Tue Nov 18",
						"fiatPerG": 1.822,
						"coinPerG": 0,
						"avghashrate": 2805.99733,
						"kwUsed": 50470.8,
						"costPerG": 1.510887
					},
					{
						"coinCode": "",
						"label": "Thu Nov 20",
						"fiatPerG": 0.55572,
						"coinPerG": 0,
						"avghashrate": 2808.18172,
						"kwUsed": 50470.8,
						"costPerG": 1.509712
					},
					{
						"coinCode": "",
						"label": "Sat Nov 22",
						"fiatPerG": 1.34556,
						"coinPerG": 0,
						"avghashrate": 2396.07732,
						"kwUsed": 50470.8,
						"costPerG": 1.769369
					},
					{
						"coinCode": "",
						"label": "Tue Nov 25",
						"fiatPerG": 0.71878,
						"coinPerG": 0,
						"avghashrate": 2805.10537,
						"kwUsed": 75706.2,
						"costPerG": 2.267052
					},
					{
						"coinCode": "",
						"label": "Thu Nov 27",
						"fiatPerG": 0.54732,
						"coinPerG": 0,
						"avghashrate": 2806.00327,
						"kwUsed": 50470.8,
						"costPerG": 1.510884
					},
					{
						"coinCode": "",
						"label": "Fri Nov 28",
						"fiatPerG": 1.59958,
						"coinPerG": 0,
						"avghashrate": 2804.61602,
						"kwUsed": 25235.4,
						"costPerG": 0.755815
					},
					{
						"coinCode": "",
						"label": "Sun Nov 30",
						"fiatPerG": 0.71517,
						"coinPerG": 0,
						"avghashrate": 2803.30362,
						"kwUsed": 50470.8,
						"costPerG": 1.512339
					},
					{
						"coinCode": "",
						"label": "Mon Dec 01",
						"fiatPerG": 0.48848,
						"coinPerG": 0,
						"avghashrate": 2790.22861,
						"kwUsed": 25235.4,
						"costPerG": 0.759713
					},
					{
						"coinCode": "",
						"label": "Tue Dec 02",
						"fiatPerG": 0.48257,
						"coinPerG": 0,
						"avghashrate": 2796.49168,
						"kwUsed": 25235.4,
						"costPerG": 0.758011
					},
					{
						"coinCode": "",
						"label": "Wed Dec 03",
						"fiatPerG": 0.53903,
						"coinPerG": 0,
						"avghashrate": 2789.63398,
						"kwUsed": 25235.4,
						"costPerG": 0.759875
					},
					{
						"coinCode": "",
						"label": "Thu Dec 04",
						"fiatPerG": 0.5321,
						"coinPerG": 0,
						"avghashrate": 2801.12937,
						"kwUsed": 25235.4,
						"costPerG": 0.756756
					},
					{
						"coinCode": "",
						"label": "Sat Dec 06",
						"fiatPerG": 0.4993,
						"coinPerG": 0,
						"avghashrate": 2778.10437,
						"kwUsed": 50470.8,
						"costPerG": 1.526057
					},
					{
						"coinCode": "",
						"label": "Sun Dec 07",
						"fiatPerG": 0.49974,
						"coinPerG": 0,
						"avghashrate": 2791.63777,
						"kwUsed": 25235.4,
						"costPerG": 0.759329
					},
					{
						"coinCode": "",
						"label": "Mon Dec 08",
						"fiatPerG": 0.50619,
						"coinPerG": 0,
						"avghashrate": 2787.92315,
						"kwUsed": 25235.4,
						"costPerG": 0.760341
					},
					{
						"coinCode": "",
						"label": "Tue Dec 09",
						"fiatPerG": 1.86587,
						"coinPerG": 0,
						"avghashrate": 2798.27712,
						"kwUsed": 25235.4,
						"costPerG": 0.757528
					},
					{
						"coinCode": "",
						"label": "Wed Dec 10",
						"fiatPerG": 0.70574,
						"coinPerG": 0,
						"avghashrate": 2803.89583,
						"kwUsed": 25235.4,
						"costPerG": 0.75601
					},
					{
						"coinCode": "",
						"label": "Fri Dec 12",
						"fiatPerG": 0.68886,
						"coinPerG": 0,
						"avghashrate": 2792.83707,
						"kwUsed": 50470.8,
						"costPerG": 1.518007
					}
				]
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
	exportChartsAssistant = async () => {
		const _PoolUIStore = get(PoolUIStore);
		await PoolUIStoreUpdate({ exportChartsAssistant: true }, { replace: false });
	};
	exportCharts = async () => {
		const _PoolStore = get(PoolStore);
		const _PoolUIStore = get(PoolUIStore);
		const payload: PoolPayoutInput = {
			nftID: _PoolStore.selectedPackageID,
			coinCode: _PoolStore.filterCoinCode === 'all' ? '' : _PoolStore.filterCoinCode,
			fromDt: _PoolUIStore.exportDateFrom,
			toDt: _PoolUIStore.exportDateTo,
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
	}
	clearExportChartsAssistant = async () => {
		await PoolUIStoreUpdate({ exportChartsAssistant: false, exportDateFrom: '', exportDateTo: '' }, { replace: false });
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

	exportChartsAssistant: boolean = false;
	exportChartsAssistantType: 'dailyCostAll' | 'dailyCost' | 'dailyHashrate' = 'dailyCostAll';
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
		{ text: '3m Total', id: 'totalAmount3m', dataType: 'numberFormatted', sortable: true },
		{ text: '3m Transactions', id: 'totalTransactions3m', dataType: 'numberFormatted', sortable: true }
	];
}
