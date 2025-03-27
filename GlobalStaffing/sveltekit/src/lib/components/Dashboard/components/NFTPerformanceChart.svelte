<script lang="ts">
	import { SvgIcon, Charts, Dropdown, Button, Modal } from '$lib/services/elements';
	import { onMount } from 'svelte';
	import { getNFTPerformance, NFTPerformance } from '../services';
	import { device, isProduction } from '$lib/services/utilities/general';
	import Storage from '$lib/services/utilities/storage';
	import { accountInformation } from '$lib/services/utilities/stores';
	import { eTestingLevel } from '$lib/services/misc/types';

	export let coinCodes: string[] = [];
	export let className = '';

	const storage = new Storage();

	let isMounted = false;
	let selectedCoin = coinCodes[0];
	let selectedDateRange = '1M';
	let hide = false;
	let fullsize = false;
	let dataExists = false;

	onMount(async () => {
		const storedCoin = storage.getCookie(`cid${$accountInformation.cid}_nftperfchart_dash`);
		if (storedCoin && coinCodes.includes(storedCoin)) {
			selectedCoin = storedCoin;
		}
		await prepareData();
		isMounted = true;
	});

	$: series = [] as any;
	$: categories = [] as any;
	const prepareData = async () => {
		try {
			const data = await getNFTPerformance(selectedCoin, selectedDateRange);
			if (!$NFTPerformance) {
				hide = true;
				return;
			}

			if ($NFTPerformance.coins && Object.keys($NFTPerformance?.coins).length) {
				const coin = $NFTPerformance?.coins[selectedCoin];
				if (!coin) {
					hide = true;
					return;
				}

				dataExists = true;
				series = {
					Profit: coin.map((i) => i.profit),
					[selectedCoin + ' Rate']: coin.map((i) => i.rate),
					Units_bar: coin.map((i) => i.units)
				};
				categories = coin.map((i) => new Date(i.dt).toLocaleDateString());
			} else {
				hide = true;
			}
			storage.setCookie(`cid${$accountInformation.cid}_nftperfchart_dash`, selectedCoin, 1204800);
		} catch (error) {
			console.error('NFT Performance Chart Error:', error);
			hide = true;
			// Only throw if we're in development
			if (!isProduction) {
				throw new Error("NFT performance chart couldn't be loaded NFTPerformanceChart.svelte");
			}
		}
	};

	$: change = 0;
	$: R = 0;
	$: Q = 0.1;
	$: A = 1.009;
	$: B = 1;
	$: C = 1;
</script>

