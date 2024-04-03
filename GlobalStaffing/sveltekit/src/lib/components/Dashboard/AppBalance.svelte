<script lang="ts">
	import { BalanceView } from './services';
	import { eBalanceViewType } from '$lib/services/misc/types';
	import { onMount } from 'svelte';
	import { ToggleButton, Charts } from '$lib/services/elements';

	export let account: iAccountView1;
	const balanceView = new BalanceView();

	let isMounted = false;
	let toggleType: eBalanceViewType;

	onMount(async () => {
		toggleType = eBalanceViewType.Monthly;
		await getData(toggleType);
		isMounted = true;
	});

	let data: Balance.GetAppBalanceTimelineResult;
	const getData = async (type: eBalanceViewType) => {
		data = await balanceView.getAppBalanceTimeline(account.id, eBalanceViewType.HourlyCandles);
		return data;
	};

	const handleSeries = () => {
		let series = {
			USD: data.fiatValues,
			Coin: data.coinAmounts.map((i) => parseFloat(i.toFixed(6)))
		};
		return series;
	};
</script>

{#if isMounted}
	<div class="d-flex ai-c jc-c flex-column">
		<div class="d-flex ai-c jc-c w100 p-r mb-2">
			<ToggleButton
				items={[
					{ text: '1D', value: eBalanceViewType.Hourly },
					{ text: '7D', value: eBalanceViewType.Daily },
					{ text: '1M', value: eBalanceViewType.Monthly },
					{ text: '1Y', value: eBalanceViewType.Yearly }
				]}
				size="sm"
				nav
				bind:selectedValue={toggleType}
				on:select={(i) => getData(i.detail)}
			/>
		</div>
	</div>

	{#key data?.key}
		<div class="bg-white p-3 b-r shadow-ticket">
			<Charts categories={data.labels} series={handleSeries()} aspectRatio={4} title={'false'} showLabel showXScale={false} showYScales={false} />
		</div>
	{/key}
{/if}
