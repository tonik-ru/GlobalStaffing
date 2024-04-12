<script lang="ts">
	import { BalanceView, AccountsInterface } from './services';
	import { eBalanceViewType } from '$lib/services/misc/types';
	import { Charts, ToggleButton, Dropdown, ChartsPie } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { device, sleep } from '$lib/services/utilities/general';
	import { onMount } from 'svelte';
	import SvgIcon from '../elements/SvgIcon.svelte';
	import WalletLoader from '../loaders/components/WalletLoader.svelte';

	const balanceView = new BalanceView();
	let isMounted = false;
	let toggleType: eBalanceViewType;
	// let toggleCoin: string;
	let pieSelectedLabel: string = '';
	let pieSelectedAmount: number = 0;
	let pieSelectedPercentage: number = 0;

	onMount(async () => {
		toggleType = eBalanceViewType.Daily;
		pieSelectedLabel = 'total';
		await getData(toggleType);
		isMounted = true;
	});

	let data: Balance.UITotalBalanceData;
	let pieData: Balance.TimeLinePie[] = [];
	const getData = async (type: eBalanceViewType) => {
		data = await balanceView.getTotalBalanceTimeline(type);
		pieData = [];
		for (let pie of data.pie) {
			if (pie.label === 'total') continue;
			pieData.push({
				label: pie.label,
				amount: pie.amount,
				percentage: pie.percentage
			});
		}

		return data;
	};

	const handleSeries = () => {
		//{ Total: i.amountFiat, [toggleCoin]: i.amountCoin }
		let series = {};
		if (pieSelectedLabel === 'total') {
			series = {
				'USD Value': data.dict.total?.map((i) => i.amountFiat)
			};
		} else {
			debugger;
			series = {
				'USD Value': data.dict[pieSelectedLabel]?.map((i) => i.amountFiat),
				[`${pieSelectedLabel} Amount`]: data.dict[pieSelectedLabel]?.map((i) => i.amountCoin)
			};
		}

		return series;
	};

	const handlePieClick = () => {
		const selectedPiePiece = pieData.find((i) => i.label === pieSelectedLabel);
		if (selectedPiePiece) {
			pieSelectedAmount = selectedPiePiece.amount;
			pieSelectedPercentage = selectedPiePiece.percentage;
		}
	};

	const handlePieceClick = (piece: Balance.TimeLinePie) => {
		debugger;
		if (pieSelectedLabel === piece.label) {
			pieSelectedLabel = 'total';
			pieSelectedAmount = 0;
			pieSelectedPercentage = 0;
			return;
		}
		pieSelectedLabel = piece.label;
		pieSelectedAmount = piece.amount;
		pieSelectedPercentage = piece.percentage;
	};

	$: coinDD = data?.dict ? Object.keys(data.dict).map((key) => ({ text: key === 'total' ? 'Total' : key, value: key })) : [];
</script>

{#if isMounted}
	<div class="d-flex ai-c jc-c flex-column">
		<div class="d-flex flex-column ai-c mb-4">
			<span class="fs130 t-6">{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span>
			<span class="text-muted fs90">Current Total Balance</span>
		</div>

		<div class="d-flex align-items-center justify-content-start align-items-lg-center justify-content-lg-center w100 p-r mb-2">
			<ToggleButton
				items={[
					{ text: 'Hourly', value: eBalanceViewType.Hourly },
					{ text: 'Daily', value: eBalanceViewType.Daily },
					{ text: 'Monthly', value: eBalanceViewType.Monthly }
					// { text: '1Y', value: eBalanceViewType.Yearly }
				]}
				size="xs"
				nav
				className="mwfc twfc"
				bind:selectedValue={toggleType}
				on:select={(i) => getData(i.detail)}
			/>

			{#key data.key}
				<Dropdown className="wfc p-a l-r" size="sm" items={coinDD} bind:selectedValue={pieSelectedLabel} on:select={handlePieClick} />
			{/key}
		</div>
	</div>

	{#key data.key || pieSelectedLabel}
		<Charts categories={data.labels} series={handleSeries()} height={$device.desktop ? 100 : 250} className="mb-2" />
	{/key}

	<div class=" d-flex ai-c jc-c gap-2 {$device.desktop ? '' : 'flex-column'}">
		<div class="p-r mW100">
			{#await sleep(!$device.desktop ? 400 : 0)}
				<WalletLoader height="200" />
			{:then}
				{#if pieSelectedLabel}
					{#if pieSelectedLabel?.toLowerCase() !== 'total'}
						<div class="p-a fs90 z2 d-flex flex-column jc-c ai-c transform-xy--50" style="top:50%; left:50%;">
							<SvgIcon coinCode={pieSelectedLabel} showCoinCode />
							<span class="fs110 t-6">{FormatString.Currency(pieSelectedAmount)}</span>
							<span class="t-4">{pieSelectedPercentage}%</span>
						</div>
					{:else}
						<div class="p-a fs90 z2 d-flex flex-column jc-c ai-c transform-xy--50" style="top:50%; left:50%;">
							<span>Total</span>
							<span class="fs110 t-6">{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span>
						</div>
					{/if}
				{/if}
				{#key data.key || pieSelectedLabel}
					<ChartsPie
						type="doughnut"
						labels={pieData.map((i) => i.label)}
						data={pieData.map((i) => i.percentage)}
						dataSuffix="%"
						width={200}
						height={200}
						cutout={60}
						on:click={handlePieClick}
						bind:selectedLabel={pieSelectedLabel}
					/>
				{/key}
			{/await}
		</div>
		<div class="d-flex gap-1 {$device.desktop ? 'maxW50 fs90' : ' fs80'}" style="flex-flow:column wrap; width:100%; max-width:100%; max-height:150px">
			{#each pieData as piece}
				<div class="d-flex flex-row gap-2 ai-c jc-s p-2 b-r c-p" class:bg-default={pieSelectedLabel === piece.label} style="max-width:50%" on:click={() => handlePieceClick(piece)}>
					<SvgIcon coinCode={piece.label} showCoinCode={$device.desktop} />
					<span class="t-6">{FormatString.Currency(piece.amount)} ({piece.percentage}%)</span>
				</div>
			{/each}
		</div>
	</div>
{:else}
	<WalletLoader />
	<WalletLoader />
{/if}
