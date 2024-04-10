<script lang="ts">
	import { BalanceView, AccountsInterface } from './services';
	import { eBalanceViewType } from '$lib/services/misc/types';
	import { Charts, ToggleButton, Dropdown, ChartsPie } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { onMount } from 'svelte';
	import SvgIcon from '../elements/SvgIcon.svelte';
	import WalletLoader from '../loaders/components/WalletLoader.svelte';

	const balanceView = new BalanceView();
	let isMounted = false;
	let toggleType: eBalanceViewType;
	let toggleCoin: string;
	let pieSelectedLabel: string;
	let pieSelectedAmount: number;
	let pieSelectedPercentage: number;

	onMount(async () => {
		toggleType = eBalanceViewType.Monthly;
		toggleCoin = 'total';
		await getData(toggleType);
		isMounted = true;
	});

	let data: Balance.UITotalBalanceData;
	let pieData: Balance.TimeLinePie[] = [];
	const getData = async (type: eBalanceViewType) => {
		data = await balanceView.getTotalBalanceTimeline(type);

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
		let series = {
			Total: data.dict.total?.map((i) => i.amountFiat),
			[toggleCoin]: data.dict[toggleCoin]?.map((i) => i.amountCoin)
		};
		if (series?.total !== undefined) {
			delete series.total;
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
				size="xs"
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
		<Charts categories={data.labels} series={handleSeries()} height={100} className="mb-5" />
		<div class="row g-3">
			<div class="col-12 col-lg-6">
				<h6 class="mb-4 db">Holding Assets</h6>
				<div class="d-flex gap-2" style="flex-flow:column wrap; width:100%; max-width:100%; max-height:150px">
					{#each pieData as piece}
						<div
							class="d-flex flex-row gap-2 flex-between jc-between p-2 b-r c-p"
							class:bg-default={pieSelectedLabel === piece.label}
							style="max-width:50%"
							on:click={() => ((pieSelectedLabel = piece.label), (pieSelectedAmount = piece.amount), (pieSelectedPercentage = piece.percentage))}
						>
							<SvgIcon coinCode={piece.label} />
							<span class="t-6 text-end">{FormatString.Currency(piece.amount)}</span>
							<span class="t-6 text-end">({piece.percentage}%)</span>
						</div>
					{/each}
				</div>
			</div>
			<div class="col-12 col-lg-6">
				<div class="p-r">
					{#if pieSelectedAmount && pieSelectedLabel}
						<div class="p-a z2 d-flex flex-column jc-c ai-c transform-xy--50" style="top:50%; left:50%;">
							<SvgIcon coinCode={pieSelectedLabel} showCoinCode />
							<span class="fs110 t-6">{FormatString.Currency(pieSelectedAmount)}</span>
							<span class="t-4">{pieSelectedPercentage}%</span>
						</div>
					{/if}
					<ChartsPie
						type="doughnut"
						labels={pieData.map((i) => i.label)}
						data={pieData.map((i) => i.percentage)}
						dataSuffix="%"
						height={250}
						on:click={handlePieClick}
						bind:selectedLabel={pieSelectedLabel}
					/>
				</div>
			</div>
		</div>
	{/key}
{:else}
	<WalletLoader />
	<WalletLoader />
{/if}
