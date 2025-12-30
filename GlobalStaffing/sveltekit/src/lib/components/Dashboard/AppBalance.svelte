<script lang="ts">
	import { eBalanceViewType } from '$lib/services/misc/types';
	import { BalanceView } from './services';
	import { onMount } from 'svelte';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import Charts from '$lib/components/elements/Charts.svelte';
	import { device } from '$lib/services/utilities/general';
	import WalletLoader from '../loaders/components/WalletLoader.svelte';

	export let account: iAccountView1;
	export let showEmpty = true;
	const balanceView = new BalanceView();

	let isMounted = false;
	let toggleType: eBalanceViewType = eBalanceViewType.Daily;

	let coinCode = account?.coins[0]?.coinCode ?? '';

	onMount(async () => {
		toggleType = eBalanceViewType.Daily;
		await getData();
		handleSeries();
		isMounted = true;
	});

	let data: Balance.GetAppBalanceTimelineResult;
	const getData = async () => {
		data = await balanceView.getAppBalanceTimeline(account.id, toggleType);
		return data;
	};

	let series = {};
	const handleSeries = () => {
		if (coinCode?.startsWith('USD')) {
			series = {
				USD: data.fiatValues.map((i) => parseFloat(i.toFixed(6)))
			};
		} else {
			series = {
				USD: data.fiatValues.map((i) => parseFloat(i.toFixed(6))),
				[`${coinCode}`]: data.coinAmounts.map((i) => parseFloat(i.toFixed(6)))
			};
		}

		return series;
	};
</script>

{#if isMounted}
	<div class="flex flex-col items-center justify-center">
		<div class="relative mb-2 flex w-full! items-center justify-between {$device.desktop ? '' : 'flex-col gap-2'}">
			<span class="t-6 fs90 flex-1 {$device.desktop ? '' : ''}">Balance Analysis</span>
			<ToggleButton
				items={[
					{ text: 'Hourly', value: eBalanceViewType.Hourly },
					{ text: 'Daily', value: eBalanceViewType.Daily },
					{ text: 'Monthly', value: eBalanceViewType.Monthly }
				]}
				size="xs"
				nav
				className="flex mx-auto wa flex-1 justify-self-center justify-center"
				bind:selectedValue={toggleType}
				on:select={(i) => getData()}
			/>
			<span class="flex-1"></span>
		</div>
	</div>

	{#key data?.key || series}
		<div class="bg-frame b-r shadow-ticket p-3 lg:p-0">
			<Charts
				id="appbalance-01"
				categories={data.labels}
				{series}
				title={'false'}
				borderColors={['rgba(0, 100, 255, 1)', 'rgba(250, 150, 0, 1)']}
				showLabel
				showLegend={false}
				showXScale={false}
				showCheckboxes
				height={$device.desktop ? 250 : 200}
			/>
		</div>
	{/key}
{:else}
	<WalletLoader />
{/if}
