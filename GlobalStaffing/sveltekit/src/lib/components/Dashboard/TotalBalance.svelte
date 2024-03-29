<script lang="ts">
	import { BalanceView } from './services';
	import { eBalanceViewType } from '$lib/services/misc/types';
	import { Charts, ToggleButton } from '$lib/services/elements';
	import { onMount } from 'svelte';

	const balanceView = new BalanceView();
	let isMounted = false;
	let toggleType: eBalanceViewType;

	onMount(async () => {
		toggleType = eBalanceViewType.Monthly;
		await getData(toggleType);
		isMounted = true;
	});

	let data: Balance.UITotalBalanceData;
	const getData = async (type: eBalanceViewType) => {
		data = await balanceView.getTotalBalanceTimeline(type);
		return data;
	};
</script>

{#if isMounted}
	<div class="d-flex ai-c jc-c">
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
	{#key data.key}
		<Charts categories={data.labels} series={data.dict.total.map((i) => i.amountFiat)} height={100} aspectRatio={3} />
	{/key}
{/if}