{#if !hide}
	{#if dataExists}
		<span class="t-6 mb-2 dt w100">Mining Performance</span>
	{/if}
	<!--bg-lightgrey-->
	<div class="bg-frame-alt ss p-0 pt-1 b-r w100 {className}" class:pt0={!$device.desktop}>
		{#if isMounted}
			{#key series}
				<div class="d-flex flex-column p-r z3">
					<div class="p-a z2 d-flex ai-c jc-c gap-1" style="right:5px; top:0">
						{#if $NFTPerformance.generating}
							<SvgIcon icon="nopack/animated-fixed-loader" size={14} />
						{/if}
						<Dropdown
							size="xs"
							elementClass="fs80 t-6"
							items={['1M', '3M', '6M']}
							className="ms-auto wfc minW12 wire ghost bg-transparent"
							on:select={() => prepareData()}
							bind:selectedValue={selectedDateRange}
						/>
						<Dropdown size="xs" elementClass="fs80 t-6" items={coinCodes} className="ms-auto wfc minW12 wire ghost bg-transparent" on:select={() => prepareData()} bind:selectedValue={selectedCoin} />
						<Button icon="transfer" size="xs" kind="white" iconSize={8} tip="Fullscreen" onClick={() => (fullsize = !fullsize)} />
					</div>
					<Charts
						canvas100WidthHeight
						showLabel={false}
						borderColors={['rgba(100, 201, 40, 1)', 'rgba(100, 100, 255, 1)', 'rgba(250, 200, 60, 0.6)', 'rgba(250, 230, 0, 1)', 'rgba(0, 201, 40, 1)']}
						hoverborderColors={['rgba(100, 201, 40, 1)', 'rgba(100, 100, 255, 1)', 'rgba(250, 180, 60, 1)', 'rgba(250, 230, 0, 1)', 'rgba(0, 201, 40, 1)']}
						borderDash={[
							[0, 0],
							[5, 5],
							[0, 0]
						]}
						showLegend
						showXScale={false}
						showYScales={false}
						fillLines={false}
						{series}
						kalmanDataset={[{ R: Number(R), Q: Number(Q), A: Number(A), B: Number(B), C: Number(C) }]}
						seriesDisplayFormat={['currency', 'currency', 'number']}
						legendAlign="start"
						{categories}
						height={$device.desktop ? 200 : 170}
						onChartClick={() => (fullsize = !fullsize)}
					/>

					<!-- {#if window?.location.host.startsWith('stage.')}
						{#key change}
							Testing User:
							<Charts
								canvas100WidthHeight
								showLabel={false}
								borderColors={['rgba(100, 201, 40, 1)', 'rgba(100, 100, 255, 1)', 'rgba(250, 200, 60, 0.6)', 'rgba(250, 230, 0, 1)', 'rgba(0, 201, 40, 1)']}
								hoverborderColors={['rgba(100, 201, 40, 1)', 'rgba(100, 100, 255, 1)', 'rgba(250, 180, 60, 1)', 'rgba(250, 230, 0, 1)', 'rgba(0, 201, 40, 1)']}
								borderDash={[
									[0, 0],
									[5, 5],
									[0, 0]
								]}
								showLegend
								showXScale={false}
								showYScales={false}
								fillLines={false}
								{series}
								seriesDisplayFormat={['currency', 'currency', 'number']}
								kalmanDataset={[{ R: Number(R), Q: Number(Q), A: Number(A), B: Number(B), C: Number(C) }]}
								legendAlign="start"
								{categories}
								height={$device.desktop ? 200 : 170}
								onChartClick={() => (fullsize = !fullsize)}
							/>
						{/key}
						<div class="d-flex w100 maxW100">
							R<input class="flex-1 wa minW5" bind:value={R} on:keyup={() => (change = change += 1)} />
							Q<input class="flex-1 wa minW5" bind:value={Q} on:keyup={() => (change = change += 1)} />
							A<input class="flex-1 wa minW5" bind:value={A} on:keyup={() => (change = change += 1)} />
							B<input class="flex-1 wa minW5" bind:value={B} on:keyup={() => (change = change += 1)} />
							C<input class="flex-1 wa minW5" bind:value={C} on:keyup={() => (change = change += 1)} />
						</div>
					{/if} -->
				</div>
			{/key}
		{:else}
			<span class="fs80 t-6 d-flex ai-c jc-c gap-1 pb-3 pt-3"><SvgIcon icon="nopack/animated-fixed-loader" size={12} />Loading the chart</span>
		{/if}
	</div>
{/if}

{#if fullsize}
	<Modal title="{selectedCoin} Mining Performance" bind:open={fullsize} message kind="crystal" width={1400}>
		{#key series}
			<div class="d-flex flex-column p-r z3">
				<div class="p-a z2 d-flex ai-c jc-c gap-1" style="right:5px; top:-5px;">
					{#if $NFTPerformance.generating}
						<SvgIcon icon="nopack/animated-fixed-loader" size={14} />
					{/if}
					<Dropdown
						size="xs"
						elementClass="fs80 t-6"
						items={['1M', '3M', '6M']}
						className="ms-auto wfc minW12 wire ghost bg-transparent"
						on:select={() => prepareData()}
						bind:selectedValue={selectedDateRange}
					/>
					<Dropdown size="xs" elementClass="fs80 t-6" items={coinCodes} className="ms-auto wfc minW12 wire ghost bg-transparent" on:select={() => prepareData()} bind:selectedValue={selectedCoin} />
					<Button icon="minimize" size="xs" kind="white" iconSize={12} tip="Exit Fullscreen" onClick={() => (fullsize = !fullsize)} />
				</div>
				<Charts
					canvas100WidthHeight
					showLabel={true}
					borderColors={['rgba(100, 201, 40, 1)', 'rgba(100, 100, 255, 1)', 'rgba(250, 200, 60, 0.6)', 'rgba(250, 230, 0, 1)', 'rgba(0, 201, 40, 1)']}
					hoverborderColors={['rgba(100, 201, 40, 1)', 'rgba(100, 100, 255, 1)', 'rgba(250, 180, 60, 1)', 'rgba(250, 230, 0, 1)', 'rgba(0, 201, 40, 1)']}
					borderDash={[
						[0, 0],
						[5, 5],
						[0, 0]
					]}
					showLegend
					showXScale={true}
					showYScales={true}
					fillLines={false}
					{series}
					kalmanDataset={[{ R: Number(R), Q: Number(Q), A: Number(A), B: Number(B), C: Number(C) }]}
					seriesDisplayFormat={['currency', 'currency', 'number']}
					{categories}
					height={600}
				/>
			</div>
		{/key}
	</Modal>
{/if}
