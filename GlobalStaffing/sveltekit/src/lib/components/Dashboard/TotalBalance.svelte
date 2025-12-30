<script lang="ts">
	import { BalanceView, AccountsInterface } from './services';
	import { eBalanceViewType } from '$lib/services/misc/types';
	import { Charts, ToggleButton, Dropdown, ChartsPie, Checkbox } from '$lib/services/elements';
	import { numberSetDecimals } from '$lib/services/utilities/math';
	import { FormatString } from '$lib/services/utilities/format';
	import { device, sleep } from '$lib/services/utilities/general';
	import { onMount } from 'svelte';
	import SvgIcon from '../elements/SvgIcon.svelte';
	import WalletLoader from '../loaders/components/WalletLoader.svelte';
	import { DashboardGroupsStore } from './services';
	import { ActiveInvestmentsStore } from '../Earn/services';

	const balanceView = new BalanceView();
	let isMounted = false;
	let toggleType: eBalanceViewType;
	// let toggleCoin: string;
	let pieSelectedLabel: string = '';
	let pieSelectedAmount: number = 0;
	let pieSelectedCoins: number = 0;
	let pieSelectedPercentage: number = 0;

	const handleDatasetVisibility = [];
	$: appGroupIDs = $DashboardGroupsStore.groupedAccounts.map((i) => i.GroupID.toString()) ?? [];

	onMount(async () => {
		toggleType = eBalanceViewType.Daily;
		pieSelectedLabel = 'total';
		appGroupIDs = $DashboardGroupsStore.groupedAccounts.map((i) => i.GroupID.toString()) ?? [];
		await getData(toggleType, appGroupIDs);
		isMounted = true;
	});

	let data: Balance.UITotalBalanceData;
	let pieData: Balance.TimeLinePie[] = [];
	const getData = async (type: eBalanceViewType, appGroupIDs: string[]) => {
		data = await balanceView.getTotalBalanceTimeline({ type, appGroupIDs: appGroupIDs });
		pieData = [];
		for (let pie of data.pie) {
			if (pie.label === 'total') continue;
			pieData.push({
				label: pie.label,
				amount: pie.amount,
				percentage: pie.percentage,
				coins: pie.coins
			});
		}
		pieData.sort((a, b) => b.amount - a.amount);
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
			pieSelectedCoins = selectedPiePiece.coins;
		}
	};

	const handlePieceClick = (piece: Balance.TimeLinePie) => {
		if (pieSelectedLabel === piece.label) {
			pieSelectedLabel = 'total';
			pieSelectedAmount = 0;
			pieSelectedPercentage = 0;
			pieSelectedCoins = 0;
			return;
		}
		pieSelectedLabel = piece.label;
		pieSelectedAmount = piece.amount;
		pieSelectedPercentage = piece.percentage;
		pieSelectedCoins = piece.coins;
	};

	$: coinDD = data?.dict ? Object.keys(data.dict).map((key) => ({ text: key === 'total' ? 'Total' : key, value: key })) : [];
</script>

