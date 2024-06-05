<script lang="ts">
	import { SvgIcon, Charts, Dropdown } from '$lib/services/elements';
	import { onMount } from 'svelte';
	import { getNFTPerformance, NFTPerformance } from '../services';
	import { device } from '$lib/services/utilities/general';

	export let coinCodes = [];

	let isMounted = false;
	let selectedCoin = coinCodes[0];
	let selectedDateRange = '3M';
	let hide = false;
	onMount(async () => {
		await prepareData();
		isMounted = true;
	});

	$: series = [];
	$: categories = [];
	const prepareData = async () => {
		await getNFTPerformance(selectedCoin, selectedDateRange);
		if (Object.keys($NFTPerformance?.coins).length > 0) {
			const coin = $NFTPerformance?.coins[selectedCoin];
			series = {
				Profit: coin.map((i) => i.profit),
				Rate: coin.map((i) => i.rate),
				Units_bar: coin.map((i) => i.units)
			};
			categories = coin.map((i) => new Date(i.dt).toLocaleDateString());
		} else {
			hide = true;
		}
	};
</script>

{#if !hide}
	<div class="bg-lightgrey p-2 b-r w100" class:pt0={!$device.desktop}>
		{#if isMounted}
			{#key series}
				<div class="d-flex flex-column p-r z3">
					<div class="p-a z2 d-flex ai-c jc-c gap-1" style="right:0;">
						{#if $NFTPerformance.generating}
							<SvgIcon icon="nopack/animated-fixed-loader" size={14} />
						{/if}
						<Dropdown size="xs" items={['1M', '3M', '6M']} className="ms-auto wfc minW12 wire ghost bg-transparent" on:select={() => prepareData()} bind:selectedValue={selectedDateRange} />
						<Dropdown size="xs" items={coinCodes} className="ms-auto wfc minW12 wire ghost bg-transparent" on:select={() => prepareData()} bind:selectedValue={selectedCoin} />
					</div>
					<Charts
						showLabel={false}
						borderColors={['rgba(100, 201, 40, 1)', 'rgba(100, 100, 255, 1)', 'rgba(250, 200, 60, 0.6)', 'rgba(250, 230, 0, 1)', 'rgba(0, 201, 40, 1)']}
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
						{categories}
						height={$device.desktop ? 230 : 140}
					/>
				</div>
			{/key}
		{:else}
			<span class="fs80 t-6 d-flex ai-c jc-c gap-1"><SvgIcon icon="nopack/animated-fixed-loader" size={12} />Loading the chart</span>
		{/if}
	</div>
{/if}
