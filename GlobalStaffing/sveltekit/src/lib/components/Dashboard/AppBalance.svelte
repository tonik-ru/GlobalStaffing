<script lang="ts">
	import { eBalanceViewType, eBalanceViewCoinType } from '$lib/services/misc/types';
	import { BalanceView } from './services';
	import { onMount } from 'svelte';
	import { ToggleButton, Charts } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';

	export let account: iAccountView1;
	export let showEmpty = true;
	const balanceView = new BalanceView();

	let isMounted = false;
	let toggleType: eBalanceViewType = eBalanceViewType.Monthly;
	let coinType: eBalanceViewCoinType = eBalanceViewCoinType.USD;

	onMount(async () => {
		toggleType = eBalanceViewType.Monthly;
		await getData();
		isMounted = true;
	});

	let data: Balance.GetAppBalanceTimelineResult;
	const getData = async () => {
		data = await balanceView.getAppBalanceTimeline(account.id, eBalanceViewType.HourlyCandles);
		return data;
	};

	const handleSeries = () => {
		let series = {};
		if (coinType === eBalanceViewCoinType.USD) {
			series = data.fiatValues;
		} else {
			series = {
				Amount: data.coinAmounts.map((i) => parseFloat(i.toFixed(6))),
				Price: data.rateValues.map((i) => parseFloat(i.toFixed(6)))
			};
		}
		return series;
	};
</script>

{#if isMounted}
	<div class="d-flex ai-c jc-c flex-column">
		<div class="d-flex ai-c justify-content-between w100 p-r mb-2 {$device.desktop ? '' : 'flex-column gap-2'}">
			<span class="t-6 fs90 flex-1 {$device.desktop ? '' : ''}">Balance Analysis</span>
			<ToggleButton
				items={[
					{ text: '1D', value: eBalanceViewType.Hourly },
					{ text: '7D', value: eBalanceViewType.Daily },
					{ text: '1M', value: eBalanceViewType.Monthly },
					{ text: '1Y', value: eBalanceViewType.Yearly }
				]}
				size="xs"
				nav
				className="d-flex mx-auto wa flex-1 justify-self-center jc-c"
				bind:selectedValue={toggleType}
				on:select={(i) => getData()}
			/>

			<ToggleButton
				items={[
					{ text: 'USD', value: eBalanceViewCoinType.USD },
					{ text: account?.coins[0]?.coinCodeDisplay ?? 'Coin', value: eBalanceViewCoinType.COIN }
				]}
				size="xs"
				nav
				className="d-flex ms-auto wa  flex-1 justify-self-end jc-e"
				bind:selectedValue={coinType}
				on:select={(i) => getData()}
			/>
		</div>
	</div>

	{#key data?.key}
		<div class="bg-white p-0 b-r shadow-ticket">
			<Charts categories={data.labels} series={handleSeries()} title={'false'} showLabel showXScale={false} height={60} />
		</div>
	{/key}
{/if}