{#if isMounted}
	<div class="flex flex-col items-center justify-center">
		<div class="mb-4 flex gap-12">
			<div class="flex flex-col items-center">
				<span class="text-muted fs80 t-6">
					<span class="text-capitalize"
						><span class="t-6 text-default">{$DashboardGroupsStore.selectedGroupName} {$DashboardGroupsStore.selectedGroupName.toLowerCase().startsWith('wallets') ? '' : 'Wallets'}</span> Available Balance</span
					></span
				>
				<span class="fs130 t-6">{FormatString.Currency($DashboardGroupsStore.getAccountsReturnedOwnBalanceFiat)}</span>
			</div>
			{#if $ActiveInvestmentsStore.todayBalanceFiat}
				<div class="separator-vertical"></div>
				<div class="flex flex-col items-center">
					<span class="text-muted fs80 t-6"> <span class="text-capitalize">Staking Balance</span></span>
					<span class="fs130 t-6">{FormatString.Currency($ActiveInvestmentsStore.todayBalanceFiat)}</span>
				</div>
			{/if}
			{#if $DashboardGroupsStore.getAccountsReturnedMonitorBalanceFiat}
				<div class="separator-vertical"></div>
				<div class="flex flex-col items-center">
					<span class="text-muted fs80 t-6"> <span class="text-capitalize">Monitoring Balance</span></span>
					<span class="fs130 t-6">{FormatString.Currency($DashboardGroupsStore.getAccountsReturnedMonitorBalanceFiat)}</span>
				</div>
			{/if}
		</div>

		<div class="mb-3 flex w-full! items-center justify-between gap-6">
			<ToggleButton
				items={[
					{ text: 'Hourly', value: eBalanceViewType.Hourly },
					{ text: 'Daily', value: eBalanceViewType.Daily },
					{ text: 'Monthly', value: eBalanceViewType.Monthly }
					// { text: '1Y', value: eBalanceViewType.Yearly }
				]}
				size={$device.desktop ? 'sm' : 'xs'}
				nav
				className={$device.desktop ? '' : 'wfc wa'}
				buttonClass={$device.desktop ? '' : 'fs85 px-3'}
				bind:selectedValue={toggleType}
				on:select={(i) => getData(toggleType, appGroupIDs)}
			/>

			{#key data.key}
				<Dropdown className="wfc " size="sm" items={coinDD} bind:selectedValue={pieSelectedLabel} on:select={handlePieClick} />
			{/key}
		</div>
	</div>

	{#key data.key || pieSelectedLabel}
		<Charts id="totalbalance-01" categories={data.labels} series={handleSeries()} height={$device.desktop ? 300 : 300} className="mb-2" showCheckboxes />
	{/key}

	<div class=" flex items-center justify-center gap-2 {$device.desktop ? '' : 'flex-col'}">
		<div class="mW100 relative">
			{#await sleep(!$device.desktop ? 400 : 0)}
				<WalletLoader height="200" />
			{:then}
				{#if pieSelectedLabel}
					{#if pieSelectedLabel?.toLowerCase() !== 'total'}
						<div class="fs90 z1 transform-xy--50 absolute flex flex-col items-center justify-center" style="top:50%; left:50%;">
							<SvgIcon coinCode={pieSelectedLabel} showCoinCode size={18} />
							<span class="fs110 t-6 lh-sm">{FormatString.Currency(pieSelectedAmount)}</span>
							<span class="fs90 t-4 nowrap">{numberSetDecimals(pieSelectedCoins, 6)} {pieSelectedLabel}</span>
							<span class="t-4">{pieSelectedPercentage}%</span>
						</div>
					{:else}
						<div class="fs90 z2 transform-xy--50 absolute flex flex-col items-center justify-center" style="top:50%; left:50%;">
							<span>Total</span>
							<span class="fs110 t-6">{FormatString.Currency($DashboardGroupsStore.groupTotalFiat)}</span>
						</div>
					{/if}
				{/if}
				{#key data.key || pieSelectedLabel}
					<ChartsPie
						type="doughnut"
						labels={pieData.map((i) => i.label)}
						data={pieData.map((i) => i.percentage)}
						dataSuffix="%"
						width={230}
						height={230}
						cutout={75}
						className="z2 relative"
						on:click={handlePieClick}
						on:unselect={() => (pieSelectedLabel = 'total')}
						bind:selectedLabel={pieSelectedLabel}
					/>
				{/key}
			{/await}
		</div>
		<div class="flex {$device.desktop ? 'maxW50 fs90 flex flex-wrap' : ' fs80 w-full! flex-col items-center'}">
			{#each pieData as piece}
				<div
					class="b-r c-p flex flex-50"
					class:bg-default={pieSelectedLabel === piece.label}
					on:click={() => handlePieceClick(piece)}
					on:keydown={(e) => {
						if (e.key === 'Enter' || e.key === ' ') {
							handlePieceClick(piece);
						}
					}}
					tabindex="0"
					role="button"
				>
					<div class=" nowrap flex flex-row items-center justify-start gap-2 p-2">
						<SvgIcon coinCode={piece.label} showCoinCode={$device.desktop} />
						<span class="t-6">{FormatString.Currency(piece.amount)} ({piece.percentage}%)</span>
					</div>
				</div>
			{/each}
		</div>
	</div>
{:else}
	<WalletLoader />
	<WalletLoader />
{/if}
