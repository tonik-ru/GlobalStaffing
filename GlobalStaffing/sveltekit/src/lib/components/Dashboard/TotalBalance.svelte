<script lang="ts">
	import { BalanceView, AccountsInterface } from './services';
	import { eBalanceViewType } from '$lib/services/misc/types';
	import { Charts, ToggleButton, Dropdown } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { onMount } from 'svelte';

	const balanceView = new BalanceView();
	let isMounted = false;
	let toggleType: eBalanceViewType;
	let toggleCoin: string;

	onMount(async () => {
		toggleType = eBalanceViewType.Monthly;
		toggleCoin = 'total';
		await getData(toggleType);
		isMounted = true;
	});

	let data: Balance.UITotalBalanceData;
	const getData = async (type: eBalanceViewType) => {
		data = await balanceView.getTotalBalanceTimeline(type);
		return data;
	};

	const handleSeries = () => {
		//{ Total: i.amountFiat, [toggleCoin]: i.amountCoin }
		let series = {
			Total: data.dict.total?.map((i) => i.amountFiat),
			[toggleCoin]: data.dict[toggleCoin]?.map((i) => i.amountCoin)
		};
		if (series?.total !== undefined) {
			delete series.total;
		}
		return series;
	};

	$: coinDD = data?.dict ? Object.keys(data.dict).map((key) => ({ text: key === 'total' ? 'Total' : key, value: key })) : [];
</script>

{#if isMounted}
	<div class="d-flex ai-c jc-c flex-column">
		<div class="d-flex flex-column ai-c mb-4">
			<span class="fs130 t-6">{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span>
			<span class="text-muted fs90">Current Total Balance</span>
		</div>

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

			{#key data.key}
				<Dropdown className="wfc p-a l-r" size="sm" items={coinDD} bind:selectedValue={toggleCoin} />
			{/key}
		</div>
	</div>

	{#key data.key || toggleCoin}
		<Charts categories={data.labels} series={handleSeries()} height={100} aspectRatio={3} />
	{/key}
{/if}
