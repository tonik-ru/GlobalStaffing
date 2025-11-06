import { eGetNFTStatsType } from '$lib/services/misc/types';
import { storeUpdate } from '$services/utilities/stores';
import { get, writable } from 'svelte/store';
import { AssetsManagement, AssetsManagementInterface, AssetsManagementInterfaceSearch, AssetDetails } from '../Assets/services';
import fetch from '$services/utilities/fetch';
import { isProduction } from '$services/utilities/general';
import { getParam, pushParams } from '$services/utilities/urls';
export class PoolService {
	ASSETS_MANAGEMENT: AssetsManagement = new AssetsManagement();
	ASSET_DETAILS: AssetDetails = new AssetDetails();
	POOL_PACKAGES: iPoolPackagesResult = {} as iPoolPackagesResult;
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
		const machineStats = await this.getNFTStats(_PoolStore.selectedPackageID, _PoolStore.nftStatsType);
		_PoolStore.nftStats = machineStats || ({} as iGetNFTStatsResult);
		await PoolUIStoreUpdate({ loadingPackages: false, loadingAssets: true }, { replace: false });
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		await this.viewInit();
	};

	poolPackages = async () => {
		await PoolUIStoreUpdate({ loadingPackages: true }, { replace: false });
		const request = await fetch.POSTJSONSILENT('poolPackages', {}, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
		if (request.ok) {
			this.POOL_PACKAGES = await request.json();
			if (!isProduction && this.POOL_PACKAGES.packages.length) {
				this.POOL_PACKAGES.packages[0].coinCodes[0].balance = 0.0000041232234;
				this.POOL_PACKAGES.packages[0].coinCodes[0].earning1 = 1000;
				this.POOL_PACKAGES.packages[0].coinCodes[0].earningAvg = 3000;
			}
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
			// await this.earningsInit();
		} else if (_PoolUIStore.view === 'payments') {
			await this.paymentsInit();
		}
	};

	workersInit = async () => {
		const _PoolStore = get(PoolStore);
		const assetsManagement = new AssetsManagement();
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		const search: Partial<AssetsManagementInterfaceSearch> = { mode: 0, apiParameters: { itemPerPage: 100000, nftId: _PoolStore.selectedPackageID } };
		_PoolStore.assets = await assetsManagement.loadAssets({ search: search });
		await PoolUIStoreUpdate({ loadingAssets: false }, { replace: false });
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
	};

	paymentsInit = async () => {
		const _PoolStore = get(PoolStore);
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		const response = await fetch.POSTJSON('poolPayout', { nftID: _PoolStore.selectedPackageID }, { cache: true, cacheMaxAgeSeconds: 60 });
		if (response.ok) {
			let data: iPoolPayoutResult = (await response.json()) || { payouts: [] };
			if (!isProduction) {
				data.payouts = [
					{
						id: 32510,
						poolTypeID: 3,
						createDate: '2025-11-05T03:11:06.8',
						transactionDate: '2025-11-04T20:00:58',
						coinCode: 'LKY',
						coinAmount: 14.17561084,
						fromWallet: 'LAceQgUvqu5tFJvHH3jDWUF48vTZyMLHV1,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '014e01958a5bb1165e6cde50fda3ef3b40acc98a4c68df966791adbb7cb2adcb',
						confirmations: 84
					},
					{
						id: 32509,
						poolTypeID: 3,
						createDate: '2025-11-05T03:11:06.783',
						transactionDate: '2025-11-04T20:00:55',
						coinCode: 'JKC',
						coinAmount: 44.22967503,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'fd2a772afcca0eca42b30b2fd040f9907aa431ca438195e352371db30d8a3b80',
						confirmations: 98
					},
					{
						id: 32508,
						poolTypeID: 3,
						createDate: '2025-11-05T03:11:06.767',
						transactionDate: '2025-11-04T20:01:22',
						coinCode: 'PEP',
						coinAmount: 91997.72406988,
						fromWallet: 'PpYH2GKW2mRhD2oxa2dqXuiof132gh3LLB,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '48f7265a9a5e7356179233e450ebd88d5dde10c7e1bbf90230dfdbb888de7998',
						confirmations: 91
					},
					{
						id: 32480,
						poolTypeID: 3,
						createDate: '2025-11-04T23:23:37.13',
						transactionDate: '2025-11-04T20:01:14',
						coinCode: 'DOGE',
						coinAmount: 86616.4469408,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '5a65f1eae0ed2aebb449e519ae08793ef0e0fe99f8057ccec3cf79e2b30c0f7e',
						confirmations: 16
					},
					{
						id: 32479,
						poolTypeID: 3,
						createDate: '2025-11-04T23:23:37.113',
						transactionDate: '2025-11-04T20:00:52',
						coinCode: 'LTC',
						coinAmount: 23.03628908,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '9ff6369b25c156efd7d1d859d4b7f355f8d86f0c70141d4f888ec9824d6d0209',
						confirmations: 12
					},
					{
						id: 32473,
						poolTypeID: 3,
						createDate: '2025-11-04T22:35:13.42',
						transactionDate: '2025-11-04T20:01:08',
						coinCode: 'BEL',
						coinAmount: 19.67299087,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '68006fb10d93f8e037a1c29d2e2fd80775ea1a686ed669770e7c43bd71be4c26',
						confirmations: 40
					},
					{
						id: 32449,
						poolTypeID: 3,
						createDate: '2025-11-04T03:22:48.837',
						transactionDate: '2025-11-03T20:00:45',
						coinCode: 'LKY',
						coinAmount: 13.37131782,
						fromWallet: 'L3hZB1KFbf3pqCkyhTevY286EbZ98TVSPN,LAFnuUoinrwfUJcVjwMUFtP1i1Qm8eesgR,KyrYkK5iScBotsughicEP2PSPdqRUY',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'b428ddae02e44a0f277c9b204db4f42f651c1293d8fdaf59de8b36f270cd4d7a',
						confirmations: 136
					},
					{
						id: 32448,
						poolTypeID: 3,
						createDate: '2025-11-04T03:22:48.803',
						transactionDate: '2025-11-03T20:01:11',
						coinCode: 'JKC',
						coinAmount: 44.20270354,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '238ec75331b8c196003ba50e764ffa5f6cdcd80fe6416d1c36b1630e7e89e94a',
						confirmations: 146
					},
					{
						id: 32447,
						poolTypeID: 3,
						createDate: '2025-11-04T03:22:48.777',
						transactionDate: '2025-11-03T20:01:01',
						coinCode: 'PEP',
						coinAmount: 90107.2111777,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'c5a1e6174a038b86670d1257662fd5437ed20afae16b590be76fc5b0d5bdd96a',
						confirmations: 131
					},
					{
						id: 32430,
						poolTypeID: 3,
						createDate: '2025-11-03T22:46:42.187',
						transactionDate: '2025-11-03T20:00:59',
						coinCode: 'DOGE',
						coinAmount: 84100.24794379,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '0300e18ada6835468f49ae3710df1bd470b4003931596a5da0d59c83e1e02a11',
						confirmations: 29
					},
					{
						id: 32429,
						poolTypeID: 3,
						createDate: '2025-11-03T22:46:42.167',
						transactionDate: '2025-11-03T20:00:43',
						coinCode: 'LTC',
						coinAmount: 23.02224143,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '0f1347ca4603869c530276e3efcdac0926816a6a825fdaffc64988c600f66e08',
						confirmations: 12
					},
					{
						id: 32411,
						poolTypeID: 3,
						createDate: '2025-11-03T22:30:22.847',
						transactionDate: '2025-11-03T20:00:48',
						coinCode: 'BEL',
						coinAmount: 20.19050573,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '40c5f080a57773df6c6b2fcb4bc6d0158113dcd1f3a0a6289c79040199f4327d',
						confirmations: 14
					},
					{
						id: 32379,
						poolTypeID: 3,
						createDate: '2025-11-02T23:47:22.48',
						transactionDate: '2025-11-02T20:01:12',
						coinCode: 'DOGE',
						coinAmount: 77394.35191278,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '0e4ba4a93678496e0c7a9438c075a8afbffc11566740b4c05c10ca36ba9cf049',
						confirmations: 23
					},
					{
						id: 32378,
						poolTypeID: 3,
						createDate: '2025-11-02T23:47:22.46',
						transactionDate: '2025-11-02T20:00:58',
						coinCode: 'LTC',
						coinAmount: 23.02717998,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '65fdcf06a64194ba89ea12ad4eff3a545ff0ff33645870ffab0f8c839bce5572',
						confirmations: 11
					},
					{
						id: 32365,
						poolTypeID: 3,
						createDate: '2025-11-02T23:15:04.87',
						transactionDate: '2025-11-02T20:00:59',
						coinCode: 'LKY',
						coinAmount: 12.71100334,
						fromWallet: 'KyUHVMzfp48HtoHPMryxpfbBchNGb3mGCX,KxxDAAtmeYJsCzGwyqhDnjSBWCpBJRhGBT,L9vXiqdiBQ7WTTExrwDGcGUv4iUm5i',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '5b0b1d60e8d11d64ed9568a045ae6eab84d9b3bf3971ab22f322f0cd7c5ba84b',
						confirmations: 91
					},
					{
						id: 32364,
						poolTypeID: 3,
						createDate: '2025-11-02T23:15:04.85',
						transactionDate: '2025-11-02T20:01:26',
						coinCode: 'JKC',
						coinAmount: 44.21218556,
						fromWallet: '7T6Gao3kYKFkjU79fwqpjudd2JH1vUieSF,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'd6a05c55bb9d53f43fd4929910686482bc590651efb27bae545f143ebeb43042',
						confirmations: 90
					},
					{
						id: 32363,
						poolTypeID: 3,
						createDate: '2025-11-02T23:15:04.823',
						transactionDate: '2025-11-02T20:01:16',
						coinCode: 'PEP',
						coinAmount: 81792.54328896,
						fromWallet: 'PYwcdWKxXnTtCv8KEn8SyjNssGuPmHebs9,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'd5345bbc2c8ec96423bda7a4015652b30e00356bfb1cd9bd55b577fbcfdd8e21',
						confirmations: 105
					},
					{
						id: 32352,
						poolTypeID: 3,
						createDate: '2025-11-02T22:26:25.747',
						transactionDate: '2025-11-02T20:01:03',
						coinCode: 'BEL',
						coinAmount: 19.06650502,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '4ada16c983543a8f952409fde715f1e96d752c01feb48513c7c84c0e1df3a371',
						confirmations: 25
					},
					{
						id: 32329,
						poolTypeID: 3,
						createDate: '2025-11-02T00:48:24.137',
						transactionDate: '2025-11-01T21:00:14',
						coinCode: 'LTC',
						coinAmount: 23.19267088,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '30fab3d2fbcd72bce4a01e8fb1d5110b9853caef739de2616cd7827cfbfeb37e',
						confirmations: 17
					},
					{
						id: 32317,
						poolTypeID: 3,
						createDate: '2025-11-02T00:32:05.04',
						transactionDate: '2025-11-01T21:00:27',
						coinCode: 'DOGE',
						coinAmount: 78901.46633376,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '47ad52c0def13fcd72631704be0f48862c6cf3286c9cb5cc57c1f98d2733cf2c',
						confirmations: 20
					},
					{
						id: 32305,
						poolTypeID: 3,
						createDate: '2025-11-02T00:16:02.507',
						transactionDate: '2025-11-01T21:00:15',
						coinCode: 'LKY',
						coinAmount: 13.33671346,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '420427930fe444ab81dca74cdb70b5879b76da4c0515c83e63be88c522cb9dcf',
						confirmations: 65
					},
					{
						id: 32304,
						poolTypeID: 3,
						createDate: '2025-11-02T00:16:02.49',
						transactionDate: '2025-11-01T21:00:41',
						coinCode: 'JKC',
						coinAmount: 44.52992808,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '8c68c6bb4490e966d293c03d0468c6da01b29e763b913752864b6e76721d0581',
						confirmations: 75
					},
					{
						id: 32303,
						poolTypeID: 3,
						createDate: '2025-11-02T00:16:02.473',
						transactionDate: '2025-11-01T21:00:32',
						coinCode: 'PEP',
						coinAmount: 84206.09401743,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'f53f89f0681b071e41520721bf375112059c2abdc134c8f04ab20e7c82e11e04',
						confirmations: 76
					},
					{
						id: 32293,
						poolTypeID: 3,
						createDate: '2025-11-01T23:11:16.717',
						transactionDate: '2025-11-01T21:00:18',
						coinCode: 'BEL',
						coinAmount: 19.89931161,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'e69c814e746619f89f06917b59bb3d87c4685c0a16c4c771007feb1f29f38484',
						confirmations: 10
					},
					{
						id: 32265,
						poolTypeID: 3,
						createDate: '2025-11-01T02:20:28.273',
						transactionDate: '2025-10-31T21:00:29',
						coinCode: 'LKY',
						coinAmount: 15.8148184,
						fromWallet: 'L9mWPBVk7Hxua7gGpvGbpKM35mDtBEqVBM,LBDp75wKnu4QtnypZCjyfDRBHczy1L4YAJ,LHrQdZf8bYh84mmQZMAgHax5ZiwCwQ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'aa8f0062a1b4ffe60275b4b1c9c5e2c1cc1028a989e7c5b207ebb6562e1cc64b',
						confirmations: 64
					},
					{
						id: 32264,
						poolTypeID: 3,
						createDate: '2025-11-01T02:20:28.25',
						transactionDate: '2025-10-31T21:00:56',
						coinCode: 'JKC',
						coinAmount: 45.37967978,
						fromWallet: '7ePkPF76AXVqTescLP9JoPPRKkBCsFGCtA,7oYfe7cEicoBdzZDjmBwN1mx2TBGyuqovh,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '3e6a61afc47e3bc712bccfd77c2c28b6990bb9434b050db645814be06df77816',
						confirmations: 63
					},
					{
						id: 32263,
						poolTypeID: 3,
						createDate: '2025-11-01T02:20:28.22',
						transactionDate: '2025-10-31T21:00:47',
						coinCode: 'PEP',
						coinAmount: 98700.80354064,
						fromWallet: 'PeswNqjFFCnQsyfzySDKBFEabUp6mHdizG,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'dc3d15ec7a935b297711d974566698962a1f9dbadcede9dc8120f02d2aee3cd9',
						confirmations: 67
					},
					{
						id: 32242,
						poolTypeID: 3,
						createDate: '2025-11-01T00:42:49.463',
						transactionDate: '2025-10-31T21:00:41',
						coinCode: 'DOGE',
						coinAmount: 89175.79783497,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'a354af21b7586dfb1608b0d62cdab925ba47b35cffa33eaa32717eb9edaa6e40',
						confirmations: 24
					},
					{
						id: 32241,
						poolTypeID: 3,
						createDate: '2025-11-01T00:42:49.43',
						transactionDate: '2025-10-31T21:00:27',
						coinCode: 'LTC',
						coinAmount: 23.63524989,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'a20c6389b955f302afa7b5c20147ea58573813db62b271d1989866943121250b',
						confirmations: 9
					},
					{
						id: 32213,
						poolTypeID: 3,
						createDate: '2025-10-31T22:48:55.05',
						transactionDate: '2025-10-31T21:00:32',
						coinCode: 'BEL',
						coinAmount: 23.63524989,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'd8cfd5f60054dd3179c93b79269d0897643f0c38c29aa18ce237b61ee68f1b75',
						confirmations: 15
					},
					{
						id: 32193,
						poolTypeID: 3,
						createDate: '2025-10-31T04:23:24.727',
						transactionDate: '2025-10-30T21:00:42',
						coinCode: 'LKY',
						coinAmount: 13.29056536,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'd8cb46fb9eb1300a3079d9cdfde22955f9a786b3fd24b6a519a00a6c137f414b',
						confirmations: 144
					},
					{
						id: 32192,
						poolTypeID: 3,
						createDate: '2025-10-31T04:23:24.713',
						transactionDate: '2025-10-30T21:01:11',
						coinCode: 'JKC',
						coinAmount: 22.68014567,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'd4320e677ec8003dedae54aac967b7fa42463e8cccdfcf36b275f35678b12b9c',
						confirmations: 145
					},
					{
						id: 32191,
						poolTypeID: 3,
						createDate: '2025-10-31T04:23:24.7',
						transactionDate: '2025-10-30T21:01:01',
						coinCode: 'PEP',
						coinAmount: 91537.06792573,
						fromWallet: 'PtuDuRoSGe9oTEJYMYCjuN4RzBC5ZuVp4S,PihmYexdjx2w3P9r4ibjCZavaxf6L1qCKM,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJS',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'b7223bd1fd1947c2b5838f1dbd40caf18cf6da0f174e2e9646c404189de79a4c',
						confirmations: 136
					},
					{
						id: 32174,
						poolTypeID: 3,
						createDate: '2025-10-31T00:19:21.123',
						transactionDate: '2025-10-30T21:00:40',
						coinCode: 'LTC',
						coinAmount: 23.62515174,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '661ae9a38e15b3ec0a922f9b180f5d01bb661ae8ee922ca13e63996f3d2ef1a6',
						confirmations: 14
					},
					{
						id: 32164,
						poolTypeID: 3,
						createDate: '2025-10-31T00:03:09.907',
						transactionDate: '2025-10-30T21:00:55',
						coinCode: 'DOGE',
						coinAmount: 78293.75286636,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '6cc28ec769986376f4fd1dfd8a34ba0d69f78c57eb0a6049526df8c7447b93dd',
						confirmations: 13
					},
					{
						id: 32157,
						poolTypeID: 1,
						createDate: '2025-10-30T23:46:47.58',
						transactionDate: '2025-10-30T22:47:43',
						coinCode: 'LTC',
						coinAmount: 0.01731451,
						fromWallet: 'LMzkm3UQ6s2EmNjujYuQFfwLSWqLtZxwB7',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '8d007e3d0f3518c0ca98c1f2ab353bb1d667e2d765996aa673f0b9ef2bdcbbf5',
						confirmations: 11
					},
					{
						id: 32144,
						poolTypeID: 3,
						createDate: '2025-10-30T23:14:27.91',
						transactionDate: '2025-10-30T21:00:46',
						coinCode: 'BEL',
						coinAmount: 22.49114445,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '583526491df3b044a06b2c3d794abd5d4322c366910b127ea9234a0373b7d904',
						confirmations: 22
					},
					{
						id: 32118,
						poolTypeID: 3,
						createDate: '2025-10-30T01:34:03.3',
						transactionDate: '2025-10-29T21:01:05',
						coinCode: 'DOGE',
						coinAmount: 74510.91602465,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'e1363baeebb8dc08c65c54c71a61ffd36816caa435921e8e097eaff282a7ee8e',
						confirmations: 25
					},
					{
						id: 32117,
						poolTypeID: 3,
						createDate: '2025-10-30T01:34:03.28',
						transactionDate: '2025-10-29T21:00:46',
						coinCode: 'LTC',
						coinAmount: 23.64675215,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'a76af04428a51928790479db81d9a68aa6e70811978da6cb996edc6db1c699ec',
						confirmations: 8
					},
					{
						id: 32102,
						poolTypeID: 3,
						createDate: '2025-10-30T00:29:09.027',
						transactionDate: '2025-10-29T21:00:54',
						coinCode: 'BEL',
						coinAmount: 20.71455488,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '3d453e610b074ba517f04dc81a87ab274d946d154f4c9f90490805dc887df2b9',
						confirmations: 28
					},
					{
						id: 32083,
						poolTypeID: 3,
						createDate: '2025-10-30T00:12:42.047',
						transactionDate: '2025-10-29T21:00:50',
						coinCode: 'LKY',
						coinAmount: 15.89061744,
						fromWallet: 'KxtacGaSSDp61LLmyQB21YAWdyra1zzW1m,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'f5840c9bee52d1ec9100d1b1d5461f3db138a0f5baf68367237a49a5136fee92',
						confirmations: 112
					},
					{
						id: 32082,
						poolTypeID: 3,
						createDate: '2025-10-30T00:12:42.023',
						transactionDate: '2025-10-29T21:01:22',
						coinCode: 'JKC',
						coinAmount: 45.40176412,
						fromWallet: '7VVDRqYorFkcMXmdDDJ6LgdgGa9ZNNbuPh,7Y22yAgjVgTSVeshCvxwHQcfoKqwmu4r7J,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '9a2a2d8bd5afdc37e9f16529a36828ae99bca0819c44e019552933e861b598d5',
						confirmations: 109
					},
					{
						id: 32081,
						poolTypeID: 3,
						createDate: '2025-10-30T00:12:42.003',
						transactionDate: '2025-10-29T21:01:12',
						coinCode: 'PEP',
						coinAmount: 83221.43364662,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '671b20ef3deb70bca81c2762b1ee629cc305b127c33bb0b4422ea32128d6f1aa',
						confirmations: 106
					},
					{
						id: 32031,
						poolTypeID: 3,
						createDate: '2025-10-29T00:21:14.797',
						transactionDate: '2025-10-28T21:01:28',
						coinCode: 'LKY',
						coinAmount: 15.12424078,
						fromWallet: 'LGPh3SLXtJ8sSFcS7HBpSwVCS7cfCWEkZa,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'df2c071a2005ef36f31b355b4689e218e05e63fa009055cc898b69a1947efb8e',
						confirmations: 107
					},
					{
						id: 32030,
						poolTypeID: 3,
						createDate: '2025-10-29T00:21:14.77',
						transactionDate: '2025-10-28T21:01:10',
						coinCode: 'DOGE',
						coinAmount: 89308.00868505,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '783ad01025c5dda80b06242824afbf7fddb100e2751e682e6739e639ec7f55b1',
						confirmations: 39
					},
					{
						id: 32029,
						poolTypeID: 3,
						createDate: '2025-10-29T00:21:14.73',
						transactionDate: '2025-10-28T21:01:05',
						coinCode: 'JKC',
						coinAmount: 47.48584233,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '30c28130d3c0aee641e21898eaf9bc92b5a863e5168b887b303d79ceac3f0a0d',
						confirmations: 113
					},
					{
						id: 32028,
						poolTypeID: 3,
						createDate: '2025-10-29T00:21:14.713',
						transactionDate: '2025-10-28T21:01:02',
						coinCode: 'PEP',
						coinAmount: 98082.007345,
						fromWallet: 'PfpvbeBWgWBMGiXCtscFYJFrsoSqFFnipT,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '30af42d023a011015507b86b5b8ce8626f5406ce04088c5bc1f20ef7de4fce7c',
						confirmations: 110
					},
					{
						id: 32027,
						poolTypeID: 3,
						createDate: '2025-10-29T00:21:14.693',
						transactionDate: '2025-10-28T21:01:01',
						coinCode: 'LTC',
						coinAmount: 24.73220955,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'f6053aed5583400d9ebb762188929c3c1c5a393921d8a36a84aa6dcb22fcb2c3',
						confirmations: 15
					},
					{
						id: 32002,
						poolTypeID: 3,
						createDate: '2025-10-28T22:43:46.04',
						transactionDate: '2025-10-28T21:01:24',
						coinCode: 'BEL',
						coinAmount: 24.73220955,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'edc66ffad553871db3b0a32c6379967e86007bb4db8209cb6d837f00aa0fac5d',
						confirmations: 8
					},
					{
						id: 31953,
						poolTypeID: 3,
						createDate: '2025-10-28T00:13:05.203',
						transactionDate: '2025-10-27T21:01:36',
						coinCode: 'LKY',
						coinAmount: 13.59814585,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '2f8a7063804c0d4014f4adb9dbeaeda46a94cbf0af61b79ce08b0dd7770c208b',
						confirmations: 69
					},
					{
						id: 31952,
						poolTypeID: 3,
						createDate: '2025-10-28T00:13:05.183',
						transactionDate: '2025-10-27T21:01:19',
						coinCode: 'DOGE',
						coinAmount: 80841.41681512,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'fec2c693a75b88a0a7e207375c1f5460127f97b76276f70946da028fcb01917e',
						confirmations: 38
					},
					{
						id: 31951,
						poolTypeID: 3,
						createDate: '2025-10-28T00:13:05.163',
						transactionDate: '2025-10-27T21:01:14',
						coinCode: 'JKC',
						coinAmount: 23.98262056,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'f398c95e3dd2e5fbf2a0721841ddc4ed3deaa645409cf7a255dcdd020a961827',
						confirmations: 90
					},
					{
						id: 31950,
						poolTypeID: 3,
						createDate: '2025-10-28T00:13:05.14',
						transactionDate: '2025-10-27T21:01:13',
						coinCode: 'PEP',
						coinAmount: 89119.41801285,
						fromWallet: 'PcRMMPed7MVEiqdAkMAM98r22pHDcbJESQ,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'a688a0395757f94d45fc60eed9cc0d96b2fe2bb941ba47606af29b2660efcafa',
						confirmations: 77
					},
					{
						id: 31949,
						poolTypeID: 3,
						createDate: '2025-10-28T00:13:05.12',
						transactionDate: '2025-10-27T21:01:11',
						coinCode: 'LTC',
						coinAmount: 24.98189642,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '2868f14f067965a25426220ebdf5c9df54b1335c6861a69e73a96b9abb4ce28c',
						confirmations: 20
					},
					{
						id: 31933,
						poolTypeID: 3,
						createDate: '2025-10-27T22:52:07.883',
						transactionDate: '2025-10-27T21:01:34',
						coinCode: 'BEL',
						coinAmount: 24.98189642,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '5990f300d3c0cb36fb5f4a8ade817484e1acd2890c6f5fa212901b378c8be8b7',
						confirmations: 14
					},
					{
						id: 31912,
						poolTypeID: 3,
						createDate: '2025-10-27T04:10:22.38',
						transactionDate: '2025-10-26T21:00:48',
						coinCode: 'LKY',
						coinAmount: 15.20607486,
						fromWallet: 'L7hiVa7iMe711cRBjZ8o3ziexvTwymMtpK,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'b2aeb845ef770179b825a8329bae3591518ee6cb5f9b2cf8decd01cfa4301be2',
						confirmations: 106
					},
					{
						id: 31911,
						poolTypeID: 3,
						createDate: '2025-10-27T04:10:22.36',
						transactionDate: '2025-10-26T21:00:25',
						coinCode: 'JKC',
						coinAmount: 47.96869042,
						fromWallet: '7c7S1bxujucfMVF2f5qQNZYnh9UoEpockR,7bh24QPY37R3uyAqtS5ojmLs8z81N5vjPr,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '5acf5e309d2568e798449894de3c43b6cb94aaea2ed836db82eb0a73a91527b4',
						confirmations: 97
					},
					{
						id: 31910,
						poolTypeID: 3,
						createDate: '2025-10-27T04:10:22.333',
						transactionDate: '2025-10-26T21:00:23',
						coinCode: 'PEP',
						coinAmount: 95937.3808512,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '1b2b6094e278ab7bc1309550101e8c142a7759aa72683f4a5ddce88d737a1c45',
						confirmations: 112
					},
					{
						id: 31895,
						poolTypeID: 3,
						createDate: '2025-10-27T00:38:32.777',
						transactionDate: '2025-10-26T21:00:21',
						coinCode: 'LTC',
						coinAmount: 24.98369293,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '3e2e8dd96f4145868feaceec36f41854054b774d6f97ca419014466fa6d3b83f',
						confirmations: 16
					},
					{
						id: 31883,
						poolTypeID: 3,
						createDate: '2025-10-27T00:22:10.983',
						transactionDate: '2025-10-26T21:00:29',
						coinCode: 'DOGE',
						coinAmount: 87992.56649946,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'a1b7f665816ceacf0e390cb5a6791aa7dd0fd32e02d6daa118e499e0a6961583',
						confirmations: 27
					},
					{
						id: 31867,
						poolTypeID: 3,
						createDate: '2025-10-26T23:00:57.39',
						transactionDate: '2025-10-26T21:00:45',
						coinCode: 'BEL',
						coinAmount: 24.98369293,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'ddc78fbe2c353ca600540985b0904f390f947bc489ab0e788fa84ca6f1de06a0',
						confirmations: 23
					},
					{
						id: 31847,
						poolTypeID: 3,
						createDate: '2025-10-26T00:30:46.96',
						transactionDate: '2025-10-25T21:00:30',
						coinCode: 'LTC',
						coinAmount: 25.22467952,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'f9a1eb82170d40802e69185fc9574973c991cc26b8912d81519773a11cf0e9c7',
						confirmations: 14
					},
					{
						id: 31807,
						poolTypeID: 3,
						createDate: '2025-10-26T00:14:25.033',
						transactionDate: '2025-10-25T21:00:58',
						coinCode: 'LKY',
						coinAmount: 13.80294463,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '6db28042b302562bc3a5090813db8ab7c08d1684c64f9fc9e082e1ff90287b3f',
						confirmations: 112
					},
					{
						id: 31806,
						poolTypeID: 3,
						createDate: '2025-10-26T00:14:25.013',
						transactionDate: '2025-10-25T21:00:53',
						coinCode: 'BEL',
						coinAmount: 25.22467952,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '5350f4db7554a5e2846c8831bb2c551c134845ea54e1ff72eb3995745dce34f5',
						confirmations: 30
					},
					{
						id: 31805,
						poolTypeID: 3,
						createDate: '2025-10-26T00:14:24.997',
						transactionDate: '2025-10-25T21:00:41',
						coinCode: 'DOGE',
						coinAmount: 86419.75203552,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'd49321c692340b8c9da6a1fb08402d5825035df9894ebfd6976646b4959f92fa',
						confirmations: 21
					},
					{
						id: 31804,
						poolTypeID: 3,
						createDate: '2025-10-26T00:14:24.977',
						transactionDate: '2025-10-25T21:00:35',
						coinCode: 'JKC',
						coinAmount: 48.43138467,
						fromWallet: '7nnPR62CcmVqtph1tSwWYyxBYGSdsvQUKe,7qexnWr6Az5gbNJweiShrdeqE14XPWYhT2',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'b199459b37962a79a707eef076f86aad33e50cdfeb4ff397dedd79bd1ba8838d',
						confirmations: 130
					},
					{
						id: 31803,
						poolTypeID: 3,
						createDate: '2025-10-26T00:14:24.957',
						transactionDate: '2025-10-25T21:00:33',
						coinCode: 'PEP',
						coinAmount: 95409.82781644,
						fromWallet: 'PjPg87BUJhF19y9fszd3rjWuw9GJrRABJf,PkS67VdP7dVF87f4GMbGvA8SRqFtjJVTP8,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJS',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'd1958125c4c9813b3641251f10486e04685e8989859a1903819ef8d780890c93',
						confirmations: 109
					},
					{
						id: 31779,
						poolTypeID: 3,
						createDate: '2025-10-25T02:49:10.857',
						transactionDate: '2025-10-24T21:00:41',
						coinCode: 'LTC',
						coinAmount: 25.4751324,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '71bf398efe94f98612d3f75e0f2b552be512bf15dccf379d066287652e3386f9',
						confirmations: 12
					},
					{
						id: 31768,
						poolTypeID: 3,
						createDate: '2025-10-25T02:32:55.903',
						transactionDate: '2025-10-24T21:00:50',
						coinCode: 'DOGE',
						coinAmount: 86335.2237036,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'ba2d4dc5c4657133f94573e833840ae9e238c11bc2dc9431c5c803f3947c5617',
						confirmations: 30
					},
					{
						id: 31757,
						poolTypeID: 3,
						createDate: '2025-10-25T00:55:19.343',
						transactionDate: '2025-10-24T21:01:05',
						coinCode: 'BEL',
						coinAmount: 25.4751324,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'f5e16618684d86a37b08ab598be99a8bf16f389c21aa6f67f9b427eee26e000a',
						confirmations: 14
					},
					{
						id: 31742,
						poolTypeID: 3,
						createDate: '2025-10-25T00:22:45.317',
						transactionDate: '2025-10-24T21:01:07',
						coinCode: 'LKY',
						coinAmount: 14.99160591,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '716f5fd89459f99c9ac91a6735afbb1d76844c31e211adb8e55d6bb718be3ca3',
						confirmations: 81
					},
					{
						id: 31741,
						poolTypeID: 3,
						createDate: '2025-10-25T00:22:45.3',
						transactionDate: '2025-10-24T21:00:45',
						coinCode: 'JKC',
						coinAmount: 48.9122542,
						fromWallet: '7ZyWhDcddDFuDraFuhy1pDm3mbirccm3Dv,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '4f0ecd9988a1ed2f143de3874543d7e74a24c3c98d3f4904cc37413449e85cae',
						confirmations: 85
					},
					{
						id: 31740,
						poolTypeID: 3,
						createDate: '2025-10-25T00:22:45.273',
						transactionDate: '2025-10-24T21:00:41',
						coinCode: 'PEP',
						coinAmount: 94400.65062144,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '6d1d8f1ead4bbc4686252068a4952c5f3b21a2dd6bb9d7283026aa127007be45',
						confirmations: 83
					},
					{
						id: 31712,
						poolTypeID: 3,
						createDate: '2025-10-24T04:19:24.98',
						transactionDate: '2025-10-23T21:01:16',
						coinCode: 'LKY',
						coinAmount: 15.33431012,
						fromWallet: 'L2HpV9q6shMi32t9VrCuW7vnHe6d3UbFZN,LBjFXpDmCG2nWBgRFJJuWYcaHufnwrA7Ax,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrF',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '5461efb96e918cc490f45c871b470db2343bada20d9297b80d60a02e85ecf018',
						confirmations: 132
					},
					{
						id: 31711,
						poolTypeID: 3,
						createDate: '2025-10-24T04:19:24.96',
						transactionDate: '2025-10-23T21:00:54',
						coinCode: 'JKC',
						coinAmount: 48.83538257,
						fromWallet: '7gRUHfRNs1LiRNJCN1dpgMhSxY8pBpx4E8,7YFYuTuiSVo4HzSBbinacTbSVptEaVeXgR,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '5ef402288e82d04ac7f37255b9004c5f605bf970f8431246666b3fe013506124',
						confirmations: 131
					},
					{
						id: 31710,
						poolTypeID: 3,
						createDate: '2025-10-24T04:19:24.937',
						transactionDate: '2025-10-23T21:00:52',
						coinCode: 'PEP',
						coinAmount: 95985.94444683,
						fromWallet: 'PZU8oXYEQLdyyVB3n8B51hBJpnVNATVp3B,PZ4vHk5XxLqFZTnz2iCZJprcGFDZZkndid,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJS',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '25e2ffed8d75eb0cfd37d8ad3d9df79bbfd65783e2e66425198b7af7f3c2f21d',
						confirmations: 134
					},
					{
						id: 31684,
						poolTypeID: 3,
						createDate: '2025-10-23T23:58:56.91',
						transactionDate: '2025-10-23T21:00:51',
						coinCode: 'LTC',
						coinAmount: 25.43509509,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '89e3652a0caa030999fd957a2c86af0404cf0ccb51a0b2ed28ebc534abb607a4',
						confirmations: 21
					},
					{
						id: 31672,
						poolTypeID: 3,
						createDate: '2025-10-23T23:42:42.337',
						transactionDate: '2025-10-23T21:00:58',
						coinCode: 'DOGE',
						coinAmount: 90116.54190387,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '8c88005efc30833e5930f948a0ed04d74082f58a95bd6a1f5cd8686578dfdcec',
						confirmations: 26
					},
					{
						id: 31665,
						poolTypeID: 3,
						createDate: '2025-10-23T23:26:25.61',
						transactionDate: '2025-10-23T21:01:14',
						coinCode: 'BEL',
						coinAmount: 25.43509509,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'a938c681a27b9aa673b850b7d86cebaceccd721326366c4d0384f5f9e42b65e4',
						confirmations: 11
					},
					{
						id: 31629,
						poolTypeID: 3,
						createDate: '2025-10-23T04:10:45.85',
						transactionDate: '2025-10-22T21:01:27',
						coinCode: 'LKY',
						coinAmount: 14.13995059,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '8d29d6107a5ade79cc84fa2648d28a513f28ac6be5bb345f2e11c5e301fc118b',
						confirmations: 88
					},
					{
						id: 31628,
						poolTypeID: 3,
						createDate: '2025-10-23T04:10:45.83',
						transactionDate: '2025-10-22T21:01:04',
						coinCode: 'JKC',
						coinAmount: 48.92716467,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'd4dd9cdf54766e9f032bf1fc9b1bf75282104f18eff8d7432eec79e10470edc6',
						confirmations: 93
					},
					{
						id: 31627,
						poolTypeID: 3,
						createDate: '2025-10-23T04:10:45.81',
						transactionDate: '2025-10-22T21:01:01',
						coinCode: 'PEP',
						coinAmount: 95236.7260465,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'c73d50dd6177eef51ca93cac9b857762cd046f6343eaa5bd4ca9ed76223ff51a',
						confirmations: 91
					},
					{
						id: 31613,
						poolTypeID: 3,
						createDate: '2025-10-23T00:23:05.87',
						transactionDate: '2025-10-22T21:01:00',
						coinCode: 'LTC',
						coinAmount: 25.48289827,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '5796c3bc6513ced2d11004e87ec41a622acf0caac213dc19284e3e1e383ffa33',
						confirmations: 8
					},
					{
						id: 31600,
						poolTypeID: 3,
						createDate: '2025-10-23T00:06:38.473',
						transactionDate: '2025-10-22T21:01:08',
						coinCode: 'DOGE',
						coinAmount: 87966.96482804,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'e8beae97a1b6caa8081b6b4b3d23c81f55481d1bf083ab7c8b2447dbf85d672b',
						confirmations: 16
					},
					{
						id: 31588,
						poolTypeID: 3,
						createDate: '2025-10-22T23:01:50.943',
						transactionDate: '2025-10-22T21:01:24',
						coinCode: 'BEL',
						coinAmount: 25.12613769,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'ed29c89c63f794f21111c4447a651a92bd37bddf1616ae1adff5fe21a5e9bfe7',
						confirmations: 25
					},
					{
						id: 31571,
						poolTypeID: 3,
						createDate: '2025-10-22T04:36:31.87',
						transactionDate: '2025-10-21T21:01:37',
						coinCode: 'LKY',
						coinAmount: 15.12668639,
						fromWallet: 'LEag8AvL4kXVRQYSDmEBoGzW6yCRysDXuC,LGKDVwK8FsDNXZ4byUJHChWv6XSndNMFhC,LHJUAKN3bHz2MCiWfBD7Dom1wxTUgf',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '7855f526e48a9da8c4071830643fa947b3992f82d3ae41ec20b1085cd531034c',
						confirmations: 138
					},
					{
						id: 31570,
						poolTypeID: 3,
						createDate: '2025-10-22T04:36:31.86',
						transactionDate: '2025-10-21T21:01:15',
						coinCode: 'JKC',
						coinAmount: 49.19247609,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'a948053b07d182f9d85e991b02f6d5c521f8b5f698ae1f3853893b4ff43c8c53',
						confirmations: 153
					},
					{
						id: 31569,
						poolTypeID: 3,
						createDate: '2025-10-22T04:36:31.84',
						transactionDate: '2025-10-21T21:01:13',
						coinCode: 'PEP',
						coinAmount: 97450.29514617,
						fromWallet: 'PsWWXPJ4hV28RK6BgaExkayoCy63GhfVsv,Pnrojg8kVENBDzeU2CNrCDCndjRHc4Nkxu,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJS',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'db9159b6c80dde24c5c1f31ad36423715cfb0d4953bcc33d777288d170ddac29',
						confirmations: 143
					},
					{
						id: 31540,
						poolTypeID: 3,
						createDate: '2025-10-22T01:04:59.66',
						transactionDate: '2025-10-21T21:01:12',
						coinCode: 'LTC',
						coinAmount: 25.6210813,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '4b93b9b9d65d4456eef28c2d671b4724716ec5c3e090eb5ef942ec5f9f793268',
						confirmations: 11
					},
					{
						id: 31526,
						poolTypeID: 3,
						createDate: '2025-10-22T00:48:30.47',
						transactionDate: '2025-10-21T21:01:22',
						coinCode: 'DOGE',
						coinAmount: 90006.8586069,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '647178b1b1b7483b8354f6ad6a976f23ba05dfcdd096fa8e0e2d963e34678779',
						confirmations: 20
					},
					{
						id: 31519,
						poolTypeID: 3,
						createDate: '2025-10-21T23:43:40.543',
						transactionDate: '2025-10-21T21:01:35',
						coinCode: 'BEL',
						coinAmount: 25.49297589,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '09e8a14796e2de1cd2824a4e7dd1154c7be02c177c77ddbcfc669be086cd3433',
						confirmations: 11
					},
					{
						id: 31506,
						poolTypeID: 1,
						createDate: '2025-10-21T22:54:53.917',
						transactionDate: '2025-10-21T22:29:17',
						coinCode: 'DOGE',
						coinAmount: 16.71387576,
						fromWallet: 'D7wNfYS5SPdmYJpEkejrPYW1wCATS4amwa',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'c7bbb08ee551ede0a4f200cc18fd4c56e97169d687a183192d0812b349273a54',
						confirmations: 18
					},
					{
						id: 31484,
						poolTypeID: 3,
						createDate: '2025-10-21T04:13:11.73',
						transactionDate: '2025-10-20T21:00:48',
						coinCode: 'LKY',
						coinAmount: 15.09971789,
						fromWallet: 'L7x55hAzzJnQawk17CFz2x4GJV9xAULPK8,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'e9f5e12317300815228909d9bce9d419d46fc47849937d1218ff98f571ec985f',
						confirmations: 108
					},
					{
						id: 31483,
						poolTypeID: 3,
						createDate: '2025-10-21T04:13:11.697',
						transactionDate: '2025-10-20T21:00:25',
						coinCode: 'JKC',
						coinAmount: 49.34548331,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'f5c8fa4fe89ef395112b95674b25ed1b99c50a34723af824c93027a3a575d37d',
						confirmations: 122
					},
					{
						id: 31482,
						poolTypeID: 3,
						createDate: '2025-10-21T04:13:11.667',
						transactionDate: '2025-10-20T21:00:23',
						coinCode: 'PEP',
						coinAmount: 94521.27329026,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '68e9976e5a41520c2671d9d9fe5b325f59fc187793aeb4a04b6797444ed91477',
						confirmations: 122
					},
					{
						id: 31461,
						poolTypeID: 3,
						createDate: '2025-10-20T23:52:31.583',
						transactionDate: '2025-10-20T21:00:22',
						coinCode: 'LTC',
						coinAmount: 25.70077256,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'd8776e1cfe6ba36db26465a7a2cd6beea88a8aeabdcfa0da7a46975e481c5b0f',
						confirmations: 12
					},
					{
						id: 31451,
						poolTypeID: 3,
						createDate: '2025-10-20T23:36:25.047',
						transactionDate: '2025-10-20T21:00:45',
						coinCode: 'BEL',
						coinAmount: 23.95312002,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '6a6d11a005af35a6bc629bfeeaf6d1ce809e636d29f31cb90a0ce93edbb0364f',
						confirmations: 17
					},
					{
						id: 31450,
						poolTypeID: 3,
						createDate: '2025-10-20T23:36:24.993',
						transactionDate: '2025-10-20T21:00:29',
						coinCode: 'DOGE',
						coinAmount: 90338.2155484,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '3038be326aa7dd39f1b47867090de59bc476afb2ec6f45de3c334f64fe90224a',
						confirmations: 28
					},
					{
						id: 31416,
						poolTypeID: 3,
						createDate: '2025-10-20T04:21:57.34',
						transactionDate: '2025-10-19T21:00:58',
						coinCode: 'LKY',
						coinAmount: 14.88636055,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'ef200eabc413f664151f553e05f5b2561395ddd1861244413ad7906a3b8b4ffc',
						confirmations: 98
					},
					{
						id: 31415,
						poolTypeID: 3,
						createDate: '2025-10-20T04:21:57.32',
						transactionDate: '2025-10-19T21:00:35',
						coinCode: 'JKC',
						coinAmount: 49.29258462,
						fromWallet: '7fMPtqhdpg92Qq1P664agbNv9Ds7AHAeyg,7gyUkyiiCEpryZTevafvRqze9SiWaWLett,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '70e78bb79f7523c0f6ca749d83802f71c2793a74f6c8b75c3e370382e4e39bcc',
						confirmations: 100
					},
					{
						id: 31414,
						poolTypeID: 3,
						createDate: '2025-10-20T04:21:57.303',
						transactionDate: '2025-10-19T21:00:34',
						coinCode: 'PEP',
						coinAmount: 99028.80251604,
						fromWallet: 'PcqvhrcC96t8V5HKaVzMxc8HNQYRJqJSwk,PbHe2Ttiy6EuWisrfQmDEr8A4AQBAt5fCX,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJS',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '86d49a242e11243fc830b3e41226df49d4fb25782e89f8ea2e35fce85c0ec163',
						confirmations: 97
					},
					{
						id: 31389,
						poolTypeID: 3,
						createDate: '2025-10-20T00:50:32.543',
						transactionDate: '2025-10-19T21:00:40',
						coinCode: 'DOGE',
						coinAmount: 88213.18790576,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '2b28e573282e52112bc3a5faf86f3bfafd7e64205ffe11af5c8eb376c3a5de80',
						confirmations: 26
					},
					{
						id: 31388,
						poolTypeID: 3,
						createDate: '2025-10-20T00:50:32.527',
						transactionDate: '2025-10-19T21:00:32',
						coinCode: 'LTC',
						coinAmount: 25.67322116,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '45c4b84bcbbbb3f0b65ff7f47af93a7eb3d445009268729588ce640eecd09c13',
						confirmations: 12
					},
					{
						id: 31374,
						poolTypeID: 3,
						createDate: '2025-10-19T23:45:41.633',
						transactionDate: '2025-10-19T21:00:55',
						coinCode: 'BEL',
						coinAmount: 23.36263125,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '41aea28295781dd6cd27f372e38c7214e7c99807ecc54587d2fa0a5008caf074',
						confirmations: 29
					},
					{
						id: 31351,
						poolTypeID: 3,
						createDate: '2025-10-19T02:20:04.693',
						transactionDate: '2025-10-18T21:01:09',
						coinCode: 'LKY',
						coinAmount: 15.41049426,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '9d90f3302100152c002d38c9411898f85f4a173187444503594ad86434b2414e',
						confirmations: 82
					},
					{
						id: 31350,
						poolTypeID: 3,
						createDate: '2025-10-19T02:20:04.68',
						transactionDate: '2025-10-18T21:00:47',
						coinCode: 'JKC',
						coinAmount: 48.00777029,
						fromWallet: '7i8yZzWXhvm23CiVjRmuH8Q6idr13owg6m,7c6vJvt7MYomqBEtV9C63HUCMHdZzj7rNY',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '7e10585db9a4afceb86f9dcdb9aca36a895ce0d89333fa2b4d77cc169e722b59',
						confirmations: 74
					},
					{
						id: 31349,
						poolTypeID: 3,
						createDate: '2025-10-19T02:20:04.663',
						transactionDate: '2025-10-18T21:00:44',
						coinCode: 'PEP',
						coinAmount: 95103.39295954,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'de30f0194a27b30af1bc7d1e3c537253448f5f51b2c8a854b9ffeaee173388a3',
						confirmations: 80
					},
					{
						id: 31323,
						poolTypeID: 3,
						createDate: '2025-10-19T00:42:28.31',
						transactionDate: '2025-10-18T21:00:51',
						coinCode: 'DOGE',
						coinAmount: 88589.33862729,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '6eb94b0b491a4f2e102ecf57068a3b90d3d761d74cfd431bd0b52e4e5445449f',
						confirmations: 21
					},
					{
						id: 31322,
						poolTypeID: 3,
						createDate: '2025-10-19T00:42:28.237',
						transactionDate: '2025-10-18T21:00:43',
						coinCode: 'LTC',
						coinAmount: 25.00404703,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '9a651dd08c8dd0ed0b104bc45da4d978d39690f856bd01c66f39c3510ef18e5b',
						confirmations: 7
					},
					{
						id: 31299,
						poolTypeID: 3,
						createDate: '2025-10-18T23:04:43.023',
						transactionDate: '2025-10-18T21:01:06',
						coinCode: 'BEL',
						coinAmount: 22.55365042,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'bd702edf013b8b7e6aa3a24827872c3a72bd1eb9d03839d6384c5a4964f2e0c3',
						confirmations: 29
					},
					{
						id: 31277,
						poolTypeID: 3,
						createDate: '2025-10-18T04:22:06.023',
						transactionDate: '2025-10-17T21:01:19',
						coinCode: 'LKY',
						coinAmount: 17.10850427,
						fromWallet: 'LCwXn86zuJLfVcG7JvHQZPxYFq7cahME6X,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'cb3a17ba8239ba0d152a59b077128367ab4b1c6af6fc0621971658816c34f97e',
						confirmations: 55
					},
					{
						id: 31276,
						poolTypeID: 3,
						createDate: '2025-10-18T04:22:05.78',
						transactionDate: '2025-10-17T21:00:57',
						coinCode: 'JKC',
						coinAmount: 95.98038865,
						fromWallet: '7jCvuLtsws7nT3xdQmpJqoj83GS2sCuVe5,7Td4cKhYUkNi6iKobqV62veBEjd12DNLZj,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '40025207815b7cf14ad08ebbe96804ee8a505d362f48ad7ae28d5169dcff6a8b',
						confirmations: 57
					},
					{
						id: 31275,
						poolTypeID: 3,
						createDate: '2025-10-18T04:22:05.66',
						transactionDate: '2025-10-17T21:00:55',
						coinCode: 'PEP',
						coinAmount: 97228.13371176,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '85eea84b0c0bea97c60c3c218cbedcb0f1e010a51c55e4cef38963bcfcc8eb8d',
						confirmations: 59
					},
					{
						id: 31247,
						poolTypeID: 3,
						createDate: '2025-10-18T00:50:32.817',
						transactionDate: '2025-10-17T21:01:02',
						coinCode: 'DOGE',
						coinAmount: 91806.24154824,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '24be6255079b29c02d261396852e3810d690e291ece3b1f326592313befb10cb',
						confirmations: 31
					},
					{
						id: 31246,
						poolTypeID: 3,
						createDate: '2025-10-18T00:50:32.8',
						transactionDate: '2025-10-17T21:00:54',
						coinCode: 'LTC',
						coinAmount: 24.99489288,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '7acda4dee037a76e1ca2c6232c6f60340c85ca9a7f6ad97ef01023afa74f1f1d',
						confirmations: 15
					},
					{
						id: 31234,
						poolTypeID: 3,
						createDate: '2025-10-17T23:45:35.813',
						transactionDate: '2025-10-17T21:01:17',
						coinCode: 'BEL',
						coinAmount: 24.34502566,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'e35a85810fcc11928957e45e393fdec943d3779847ea158ccfc6f83e0aebd08e',
						confirmations: 30
					},
					{
						id: 31202,
						poolTypeID: 3,
						createDate: '2025-10-17T04:14:04.023',
						transactionDate: '2025-10-16T21:01:30',
						coinCode: 'LKY',
						coinAmount: 17.01466244,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '46b67c24c96b09ed53474d1254f21453d8dca217a4ceff488c335618688f7ed7',
						confirmations: 111
					},
					{
						id: 31201,
						poolTypeID: 3,
						createDate: '2025-10-17T04:14:04.007',
						transactionDate: '2025-10-16T21:01:09',
						coinCode: 'JKC',
						coinAmount: 95.72243285,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '1dc70b5e69248326ed83bea4bba7669f2d2b4b4bcdde45d231343a1f39215b63',
						confirmations: 113
					},
					{
						id: 31200,
						poolTypeID: 3,
						createDate: '2025-10-17T04:14:03.973',
						transactionDate: '2025-10-16T21:01:06',
						coinCode: 'PEP',
						coinAmount: 100412.83206762,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '0a292afe1bff67d71b8804c8c6cd6cfc992f020258d498dc2a6383c4c8d763f4',
						confirmations: 112
					},
					{
						id: 31179,
						poolTypeID: 3,
						createDate: '2025-10-16T23:53:20.343',
						transactionDate: '2025-10-16T21:01:05',
						coinCode: 'LTC',
						coinAmount: 24.92771689,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '8b31d785ce8115b7b47746964979d21882364b3b1e01d0a8827583a373884f16',
						confirmations: 11
					},
					{
						id: 31156,
						poolTypeID: 3,
						createDate: '2025-10-16T23:20:49.717',
						transactionDate: '2025-10-16T21:01:27',
						coinCode: 'BEL',
						coinAmount: 24.70336743,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'a58005d03766c9c84053a664b23618df601693d0beea02b558501976fce6c4ce',
						confirmations: 22
					},
					{
						id: 31155,
						poolTypeID: 3,
						createDate: '2025-10-16T23:20:49.7',
						transactionDate: '2025-10-16T21:01:14',
						coinCode: 'DOGE',
						coinAmount: 90711.96176271,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '4e305683ece8d7c1a6fdf3773c1de73df58fffae02bc1a2b262dce6d62f1f74c',
						confirmations: 21
					},
					{
						id: 31147,
						poolTypeID: 1,
						createDate: '2025-10-16T23:04:47.827',
						transactionDate: '2025-10-16T22:29:03',
						coinCode: 'DOGE',
						coinAmount: 1.21325459,
						fromWallet: 'DFLwLo64zwmY68KwZjpYaVF5av3gYUjSRj',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '88aba44478714167e2086b0c6d5d2f1a6913695de4ac5c4fe12e62fc1429302a',
						confirmations: 8
					},
					{
						id: 31126,
						poolTypeID: 3,
						createDate: '2025-10-16T04:22:31.68',
						transactionDate: '2025-10-15T21:00:42',
						coinCode: 'LKY',
						coinAmount: 21.8515063,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'e39963aa986716753e89aeb70e778f795f81a1ae805c84fab6f1fcc97a6e45f9',
						confirmations: 130
					},
					{
						id: 31125,
						poolTypeID: 3,
						createDate: '2025-10-16T04:22:31.66',
						transactionDate: '2025-10-15T21:00:20',
						coinCode: 'JKC',
						coinAmount: 95.42142493,
						fromWallet: '7UAaBZbMreRn8YwPDBnoDKtca9mv2muFQ5,7mCevf3jWpb8HQnnxcCck9axAY2nm2eWX2,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'd070f4f237809849e0017b35fb5abdb6100ce22dd1992dc62f7935bc79c0f7d7',
						confirmations: 132
					},
					{
						id: 31124,
						poolTypeID: 3,
						createDate: '2025-10-16T04:22:31.637',
						transactionDate: '2025-10-15T21:00:17',
						coinCode: 'PEP',
						coinAmount: 114100.1688653,
						fromWallet: 'PbyijKJNbwom3eCy8atB6RfK7CXahSwgfT,PenGvHjmJHs1RHP8mUteDRdZzUdFCdpgM6,PawpqGTJEd1byuU8DmxqeQSEHFD25m',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'd3e30dcb729cd6b29c994ee9f7cba710468deb20c47fff8c93047be5730cdfcb',
						confirmations: 138
					},
					{
						id: 31094,
						poolTypeID: 3,
						createDate: '2025-10-16T00:34:14.937',
						transactionDate: '2025-10-15T21:00:26',
						coinCode: 'DOGE',
						coinAmount: 105212.06072194,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '90480c9fedec55fcfa60a1b1c6593dc451c7babcfed0e6833a9bd119713fa3fe',
						confirmations: 28
					},
					{
						id: 31093,
						poolTypeID: 3,
						createDate: '2025-10-16T00:34:14.903',
						transactionDate: '2025-10-15T21:00:16',
						coinCode: 'LTC',
						coinAmount: 24.84932941,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '136052b0a6f142bc692e34c18bdd0ebb497f8a2996cbcff65db7cb88397c8781',
						confirmations: 15
					},
					{
						id: 31069,
						poolTypeID: 3,
						createDate: '2025-10-15T22:56:47.677',
						transactionDate: '2025-10-15T21:00:40',
						coinCode: 'BEL',
						coinAmount: 24.84932941,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '88256ab64df6f2ce8eceec93869500daae3996c4e8dfbdf29cac72623e681ccf',
						confirmations: 16
					},
					{
						id: 31041,
						poolTypeID: 3,
						createDate: '2025-10-15T04:18:51.933',
						transactionDate: '2025-10-14T21:00:54',
						coinCode: 'LKY',
						coinAmount: 15.72526497,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '77b4583274dc28db223d4d9e70fbd7513ca0b3d2510ffa4877b6f4efd714542b',
						confirmations: 151
					},
					{
						id: 31040,
						poolTypeID: 3,
						createDate: '2025-10-15T04:18:51.913',
						transactionDate: '2025-10-14T21:00:33',
						coinCode: 'JKC',
						coinAmount: 73.59718397,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '80bcf4d50d0957006b3008cc4ece9acde90d081d3a0044629999b4e98b9fcfc2',
						confirmations: 120
					},
					{
						id: 31039,
						poolTypeID: 3,
						createDate: '2025-10-15T04:18:51.897',
						transactionDate: '2025-10-14T21:00:31',
						coinCode: 'PEP',
						coinAmount: 95725.40396019,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '14203e765d686103780b87a7adf59f8d4ad3f8e9d2e52cecfff688ba3d87fbea',
						confirmations: 126
					},
					{
						id: 31023,
						poolTypeID: 3,
						createDate: '2025-10-15T01:03:00.45',
						transactionDate: '2025-10-14T21:00:29',
						coinCode: 'LTC',
						coinAmount: 25.55457777,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '17d7a3914f9a4e3dc362a9a9f34ed4c6bc33f2a07f5f8b828a745d8f0dc28345',
						confirmations: 11
					},
					{
						id: 31011,
						poolTypeID: 3,
						createDate: '2025-10-15T00:46:43.38',
						transactionDate: '2025-10-14T21:00:36',
						coinCode: 'DOGE',
						coinAmount: 85837.82672943,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '7807cd1ca132f61273bcdb874472bf5c98ee4948093b0d4d6501a89939128988',
						confirmations: 19
					},
					{
						id: 31005,
						poolTypeID: 3,
						createDate: '2025-10-14T23:41:51.29',
						transactionDate: '2025-10-14T21:00:51',
						coinCode: 'BEL',
						coinAmount: 22.99911999,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '05940af3657a1079754a07387f49799c19a841aac608434449448ed54a91b5b3',
						confirmations: 21
					},
					{
						id: 30976,
						poolTypeID: 3,
						createDate: '2025-10-14T04:20:28.13',
						transactionDate: '2025-10-13T21:01:05',
						coinCode: 'LKY',
						coinAmount: 19.67782208,
						fromWallet: 'LDyxywofCgyrwTT9d8ke6AsT5KFPDKpt5Y,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ,L5kdZgGnd6roorPUdjYWePkcBCDKSd',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '1ac2c0a811245ef56ba0e5d731ea1979c4fd2dd40af9c36d7cfd218b554d4c95',
						confirmations: 124
					},
					{
						id: 30975,
						poolTypeID: 3,
						createDate: '2025-10-14T04:20:28.08',
						transactionDate: '2025-10-13T21:00:44',
						coinCode: 'JKC',
						coinAmount: 98.63569966,
						fromWallet: '7oPiBLDPyfefTmYs59CDQTi1WnNFyxVDyd,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'e050b27f40bde3902f64d4a213660db9b3306d92281eb6b6bd1e9ce9b00cb4ad',
						confirmations: 112
					},
					{
						id: 30974,
						poolTypeID: 3,
						createDate: '2025-10-14T04:20:28.033',
						transactionDate: '2025-10-13T21:00:37',
						coinCode: 'PEP',
						coinAmount: 96810.93921707,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '735e25b004eb379b863b06f207ae4e6474713501d37e18cc083a06d4c9d48953',
						confirmations: 120
					},
					{
						id: 30950,
						poolTypeID: 3,
						createDate: '2025-10-14T00:32:49.73',
						transactionDate: '2025-10-13T21:00:48',
						coinCode: 'DOGE',
						coinAmount: 86845.65118572,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'fa435c2e73fc3ecd56bc84362223825cd46b533aefaf149ce4a2a9dac3f96c59',
						confirmations: 31
					},
					{
						id: 30949,
						poolTypeID: 3,
						createDate: '2025-10-14T00:32:49.693',
						transactionDate: '2025-10-13T21:00:35',
						coinCode: 'LTC',
						coinAmount: 25.68638012,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '63c7cdef6018e6d9fabf8f64e91aa2a4f9f5d0d0d634232c18c071e2295e40e0',
						confirmations: 12
					},
					{
						id: 30936,
						poolTypeID: 3,
						createDate: '2025-10-13T23:27:47.03',
						transactionDate: '2025-10-13T21:01:02',
						coinCode: 'BEL',
						coinAmount: 22.6040145,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '69078bb5aad427ab6ca3023aaf419b4700602f2dd3c897d28e790310d74be9f3',
						confirmations: 25
					},
					{
						id: 30925,
						poolTypeID: 1,
						createDate: '2025-10-13T22:55:16.483',
						transactionDate: '2025-10-13T22:29:02',
						coinCode: 'DOGE',
						coinAmount: 1.12025787,
						fromWallet: 'D6PA11BmaQK8Qc7eFco6EZ5tMqQ6gLCtYZ',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '89451a5f08255651bb028cec5f5e92a1f0e7f7db9545abb32f045804a1a45ef1',
						confirmations: 18
					},
					{
						id: 30904,
						poolTypeID: 3,
						createDate: '2025-10-13T04:18:54.283',
						transactionDate: '2025-10-12T21:01:12',
						coinCode: 'LKY',
						coinAmount: 9.81678596,
						fromWallet: 'L81cqR26FwbUqGHJFcerUW3D5Qx8Sbca2x,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'eafaeacd55bc90a73442124681a2e69c04371e68bf077239fbb3648c95e0a919',
						confirmations: 22
					},
					{
						id: 30903,
						poolTypeID: 3,
						createDate: '2025-10-13T04:18:54.25',
						transactionDate: '2025-10-12T21:00:50',
						coinCode: 'JKC',
						coinAmount: 98.66116546,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '5b7c0c3287bc684c3aeab62b429312a0dcf9a52bbe3d0d300863a0f6f9fd23ba',
						confirmations: 23
					},
					{
						id: 30902,
						poolTypeID: 3,
						createDate: '2025-10-13T04:18:54.21',
						transactionDate: '2025-10-12T21:00:48',
						coinCode: 'PEP',
						coinAmount: 99894.43003392,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '037ff992ea57180db7125e98c4bf6aac438df74124507f3c134808a24a5ad732',
						confirmations: 23
					},
					{
						id: 30876,
						poolTypeID: 3,
						createDate: '2025-10-13T00:30:45.667',
						transactionDate: '2025-10-12T21:00:54',
						coinCode: 'DOGE',
						coinAmount: 90054.0064992,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '29382465a7eeacd918baf3d6aacd00295754ec4842cd1dca2bdcef8358fd8390',
						confirmations: 20
					},
					{
						id: 30875,
						poolTypeID: 3,
						createDate: '2025-10-13T00:30:45.64',
						transactionDate: '2025-10-12T21:00:47',
						coinCode: 'LTC',
						coinAmount: 25.69301184,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'fd3f319328f7301a2c6f039435a2c999c86ce6d0739314299642c6683fbbbdc5',
						confirmations: 9
					},
					{
						id: 30856,
						poolTypeID: 3,
						createDate: '2025-10-12T23:25:39.167',
						transactionDate: '2025-10-12T21:01:10',
						coinCode: 'BEL',
						coinAmount: 23.14940366,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'ba5489f7d4af76ba3c58ace72242e031b512fe061aff687e6b5cc12cf1b38c35',
						confirmations: 25
					},
					{
						id: 30816,
						poolTypeID: 3,
						createDate: '2025-10-12T00:23:26.313',
						transactionDate: '2025-10-11T21:01:24',
						coinCode: 'LKY',
						coinAmount: 10.07012094,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'e5d0ad3972e507d6b1e133c259bb5c93a002c18e6dcb6af2438ac1f762a15ecb',
						confirmations: 116
					},
					{
						id: 30815,
						poolTypeID: 3,
						createDate: '2025-10-12T00:23:26.293',
						transactionDate: '2025-10-11T21:01:04',
						coinCode: 'JKC',
						coinAmount: 101.20724563,
						fromWallet: '7VLKs5iShNH8R6VkNNHpQZy6JZbDjRoobz,7hi6fNcxdufj6UUj69AdCqkaR7DxzSGDvN,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'c5d20e0de379af8c1f0ad9f3087fb6f100e02c8852d95535fcbc2d215153be66',
						confirmations: 109
					},
					{
						id: 30814,
						poolTypeID: 3,
						createDate: '2025-10-12T00:23:26.267',
						transactionDate: '2025-10-11T21:01:01',
						coinCode: 'PEP',
						coinAmount: 97386.67210939,
						fromWallet: 'PvPtzbcJz1cXzroESPpcfeHA3x2BXXnseD,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '9e5fc2490c4e4dee20d136fc9b2c1d51ed5df2ea441fac7d77b34695144eacce',
						confirmations: 96
					},
					{
						id: 30813,
						poolTypeID: 3,
						createDate: '2025-10-12T00:23:26.247',
						transactionDate: '2025-10-11T21:00:59',
						coinCode: 'LTC',
						coinAmount: 26.35605355,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '24c973223f0702c4bf9635092bad88287b217f31fd28fec76733fb8a23a056ed',
						confirmations: 15
					},
					{
						id: 30803,
						poolTypeID: 3,
						createDate: '2025-10-12T00:07:21.89',
						transactionDate: '2025-10-11T21:01:09',
						coinCode: 'DOGE',
						coinAmount: 89452.4457487,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'ab69024989202730b25f97ec4d15b14f560a4a36bc35009c4d04f1638065a4a4',
						confirmations: 22
					},
					{
						id: 30786,
						poolTypeID: 3,
						createDate: '2025-10-11T23:02:21.347',
						transactionDate: '2025-10-11T21:01:24',
						coinCode: 'BEL',
						coinAmount: 24.27392531,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '1efbcd12e02f52f99a7d68d3417a115c37057e2ff8e24ee6aa6477a3a4568cc0',
						confirmations: 18
					},
					{
						id: 30768,
						poolTypeID: 3,
						createDate: '2025-10-11T02:10:46.96',
						transactionDate: '2025-10-10T21:00:38',
						coinCode: 'LKY',
						coinAmount: 15.50700084,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '40846355b2afcd77e097a33d7bb24f93becc23fa2ff38d9d82eabe5e0551e7f8',
						confirmations: 31
					},
					{
						id: 30751,
						poolTypeID: 3,
						createDate: '2025-10-11T01:05:56.99',
						transactionDate: '2025-10-10T21:00:20',
						coinCode: 'DOGE',
						coinAmount: 90921.30753753,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'ac382c95545398625e285bcc4e18b31346aac10e743d2fdb4dab051432b3cf4d',
						confirmations: 24
					},
					{
						id: 30750,
						poolTypeID: 3,
						createDate: '2025-10-11T01:05:56.973',
						transactionDate: '2025-10-10T21:00:12',
						coinCode: 'LTC',
						coinAmount: 26.65532323,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'e9b9fc311e2cbbee96d3b5f630e1703e2536b32e9818bf6e2be3838c5de3e0a2',
						confirmations: 8
					},
					{
						id: 30729,
						poolTypeID: 3,
						createDate: '2025-10-11T00:17:05.83',
						transactionDate: '2025-10-10T21:00:15',
						coinCode: 'JKC',
						coinAmount: 102.3564412,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'be41dc79bfafa1a504f590e255aff3209b5a4751fcb621e46e9eef5c566ddaa1',
						confirmations: 36
					},
					{
						id: 30728,
						poolTypeID: 3,
						createDate: '2025-10-11T00:17:05.81',
						transactionDate: '2025-10-10T21:00:13',
						coinCode: 'PEP',
						coinAmount: 100514.02526154,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '18448f79f10d241762808d50bb2b2fec6a72e7bb9d09666b77ea5b9055a4f39f',
						confirmations: 42
					},
					{
						id: 30716,
						poolTypeID: 3,
						createDate: '2025-10-11T00:00:41.46',
						transactionDate: '2025-10-10T21:00:35',
						coinCode: 'BEL',
						coinAmount: 24.25634413,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'b1c7bca26383ac2e6c81dd00dadf81e6efea4df42e4bfe3b7c2f91c9f7cd0739',
						confirmations: 15
					},
					{
						id: 30677,
						poolTypeID: 3,
						createDate: '2025-10-10T04:14:15.693',
						transactionDate: '2025-10-09T21:00:50',
						coinCode: 'LKY',
						coinAmount: 15.07297191,
						fromWallet: 'LCegeukeUGvsHw9VKeecFxgKoTKDWDnrvy,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '3a80c230370ddfbd3589be4c133c96a8dcaa4cb90390127aa89a5d84e08fa55d',
						confirmations: 115
					},
					{
						id: 30676,
						poolTypeID: 3,
						createDate: '2025-10-10T04:14:15.663',
						transactionDate: '2025-10-09T21:00:28',
						coinCode: 'JKC',
						coinAmount: 102.01673041,
						fromWallet: '7UhPTeJPoD6T1sQsxjs1bMvEmXnvC2Q22z,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '7742998b404ea455aab91dd88ccdad98b9a1bf6e38e6e89e0046ab90189c2704',
						confirmations: 133
					},
					{
						id: 30675,
						poolTypeID: 3,
						createDate: '2025-10-10T04:14:15.637',
						transactionDate: '2025-10-09T21:00:24',
						coinCode: 'PEP',
						coinAmount: 97834.04447201,
						fromWallet: 'PpbdcojewadrGvKv5N5CDzHbiueWUFgwc4,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: 'ad8be592a5e1297b77e12a6e71e9a86f8f2507b44f7ce73cefa21198e9c7c543',
						confirmations: 111
					},
					{
						id: 30657,
						poolTypeID: 3,
						createDate: '2025-10-10T00:26:20.22',
						transactionDate: '2025-10-09T21:00:23',
						coinCode: 'LTC',
						coinAmount: 26.56685688,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'd70c248cab30194efab17f390428d984978f6091c7eab5c3d6a3501d700647d5',
						confirmations: 7
					},
					{
						id: 30648,
						poolTypeID: 3,
						createDate: '2025-10-10T00:10:22.953',
						transactionDate: '2025-10-09T21:00:31',
						coinCode: 'DOGE',
						coinAmount: 90566.41510392,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: 'f302495c65ac7d8d2ed5c0a589bb79193a32032cbe89f654bef0d965eccc1802',
						confirmations: 15
					},
					{
						id: 30636,
						poolTypeID: 3,
						createDate: '2025-10-09T23:05:15.49',
						transactionDate: '2025-10-09T21:00:46',
						coinCode: 'BEL',
						coinAmount: 23.16629919,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '278865e1ff27be1e933c49175c8624f9cc648270fee350a52c717bed215ccb1c',
						confirmations: 13
					},
					{
						id: 30616,
						poolTypeID: 3,
						createDate: '2025-10-09T04:22:02.993',
						transactionDate: '2025-10-08T21:01:00',
						coinCode: 'LKY',
						coinAmount: 15.98727263,
						fromWallet: 'LEBppvGa4Z6XAGMeFoTcJjxMpM9DiKH2m4,Kyj3euK9aPjkePzTDxwvLAMEKas9VVDz5y,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrF',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'd836e38743b94981ee377f6832f68427698659acfb4b69950ca5be0e024d6995',
						confirmations: 114
					},
					{
						id: 30615,
						poolTypeID: 3,
						createDate: '2025-10-09T04:22:02.96',
						transactionDate: '2025-10-08T21:00:38',
						coinCode: 'JKC',
						coinAmount: 101.18526984,
						fromWallet: '7or1r5iVQiChSeY7byaUJS67TA1X1ws3SS,7k2GytGZGdBgPKK7YZ8Uc6DECE3GtqTVB2,7iXtyVhEW73CZy4RDYpPqRE826mnJZ',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '1d3eea6fc28648c6d5f124132ea89cf725570d46f80aefd0c9dec906e8cc29b5',
						confirmations: 149
					},
					{
						id: 30614,
						poolTypeID: 3,
						createDate: '2025-10-09T04:22:02.933',
						transactionDate: '2025-10-08T21:00:36',
						coinCode: 'PEP',
						coinAmount: 108065.86819937,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '1e7a3ca7b13b843c8c2c17be860b69f9e759b995684ed8fff876dff2872dd7ab',
						confirmations: 122
					},
					{
						id: 30585,
						poolTypeID: 3,
						createDate: '2025-10-09T00:34:28.6',
						transactionDate: '2025-10-08T21:00:42',
						coinCode: 'DOGE',
						coinAmount: 98813.7400875,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '7e3622dc1235a5487db118836ef430011a45107bcfa9b487c75120e5769b3536',
						confirmations: 15
					},
					{
						id: 30584,
						poolTypeID: 3,
						createDate: '2025-10-09T00:34:28.563',
						transactionDate: '2025-10-08T21:00:35',
						coinCode: 'LTC',
						coinAmount: 26.35033069,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '1b3cfadc8b4c8e197fc714d7b7810f637fa275100dd795d09dac83f692b11e0a',
						confirmations: 7
					},
					{
						id: 30572,
						poolTypeID: 3,
						createDate: '2025-10-08T23:29:17.73',
						transactionDate: '2025-10-08T21:00:57',
						coinCode: 'BEL',
						coinAmount: 23.5308453,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'b789bf9ee39597e88544962a74c67cb327ee394e564aa487f51d335a1a9b8c1e',
						confirmations: 20
					},
					{
						id: 30562,
						poolTypeID: 1,
						createDate: '2025-10-08T22:56:52.323',
						transactionDate: '2025-10-08T22:28:48',
						coinCode: 'DOGE',
						coinAmount: 1.058228,
						fromWallet: 'D6s58JtX5LdQh7iaBHEmswdK7XKEXxMzhX',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '34249e686d01c40dd76cba54c639bfabcf3e9513315b3e6f21075b0085b0567c',
						confirmations: 19
					},
					{
						id: 30526,
						poolTypeID: 3,
						createDate: '2025-10-08T00:11:39.47',
						transactionDate: '2025-10-07T21:01:13',
						coinCode: 'LKY',
						coinAmount: 16.55684482,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: 'a4d5b22b90ca53fb9123b984f321677fa03dde34dc4d2cf01bc890a8664772c7',
						confirmations: 79
					},
					{
						id: 30525,
						poolTypeID: 3,
						createDate: '2025-10-08T00:11:39.45',
						transactionDate: '2025-10-07T21:00:58',
						coinCode: 'DOGE',
						coinAmount: 98163.21828475,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '91676d5af9b996db4b3c9ed65ceadd087b49c387494dd67302d51c99ea68fe19',
						confirmations: 26
					},
					{
						id: 30524,
						poolTypeID: 3,
						createDate: '2025-10-08T00:11:39.43',
						transactionDate: '2025-10-07T21:00:53',
						coinCode: 'JKC',
						coinAmount: 129.5527764,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '5ee45e3ed9eefeab07873691c57ef961b2a83026b64993170f226b2dc7b91999',
						confirmations: 86
					},
					{
						id: 30523,
						poolTypeID: 3,
						createDate: '2025-10-08T00:11:39.403',
						transactionDate: '2025-10-07T21:00:50',
						coinCode: 'PEP',
						coinAmount: 104471.35888896,
						fromWallet: 'PinPt275NMdw3iiqVMPYYtVCEDeV1qUmzA,Pq4Tzpm7DLtP1vra3u3TmDNK9aWRoPmAez,PgBLqcaKTdxm9kGZwQHG5BW6kB8wJS',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '258e8f709b160562448eac89946bf3a7a70b584f3b95a4f9fd819bc8ebbf9481',
						confirmations: 68
					},
					{
						id: 30522,
						poolTypeID: 3,
						createDate: '2025-10-08T00:11:39.387',
						transactionDate: '2025-10-07T21:00:49',
						coinCode: 'LTC',
						coinAmount: 26.99016175,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'ad4704711cf4bc7061fab859f3bca2d5eb3c87dfe1b3e766a7d6ab3e32a25fb9',
						confirmations: 13
					},
					{
						id: 30500,
						poolTypeID: 3,
						createDate: '2025-10-07T23:06:31.537',
						transactionDate: '2025-10-07T21:01:12',
						coinCode: 'BEL',
						coinAmount: 24.18318492,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '517c9da575a5cd6d491ff6c171c629e41c99b6749480097048e7e59944655340',
						confirmations: 36
					},
					{
						id: 30433,
						poolTypeID: 3,
						createDate: '2025-10-07T00:17:11.63',
						transactionDate: '2025-10-06T21:01:26',
						coinCode: 'LKY',
						coinAmount: 15.32041137,
						fromWallet: 'L65vc8FVwWQU7hn6NXXacvE7N8jAV4Grpw,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '5bc30a1b797cbe81bbaae46632c9594297a9ff77cd9fb30b956c5d7bc632100d',
						confirmations: 90
					},
					{
						id: 30432,
						poolTypeID: 3,
						createDate: '2025-10-07T00:17:11.61',
						transactionDate: '2025-10-06T21:01:09',
						coinCode: 'DOGE',
						coinAmount: 92528.30511905,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '3144f2480858c916341b49cf560d48b1e31e7a7468a9b45b1c522423abb0efb5',
						confirmations: 32
					},
					{
						id: 30431,
						poolTypeID: 3,
						createDate: '2025-10-07T00:17:11.583',
						transactionDate: '2025-10-06T21:01:05',
						coinCode: 'JKC',
						coinAmount: 78.03265556,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '34e7156c349113b12df1f8c37acbc78c243ed14a697cbf4fe51c9f2baea081b2',
						confirmations: 91
					},
					{
						id: 30430,
						poolTypeID: 3,
						createDate: '2025-10-07T00:17:11.557',
						transactionDate: '2025-10-06T21:01:03',
						coinCode: 'PEP',
						coinAmount: 97228.68882975,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '59e755e87f6dcb5108d1b889cc877f1b42ba2779a0709788574e56526cd35d49',
						confirmations: 98
					},
					{
						id: 30429,
						poolTypeID: 3,
						createDate: '2025-10-07T00:17:11.537',
						transactionDate: '2025-10-06T21:01:01',
						coinCode: 'LTC',
						coinAmount: 27.09467207,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'cf5432ae99de1af013aa02e55637fd9cc058d8fbf5f6d64ab898e87f097ec38d',
						confirmations: 10
					},
					{
						id: 30423,
						poolTypeID: 3,
						createDate: '2025-10-07T00:01:07.46',
						transactionDate: '2025-10-06T21:01:25',
						coinCode: 'BEL',
						coinAmount: 21.62154831,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'f545ec79dd814d8c2d20ee78585ac4437aa75f2b6e6843af4e34049b6379e8d7',
						confirmations: 24
					},
					{
						id: 30398,
						poolTypeID: 3,
						createDate: '2025-10-06T01:08:17.053',
						transactionDate: '2025-10-05T21:00:13',
						coinCode: 'LTC',
						coinAmount: 27.08081564,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: '8a19c3798477186c9b18ab5539d5a1e29525445ff90d5ba77ff47dc8f0d54210',
						confirmations: 18
					},
					{
						id: 30386,
						poolTypeID: 3,
						createDate: '2025-10-06T00:52:00.72',
						transactionDate: '2025-10-05T21:00:24',
						coinCode: 'DOGE',
						coinAmount: 94024.59190208,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '7cd39600cb451c741c82222b5ad01d15e438ade13a6cca027836479ee03d554b',
						confirmations: 23
					},
					{
						id: 30360,
						poolTypeID: 3,
						createDate: '2025-10-06T00:16:54.213',
						transactionDate: '2025-10-05T21:00:40',
						coinCode: 'LKY',
						coinAmount: 15.44256431,
						fromWallet: 'L5UftiqfpYyN1xqCUcEKSRrEk5NPUz8oMp,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '2ef9c5b71c0eb8eb741cd89aa9be148427af066942d85f9d44971c70985f2657',
						confirmations: 107
					},
					{
						id: 30359,
						poolTypeID: 3,
						createDate: '2025-10-06T00:16:54.02',
						transactionDate: '2025-10-05T21:00:16',
						coinCode: 'JKC',
						coinAmount: 103.99033205,
						fromWallet: '7V3TzwYMkQC2Fs8embyoYuq8FU4v76nB3T,7pGTvAu2mm6Q5WGHMGMvmWbeuwJgemuj6E,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '49ad103f89121d85e7f1359effc40a8e8cd74a8f9926b058ddc376576e38dfe9',
						confirmations: 125
					},
					{
						id: 30358,
						poolTypeID: 3,
						createDate: '2025-10-06T00:16:53.56',
						transactionDate: '2025-10-05T21:00:15',
						coinCode: 'PEP',
						coinAmount: 102482.47224276,
						fromWallet: 'PriiQhXSon58QpMivxh4H3tRFd9U7Q8QvG,PhXmHmD24Q8mud5Sd1Abw8pDn2vLQ2eim4,Pv7sZffBnq1TEnXP9d8cfxw8deDFje',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '29cbcb0c542638dd0bad795f3ad4ed7bb622578888309ee1fd5e718f52504ff8',
						confirmations: 109
					},
					{
						id: 30344,
						poolTypeID: 3,
						createDate: '2025-10-05T23:42:39.747',
						transactionDate: '2025-10-05T21:00:36',
						coinCode: 'BEL',
						coinAmount: 22.09794556,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: '6089c357b93844742b1f67a16a1defaddebd1f17eefa4b90fabbf1abccb2a7d0',
						confirmations: 20
					},
					{
						id: 30328,
						poolTypeID: 3,
						createDate: '2025-10-05T00:56:23.857',
						transactionDate: '2025-10-04T21:00:24',
						coinCode: 'LTC',
						coinAmount: 26.53412253,
						fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
						toWallet: 'LUBTkJ2zq2MZj9NF3kqsH7rGRZNgKWzaoS',
						txID: 'cdbd342a59fe9483af6c3ab6fc5a1d423d8e2c3d4b9f5c29ef689beff3f0b598',
						confirmations: 11
					},
					{
						id: 30277,
						poolTypeID: 3,
						createDate: '2025-10-05T00:23:48.403',
						transactionDate: '2025-10-04T21:00:50',
						coinCode: 'LKY',
						coinAmount: 14.3666353,
						fromWallet: 'LHucNifd6jycnSnfmvZpXYDXtX4j4g97wS,LCc3uFXPaAR4xYcfxcY3K3mHetfyV9T141,L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrF',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '7fc77990fb0df60cf500197195eaf39874b198c5f4a2ee65870484a0e54e0290',
						confirmations: 54
					},
					{
						id: 30276,
						poolTypeID: 3,
						createDate: '2025-10-05T00:23:48.383',
						transactionDate: '2025-10-04T21:00:47',
						coinCode: 'BEL',
						coinAmount: 20.32513785,
						fromWallet: 'BMNP8wVqwDk2SWVBAbM8jQJcag5bwxpPdK',
						toWallet: 'B6wTeUtPtJADh7V9pHRbuyBeNHCs9gpfCV',
						txID: 'ec5722a6a6d1cda9489672eb44cf41d7fd8064971d2acd784e712d7e6af3249c',
						confirmations: 17
					},
					{
						id: 30275,
						poolTypeID: 3,
						createDate: '2025-10-05T00:23:48.367',
						transactionDate: '2025-10-04T21:00:31',
						coinCode: 'DOGE',
						coinAmount: 87403.39961382,
						fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
						toWallet: 'DKNKDD2Wtx3VYMkUXo3ZQZjMSnVNoo4LK6',
						txID: '49e181d7859f5ecdeac560a3e2c2eeb73826b5b73e7ce1886e772f2e92bbde66',
						confirmations: 15
					},
					{
						id: 30274,
						poolTypeID: 3,
						createDate: '2025-10-05T00:23:48.347',
						transactionDate: '2025-10-04T21:00:27',
						coinCode: 'JKC',
						coinAmount: 101.89103051,
						fromWallet: '7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: 'e541811d33814dd3256ab4277a4f2fb1b8d38b666a854394b44599e8a93f77d4',
						confirmations: 56
					},
					{
						id: 30273,
						poolTypeID: 3,
						createDate: '2025-10-05T00:23:48.327',
						transactionDate: '2025-10-04T21:00:25',
						coinCode: 'PEP',
						coinAmount: 95191.69525882,
						fromWallet: 'PgBLqcaKTdxm9kGZwQHG5BW6kB8wJSy3AJ',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '052413498abc55be8efee19056d74484585cf0c901e4a4314a7182a978854415',
						confirmations: 55
					},
					{
						id: 30232,
						poolTypeID: 3,
						createDate: '2025-10-04T00:16:55.64',
						transactionDate: '2025-10-03T21:01:00',
						coinCode: 'LKY',
						coinAmount: 14.84636384,
						fromWallet: 'L9Q1WXLSLsgZQj8MTzYaXrSDbRKyrFqxEZ',
						toWallet: 'KyKUst5vU2neqVcryJSGz4jqe4St9Ub5g4',
						txID: '2869e8490cdc44e5fb5fdb7a4a543b6c5dabe66e276eae02e00a5f739748ccdf',
						confirmations: 87
					},
					{
						id: 30231,
						poolTypeID: 3,
						createDate: '2025-10-04T00:16:55.62',
						transactionDate: '2025-10-03T21:00:38',
						coinCode: 'JKC',
						coinAmount: 101.51359895,
						fromWallet: '7pV2MA9AmPhjmJmqUatf9tifJKPeVogNS5,7SdRjsoMw9Lvu72Ayzbehz9nHRx7b6sriV',
						toWallet: '7bE9cmfBCdoZq2mv9Rw1ueA5gHyJvRfe8Z',
						txID: '45c65231bfb7358788d1601c463b3ddbd61b048b584346f2989737ddbed348c1',
						confirmations: 100
					},
					{
						id: 30230,
						poolTypeID: 3,
						createDate: '2025-10-04T00:16:55.597',
						transactionDate: '2025-10-03T21:00:37',
						coinCode: 'PEP',
						coinAmount: 97554.56859133,
						fromWallet: 'PjkNfc24j2hRNNZyrhFW7PGPNXTBjpzXqs,PbQZrkBSXuPWEQ7Uf1u8ksjeh4gS18JbzX,PeXUr9tpktaX1PryqKHvB5DcBczprx',
						toWallet: 'PchvMbkV35bE5mKRemtJBpDqzv7RgdogF8',
						txID: '5f922bd863e0593787fa5e3f2d0632bf27fda37fef8af643983ecae1a7e0e059',
						confirmations: 92
					}
				];
			}
			_PoolStore.payouts = data;
			await storeUpdate(PoolStore, { payouts: data }, { replace: false });
			await PoolUIStoreUpdate({ loadingAssets: false }, { replace: false });
			console.log(data);
			return data;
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
	payouts: iPoolPayoutResult = {} as iPoolPayoutResult;
}
export const PoolStore = writable<PoolState>(new PoolState());

export class PoolUIState {
	view: 'workers' | 'earnings' | 'payments' = 'workers';
	loadingPackages: boolean = false;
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

	paymentsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Date', id: 'transactionDate', dataType: 'datetime', maxWidth: 180, cellClass: 'fs90', sortable: true },
		{ text: 'Coin', id: 'coinCode', maxWidth: 150, sortable: true },
		{ text: 'Amount', id: 'coinAmount', dataType: 'numberFormatted', sortable: true },
		{ text: 'From', id: 'fromWallet', clipboard: true, maxCharacters: 15, truncate: 'center', sortable: true },
		{ text: 'To', id: 'toWallet', clipboard: true, maxCharacters: 15, truncate: 'center', sortable: true },
		{ text: 'Transaction ID', id: 'txID', clipboard: true, maxCharacters: 20, truncate: 'center', sortable: true }
	];
}
