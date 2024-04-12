<script lang="ts">
	import { eBalanceViewType, eBalanceViewCoinType } from '$lib/services/misc/types';
	import { BalanceView } from './services';
	import { onMount } from 'svelte';
	import { ToggleButton, Charts, Checkbox } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import WalletLoader from '../loaders/components/WalletLoader.svelte';

	export let account: iAccountView1;
	export let showEmpty = true;
	const balanceView = new BalanceView();

	let isMounted = false;
	let toggleType: eBalanceViewType = eBalanceViewType.Daily;
	let coinType: eBalanceViewCoinType = eBalanceViewCoinType.USD;
	let fiatChecked = true;
	let coinChecked = false;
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
		if (!fiatChecked && !coinChecked) fiatChecked = true;

		if (fiatChecked && !coinChecked) {
			series = data.fiatValues;
		} else if (coinChecked && !fiatChecked) {
			series = data.coinAmounts;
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
	<div class="d-flex ai-c jc-c flex-column">
		<div class="d-flex ai-c justify-content-between w100 p-r mb-2 {$device.desktop ? '' : 'flex-column gap-2'}">
			<span class="t-6 fs90 flex-1 {$device.desktop ? '' : ''}">Balance Analysis</span>
			<ToggleButton
				items={[
					{ text: 'Hourly', value: eBalanceViewType.Hourly },
					{ text: 'Daily', value: eBalanceViewType.Daily },
					{ text: 'Monthly', value: eBalanceViewType.Monthly }
				]}
				size="xs"
				nav
				className="d-flex mx-auto wa flex-1 justify-self-center jc-c"
				bind:selectedValue={toggleType}
				on:select={(i) => getData()}
			/>

			<span class="flex-1"></span>
			<!-- <ToggleButton
				items={[
					{ text: 'Fiat', value: eBalanceViewCoinType.USD },
					{ text: 'Coin', value: eBalanceViewCoinType.COIN }
				]}
				size="xs"
				nav
				className="d-flex ms-auto wa  flex-1 justify-self-end jc-e"
				bind:selectedValue={coinType}
				on:select={(i) => getData()}
			/> -->
		</div>
	</div>

	{#key data?.key || series}
		<div class="bg-white p-3 p-lg-0 b-r shadow-ticket">
			<Charts
				categories={data.labels}
				{series}
				title={'false'}
				borderColors={['rgba(0, 100, 255, 1)', 'rgba(250, 150, 0, 1)']}
				showLabel
				showLegend={false}
				showXScale={false}
				height={$device.desktop ? 60 : 150}
			/>
			<div class="AlignRight pe-3 pb-1">
				<div class="d-flex gap-2">
					<Checkbox text="USD" bgColor="rgba(0, 100, 255, 1)" size="sm" bind:checked={fiatChecked} on:check={() => handleSeries()} on:uncheck={() => handleSeries()} />
					{#if !coinCode.startsWith('USD')}
						<Checkbox bgColor="rgba(250, 150, 0, 1)" text={coinCode} size="sm" bind:checked={coinChecked} on:check={() => handleSeries()} on:uncheck={() => handleSeries()} />
					{/if}
				</div>
			</div>
		</div>
	{/key}
{:else}
	<WalletLoader />
{/if}
