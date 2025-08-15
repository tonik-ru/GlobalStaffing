<script lang="ts">
	import { onMount } from 'svelte';
	import { goto } from '$app/navigation';
	import { eInvestmentType } from '$services/misc/types';
	import { assets, isProduction } from '$services/utilities/general';
	import { InvestmentsStore, InvestmentsUIStore, InvestmentsServices, eInvestmentsType, InvestmentsUIData, ActiveInvestmentsStore, eInvestChartType, InvestmentOptionsStore } from './services';
	import { calculatePercentDifference } from '$services/utilities/math';
	import { device } from '$services/utilities/general';
	import { accounts } from '$services/utilities/stores';
	import Dropdown from '$elements/Dropdown.svelte';
	import Charts from '$components/elements/Charts.svelte';
	import Pie from '$components/elements/Pie.svelte';
	import Grid from '$components/elements/DataGrid/Grid.svelte';
	import Row from '$components/elements/DataGrid/Row.svelte';
	import Cell from '$components/elements/DataGrid/Cell.svelte';
	import Button from '$components/elements/Button.svelte';
	import SvgIcon from '$components/elements/SvgIcon.svelte';
	import RainbowLoader from '$components/loaders/RainbowLoader.svelte';
	import InView from '$components/elements/InView.svelte';
	import { gotoAdvanced } from '$services/utilities/urls';
	import ChartsPie from '$components/elements/ChartsPie.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import PNLText from './components/PNLText.svelte';
	import GridWavesBackground from '$components/loaders/GridWavesBackground.svelte';
	import Context from '$components/elements/Context.svelte';
	import Modal from '$components/elements/Modal.svelte';
	import Input from '$components/elements/Input.svelte';
	import Label from '$components/elements/Label.svelte';
	import { FormatString } from '$services/utilities/format';
	import Note from '$components/elements/Note.svelte';
	import WalletAddress from '$elements/WalletAddress.svelte';
	import Link from '$components/elements/Link.svelte';
	const investmentsServices = new InvestmentsServices();
	const investmentsUIData = new InvestmentsUIData();

	let isMounted = false;
	onMount(async () => {
		await investmentsServices.getActiveInvestments(true);
		isMounted = true;
	});

	const handleTimelineSeries = () => {
		if ($ActiveInvestmentsStore.positions.length === 0) {
			return [500, 950, 1100, 1050, 1200, 1150, 1300, 1250, 1400, 1350];
		}

		const timeline = $ActiveInvestmentsStore.timelineView === eInvestChartType.Balance ? $ActiveInvestmentsStore.timelineBalance : $ActiveInvestmentsStore.timeline;

		if (timeline) {
			console.log($ActiveInvestmentsStore);

			let dtMap = timeline.positions.flatMap((position) => position.candles.map((candle) => candle.dt));
			let set = new Set(dtMap);
			const dtArray = Array.from(set);
			if (dtArray.length === 1) {
				dtArray.push(dtArray[0]);
			}

			if ($ActiveInvestmentsStore.timelineView === eInvestChartType.Balance) {
				const obj = timeline.positions.flatMap((position) => position.candles.map((candle) => candle.principalFiat));
				if (obj.length === 1) {
					// prevents empty chart on day 1
					obj.push(obj[0]);
				}
				return obj;
			} else if ($ActiveInvestmentsStore.timelineView === eInvestChartType.Assets) {
				// pad position candels with missing dates with 0, dates are in dtArray
				// let positionsPadded = $ActiveInvestmentsStore.timeline.positions.map((position) => {
				// 	let obj = {};
				// 	dtArray.forEach((dt) => {
				// 		obj[dt] = position.candles.find((candle) => candle.dt === dt)?.principalFiat || 0;
				// 	});
				// 	return obj;
				// });
				const positionsPad = (candles) => {
					let obj: number[] = [];
					dtArray.forEach((dt) => {
						obj.push(candles.find((candle) => candle.dt === dt)?.principalFiat || 0);
					});
					return obj;
				};
				// console.log(positionsPadded);

				const obj = timeline.positions.reduce((acc, position) => {
					debugger;
					// there might be multiple same name positions, so we need to add them together
					if (acc[position.name]) {
						acc[position.name] = acc[position.name].map((val, index) => val + positionsPad(position.candles)[index]);
					} else {
						acc[position.name] = positionsPad(position.candles);
					}
					// acc[position.name] = positionsPad(position.candles);
					return acc;
				}, {});
				debugger;
				if (Object.keys(obj).length === 1) {
					// prevents empty chart on day 1
					obj[Object.keys(obj)[0]].push(obj[Object.keys(obj)[0]][0]);
				}
				console.log(obj);
				return obj;
			}
		}
		return [];
	};

	const handleTimelineCategories = () => {
		if ($ActiveInvestmentsStore.positions.length === 0) {
			return ['Aug 1', 'Aug 2', 'Aug 3', 'Aug 4', 'Aug 5', 'Aug 6', 'Aug 7', 'Aug 8', 'Aug 9', 'Aug 10'];
		}

		const timeline = $ActiveInvestmentsStore.timelineView === eInvestChartType.Balance ? $ActiveInvestmentsStore.timelineBalance : $ActiveInvestmentsStore.timeline;

		if (timeline) {
			let map = timeline.positions.flatMap((position) => position.candles.map((candle) => candle.label));
			let set = new Set(map);
			const array = Array.from(set);
			if (array.length === 1) {
				// prevents empty chart on day 1
				array.push(array[0]);
			}
			return array;
		}
		return [];
	};

	const handlePieChartLabels = () => {
		const array = $ActiveInvestmentsStore.positions.map((position) => position.name) || [];
		const set = new Set(array);
		return Array.from(set);
	};

	const handlePieChartData = () => {
		// there might be multiple same name positions, so we need to add them together
		const obj: Record<string, number> = $ActiveInvestmentsStore.positions.reduce((acc, position) => {
			if (acc[position.name]) {
				acc[position.name] = acc[position.name] + position.todayBalanceFiat;
			} else {
				acc[position.name] = position.todayBalanceFiat;
			}
			return acc;
		}, {});
		return Object.values(obj);
		// return Object.keys(obj);
	};

	$: withdrawAmountEstimation = Math.round($InvestmentOptionsStore.withdrawPosition.todayBalanceFiat * $InvestmentOptionsStore.withdrawPercent) / 100 || 0;
	$: preventWithdraw = withdrawAmountEstimation > 0 && withdrawAmountEstimation < 2 && $InvestmentOptionsStore.withdrawPercent < 100 ? true : false;
</script>

{#if $device.desktop || !isProduction}
	<div class="d-flex flex-column w100 gap-3 mb-4">
		<div class="d-flex flex-row gap-2 ai-c jc-between w100">
			<div class="d-flex flex-column gap-1">
				<span class="t-6 fs140 lh-1">
					{#if isMounted}
						{FormatString.Currency($ActiveInvestmentsStore.todayBalanceFiat)}
					{:else}
						<ContentLoader width={120} height={19} />
					{/if}
				</span>
				<span class="t-5 text-neutral lh-1 fs80">Total Balance</span>
			</div>
			{#if isMounted && $ActiveInvestmentsStore.positions.length > 0 && $device.desktop}
				<Button kind="primary" text="New Position" size="sm" className="t-6 fs90 z2 p-r mt-auto" onClick={() => gotoAdvanced('/investments/new', { type: eInvestmentsType.LP })} />
			{/if}
		</div>

		<div class="d-flex flex-row gap-4">
			<div class=" w100 p-4 b-r ss bg-frame" style="flex:2.5;" class:disabled={!$ActiveInvestmentsStore.positions.length}>
				<div class="d-flex flex-row gap-2 mb-2">
					<div class="d-flex flex-row gap-1" data-tip="Resolution toggle is currently not available">
						<ToggleButton
							nav
							disabled
							size="sm"
							items={[
								{ text: '7D', value: '7D' },
								{ text: '30D', value: '30D' },
								{ text: '90D', value: '90D' }
							]}
							bind:selectedValue={$ActiveInvestmentsStore.timelinePeriod}
						/>
					</div>
					<div class="ms-auto">
						<Dropdown
							size="md"
							items={investmentsUIData.activeInvestmentsViews}
							bind:selectedValue={$ActiveInvestmentsStore.timelineView}
							on:select={() => investmentsServices.getInvestTimeline({ type: $ActiveInvestmentsStore.timelineView, period: $ActiveInvestmentsStore.timelinePeriod })}
						/>
					</div>
				</div>
				{#if isMounted}
					{#key $ActiveInvestmentsStore._timelineRefreshKey}
						<Charts
							height={250}
							width="100%"
							dataColors="primaryBigMonochromeOther"
							showXScale={$device.desktop}
							singleScale
							showCheckboxes
							series={handleTimelineSeries()}
							categories={handleTimelineCategories()}
							seriesDisplayFormat="currency"
						/>
					{/key}
				{:else}
					<ContentLoader width="100%" height={250} />
				{/if}
			</div>
			{#if $device.desktop}
				<div class="d-flex flex-row gap-1 flex-1 p-4 b-r ss bg-frame overflow-hidden p-r">
					{#if isMounted}
						{#if $ActiveInvestmentsStore.positions.length > 0}
							<ChartsPie
								legend
								legendPosition="bottom"
								height={200}
								width={280}
								labels={handlePieChartLabels()}
								data={handlePieChartData()}
								dataSuffix=" USD"
								cutout={0}
								dataColors="primaryBigMonochromeOther"
								showDataLabels
								seriesDisplayFormat="currency"
								gradients
								padding={{
									top: 20,
									right: 20,
									bottom: 20,
									left: 20
								}}
							/>
						{:else}
							<div class="d-flex flex-column gap-2 align-self-center justify-content-center w100 text-center p-r z2 py-4" style="backdrop-filter: blur(3px);">
								<span class="t-6 fs100">No active staking positions</span>
								<span class="t-5 fs90">
									<Button size="md" kind="primary wire" className="t-6 fs90 z2 p-r mt-auto" text="View Staking Pools" onClick={() => goto('#available-investments')} />
								</span>
							</div>
							<GridWavesBackground className="p-a z1" style="top:-20px; left:-20px;" opacity={0.4} />
						{/if}
					{:else}
						<ContentLoader width="100%" height={250} className="align-self-center" />
					{/if}
				</div>
			{/if}
		</div>
	</div>

	<div class="bg-frame p-4 b-r ss w100 d-flex flex-column gap-2 mb-5">
		{#if isMounted}
			{#if $ActiveInvestmentsStore.positions.length > 0}
				<Grid
					sortable
					search={$device.desktop}
					searchSize="sm"
					className="mb-0"
					modeMobile="table"
					mobileColumnsIndex={['0', '2', '5']}
					allowToggle={false}
					items={$ActiveInvestmentsStore.positions}
					rowClass="fs90"
					dynamicHeaders={investmentsUIData.activeInvestmentsTableHeaders}
					rowClick={(item) => investmentsServices.viewPosition(item)}
				>
					<div slot="toolbar-left">
						<!-- <span class="t-5 fs90">{$ActiveInvestmentsStore.positions.length || 0} staking position{$ActiveInvestmentsStore.positions.length > 1 ? 's' : ''}</span> -->
						<h6 class="d-flex flex-row gap-2 ai-c jc-s">
							Active Staking Positions <span class="d-flex round bg-primary bg-primary-text d-flex br-100 text-center ai-c jc-c fs75 t-6 lh-1" style="width:20px; height:20px; "
								>{$ActiveInvestmentsStore.positions.length || 0}</span
							>
						</h6>
					</div>
					<div slot="customCell" let:item let:header>
						{#if header?.customCellID === 'type'}
							<span class="t-5 fs90 bg-default fs85 px-1 b-r d-inline-flex ai-c jc-c" style="min-width:50px"
								>{Object.keys(eInvestmentType).find((key) => eInvestmentType[key] === item.type) || item.type}</span
							>
						{:else if header?.customCellID === 'name'}
							<span class="t-5 fs90 bbLink t-6">{item.name}</span>
						{:else if header?.customCellID === '_30d'}
							{FormatString.Currency(item.monthBalanceFiat - item.monthDepositFiat - item.monthWithdrawFiat)}
							<PNLText className="t-5" showIcon={false} previousValue={item.monthDepositFiat - item.monthWithdrawFiat} currentValue={item.monthBalanceFiat} />
						{:else if header?.customCellID === 'balance'}
							{FormatString.Currency(item.todayBalanceFiat)}
							<PNLText className="t-5 fs90" showIcon={false} previousValue={item.todayDepositFiat - item.todayWithdrawFiat} currentValue={item.todayBalanceFiat} />
						{/if}
					</div>
					<div slot="actions" let:item>
						<Context
							title="{item.name} Position"
							subTitle="ID: {item.id.toString()}"
							round={false}
							kind="white"
							size="xxs"
							iconSize={16}
							allowItemsIcon
							items={[
								{
									text: 'View',
									onClick: () => investmentsServices.viewPosition(item)
								},
								{
									text: 'Withdraw',
									onClick: () => investmentsServices.withdrawInit(item)
								},
								{
									text: 'Top-up',
									onClick: () => investmentsServices.topUpInit(item)
								},
								{},
								{
									text: `Go To ${item.protocol} Position`,
									icon: 'external-link',
									onClick: () => window.open(item.url, '_blank')
								}
							]}
						/>
					</div>
				</Grid>
			{:else}
				<div class="d-flex flex-row gap-1 ai-c jc-between">
					<span class="t-5 fs90">You have no active staking positions</span>
					<Button text="Create New Position" size="sm" kind="primary" className="t-6 fs90 z2 p-r mt-auto" onClick={() => gotoAdvanced('/investments/new', { type: eInvestmentsType.LP })} />
				</div>
			{/if}
		{:else}
			<ActivityLoader width="100%" height={240} />
		{/if}
	</div>

	{#if $device.desktop}
		<div class="d-flex flex-column gap-2 mb-5" id="available-investments">
			<h6>Available Staking Pools</h6>
			<div class="row g-4">
				<div class="col-6 col-md-4 col-lg-4 col-xl-4">
					<div class="bg-frame overflow-hidden p-3 h-100 b-r w100 d-flex flex-column gap-1 lh-sm pt-4 p-r shadow-ticket">
						<div class="av_inv_hline d-flex flex-row gap-2 p-r mb-2 z2">
							<div class="d-flex flex-row p-r" style="margin-top: -2px;">
								<SvgIcon icon="outline/layers" size={18} className="bba-primary" />
							</div>
							<div class="d-flex flex-column gap-1">
								<span class="t-6 fs100">Liquid Staking</span>
								<span class="fs80 t-5 mb-3 text-neutral">Earn rewards on your crypto while keeping it available to use or trade.</span>
								<div class="d-flex flex-column lh-sm mb-1">
									<span class="av_inv_hline_dot fs90 t-6 p-r">$5,000.00</span>
									<span class="fs75 t-5 text-neutral">Minimum Investment</span>
								</div>
								<div class="d-flex flex-column lh-sm mb-1">
									<span class="av_inv_hline_dot fs90 t-6 p-r">5% - 25%</span>
									<span class="fs75 t-5 text-neutral">APY Range</span>
								</div>
								<div class="d-flex flex-column lh-sm mb-1">
									<span class="av_inv_hline_dot fs90 t-6 p-r">Unlimited</span>
									<span class="fs75 t-5 text-neutral">Minimum Duration</span>
								</div>
								<div class="d-flex flex-column lh-sm mb-1">
									<span class="av_inv_hline_dot fs90 t-6 p-r">No Cooldown</span>
									<span class="fs75 t-5 text-neutral">Withdrawal</span>
								</div>
							</div>
						</div>
						<Button size="md" kind="white" className="t-6 fs90 z2 p-r mt-auto" text="Create New Position" onClick={() => gotoAdvanced('/investments/new', { type: eInvestmentsType.LP })} />
						<div class="av_inv_boxbg w100 h100 p-a z1 top-0 left-0 overflow-hidden">
							<InView let:isInView>
								{#if isInView}
									<RainbowLoader kind="blue" className="p-a z1" width={450} height={450} opacity={0.2} style="top:-50px" />
									<SvgIcon icon="outline/layers" className="bba-primary p-a z2" style="width: 250px; height: 250px; top:10px; left:-76px" />
								{/if}
							</InView>
						</div>
					</div>
				</div>

				<div class="col-6 col-md-4 col-lg-4 col-xl-4">
					<div class="bg-frame overflow-hidden p-3 b-r w100 h-100 d-flex flex-column gap-1 lh-sm pt-4 p-r shadow-ticket">
						<div class="av_inv_hline purple d-flex flex-row gap-2 p-r mb-2 z2">
							<div class="d-flex flex-row p-r" style="margin-top: -2px;">
								<SvgIcon icon="outline/blocks" size={18} className="bba-primary-alt" />
							</div>
							<div class="d-flex flex-column gap-1">
								<span class="t-6 fs100">Staking</span>
								<span class="fs80 t-5 mb-3 text-neutral">Lock your crypto to earn rewards over time.</span>
								<div class="d-flex flex-column lh-sm mb-1">
									<span class="av_inv_hline_dot fs90 t-6 p-r">$5,000.00</span>
									<span class="fs75 t-5 text-neutral">Minimum Investment</span>
								</div>
								<div class="d-flex flex-column lh-sm mb-1">
									<span class="av_inv_hline_dot fs90 t-6 p-r">5% - 11%</span>
									<span class="fs75 t-5 text-neutral">APY Range</span>
								</div>
								<div class="d-flex flex-column lh-sm mb-1">
									<span class="av_inv_hline_dot fs90 t-6 p-r">30 Days</span>
									<span class="fs75 t-5 text-neutral">Minimum Duration</span>
								</div>
								<div class="d-flex flex-column lh-sm mb-1">
									<span class="av_inv_hline_dot fs90 t-6 p-r">3 Days Cooldown</span>
									<span class="fs75 t-5 text-neutral">Withdrawal</span>
								</div>
							</div>
						</div>
						<Button size="md" kind="white" className="t-6 fs90 z2 p-r mt-auto" text="Coming Soon" disabled />
						<div class="av_inv_boxbg w100 h100 p-a z1 top-0 left-0 overflow-hidden">
							<InView let:isInView>
								{#if isInView}
									<RainbowLoader kind="purple" className="p-a z1 r180" width={450} height={450} opacity={0.2} style="top:-80px" />
									<SvgIcon icon="outline/blocks" className="bba-primary-alt p-a z2" style="width: 250px; height: 250px; top:10px; left:-76px" />
								{/if}
							</InView>
						</div>
					</div>
				</div>
			</div>
		</div>
	{/if}
	{#if $InvestmentOptionsStore.withdraw}
		<Modal
			bind:open={$InvestmentOptionsStore.withdraw}
			title="Withdraw Investment Position"
			actionText="Withdraw"
			disabledAction={preventWithdraw}
			on:submit={() => investmentsServices.withdraw($InvestmentOptionsStore.withdrawPosition)}
		>
			<div class="d-flex flex-column gap-3">
				<div class="d-flex w100 bg-frame p-0 b-r ss b-1 w100">
					<table class="w100 confirmTable fs90">
						<tr>
							<td class="text-neutral">Investment Position</td>
							<td class="t-6">{$InvestmentOptionsStore.withdrawPosition?.name}</td>
						</tr>
						<tr>
							<td class="text-neutral">Type Of Investment</td>
							<td class="t-6">{Object.keys(eInvestmentType).find((key) => eInvestmentType[key] === $InvestmentOptionsStore.withdrawPosition?.type)}</td>
						</tr>
						<tr>
							<td class="text-neutral">Investment Date</td>
							<td class="t-6">
								{FormatString.Date($InvestmentOptionsStore.withdrawPosition?.createDate ?? '')}
								<!-- <WalletAddress shorten address={txDetails?.fromAddress ?? ''} coinCode={txDetails?.Account?.coins?.[0]?.coinCode ?? ''} network={txDetails?.Account?.coins?.[0]?.network ?? ''} /> -->
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Invested Amount</td>
							<td class="t-6">
								{FormatString.Currency(($InvestmentOptionsStore.withdrawPosition?.todayDepositFiat ?? 0) - ($InvestmentOptionsStore.withdrawPosition?.todayWithdrawFiat ?? 0))}
								<!-- <WalletAddress shorten address={txDetails?.fromAddress ?? ''} coinCode={txDetails?.Account?.coins?.[0]?.coinCode ?? ''} network={txDetails?.Account?.coins?.[0]?.network ?? ''} /> -->
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Current Balance</td>
							<td class="t-6">
								{FormatString.Currency($InvestmentOptionsStore.withdrawPosition?.todayBalanceFiat ?? 0)}
								<!-- <WalletAddress shorten address={txDetails?.fromAddress ?? ''} coinCode={txDetails?.Account?.coins?.[0]?.coinCode ?? ''} network={txDetails?.Account?.coins?.[0]?.network ?? ''} /> -->
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Funding Wallet</td>
							<td class="t-6">
								{#if $InvestmentOptionsStore.fundingAccount}
									<div class="d-flex flex-row gap-1 ai-c jc-between">
										<WalletAddress
											shorten
											address={$InvestmentOptionsStore.fundingAccount?.address ?? ''}
											coinCode={$InvestmentOptionsStore.fundingAccount?.coins?.[0]?.coinCode ?? ''}
											network={$InvestmentOptionsStore.fundingAccount?.coins?.[0]?.network ?? ''}
										/>
										{#if $InvestmentOptionsStore.fundingAccount?.coldStorageID}
											<span class="ns fs80 t-6 lh-sm p-2 b-r bg-default mt-1 d-flex flex-row gap-2 justify-content-start justify-content-md-center align-items-center">
												<SvgIcon icon="key" size={$device.desktop ? 11 : 16} className="text-warning" />Requires MPC Signature</span
											>
										{/if}
									</div>
								{:else}
									Unknown Wallet
								{/if}
							</td>
						</tr>
					</table>
				</div>
				<div class="d-flex flex-column gap-1">
					<Label text="Withdraw Amount" />
					<ToggleButton
						nav
						size="md"
						items={[
							{ text: '25%', value: 25 },
							{ text: '50%', value: 50 },
							{ text: '75%', value: 75 },
							{ text: '100%', value: 100 }
						]}
						bind:selectedValue={$InvestmentOptionsStore.withdrawPercent}
					/>
				</div>
				<div>
					<Label text="Withdrawing Amount" />
					<span class="t-6 fs130 lh-1">
						{FormatString.Currency(withdrawAmountEstimation)}
					</span>
				</div>
				{#if !preventWithdraw}
					<div>
						<Label text="Receiving Wallet" />
						<span class="t-6 fs90 lh-sm d-flex flex-column gap-1">
							{#if $InvestmentOptionsStore.fundingAccount}
								<span class="t-6 fs90 lh-sm d-flex flex-row gap-2 ai-c">
									<span>
										<SvgIcon coinCode={$InvestmentOptionsStore.fundingAccount?.coins?.[0]?.coinCode ?? ''} showCoinCode={false} />
									</span>
									<WalletAddress
										shorten
										address={$InvestmentOptionsStore.fundingAccount?.address ?? ''}
										coinCode={$InvestmentOptionsStore.fundingAccount?.coins?.[0]?.coinCode ?? ''}
										network={$InvestmentOptionsStore.fundingAccount?.coins?.[0]?.network ?? ''}
									/>
								</span>
								<div class="d-flex flex-column gap-1 mt-2">
									<span class="t-5 fs80 text-neutral">Currency: {$InvestmentOptionsStore.fundingAccount?.coins?.[0]?.coinCode ?? ''}</span>
									<span class="t-5 fs80 text-neutral">Network: {$InvestmentOptionsStore.fundingAccount?.coins?.[0]?.network ?? ''}</span>
								</div>
							{:else}
								Original Funding Wallet
							{/if}
						</span>
					</div>
				{/if}

				{#if preventWithdraw}
					<Note kind="warning" title="Partial Withdrawal Not Possible" text="Partial withdrawal is only possible for withdrawals above $500. Please withdraw the full amount."></Note>
				{/if}
			</div>
		</Modal>
	{/if}

	{#if $InvestmentOptionsStore.topUp}
		<Modal bind:open={$InvestmentOptionsStore.topUp} title="Add to Investment Position" actionText="Submit" on:submit={() => investmentsServices.topUp($InvestmentOptionsStore.topUpPosition)}>
			<div class="d-flex flex-column gap-3">
				<div class="d-flex w100 bg-frame p-0 b-r ss b-1 w100">
					<table class="w100 confirmTable fs90">
						<tr>
							<td class="text-neutral">Investment Position</td>
							<td class="t-6">{$InvestmentOptionsStore.topUpPosition?.name}</td>
						</tr>
						<tr>
							<td class="text-neutral">Invested Amount</td>
							<td class="t-6">
								{FormatString.Currency(($InvestmentOptionsStore.topUpPosition?.todayDepositFiat ?? 0) - ($InvestmentOptionsStore.topUpPosition?.todayWithdrawFiat ?? 0))}
							</td>
						</tr>
						<tr>
							<td class="text-neutral">Current Balance</td>
							<td class="t-6">
								{FormatString.Currency($InvestmentOptionsStore.topUpPosition?.todayBalanceFiat ?? 0)}
							</td>
						</tr>
					</table>
				</div>

				<div class="d-flex flex-column gap-2">
					<Dropdown
						label="Funding Wallet"
						placeholder="Select a funding wallet"
						search
						accounts={$accounts.filter((account) => account.balanceFiat > 0 && account.coldStorageID)}
						bind:selectedValue={$InvestmentOptionsStore.topUpSourceID}
						on:select={() => {
							investmentsServices.topUpExtractAssets();
						}}
						required
					/>
					<!-- {#if $InvestmentOptionsStore.topUpSourceID}
					<span class="fs80 t-4 text-neutral d-block">
						You are sending investment funds from <span class="t-6">{$accounts.find((account) => account.id === $InvestmentOptionsStore.topUpSourceID)?.displayNameShort}</span>.<br />Rewards will be
						swapped and automatically returned to the same wallet.
					</span>
				{/if} -->
				</div>

				<div class="d-flex flex-column gap-1">
					<Label text="Investment Amount" />
					<div class="d-flex flex-row gap-0 ai-s">
						<!-- on:enterKey={() => {
					estimateHandleInput(0);
				}}
				onInput={() => {
					estimateHandleInput();
				}} -->
						<Input
							disabled={!$InvestmentOptionsStore.topUpSourceID}
							min={0}
							max={$InvestmentOptionsStore.topUpMaxAvailableAmount}
							type="text"
							inputmode="decimal"
							required
							className="flex-3"
							componentClass="btr0 bbr0"
							format="currency-{$InvestmentOptionsStore.topUpCoinCode}"
							placeholder="Enter the amount"
							bind:valueUnmasked={$InvestmentOptionsStore.topUpAmount}
						/>
						{#if $InvestmentOptionsStore.topUpSourceID}
							<Dropdown
								disabled={!$InvestmentOptionsStore.topUpSourceID}
								className="flex-1"
								style="min-width:120px;"
								elementClass="btl0 bbl0 ps-1"
								allowInitialRun
								preselectItem
								coins
								items={$InvestmentOptionsStore.topUpAvailableAssets.map((asset) => ({ text: asset, value: asset }))}
								bind:selectedValue={$InvestmentOptionsStore.topUpCoinCode}
								on:select={() => {
									investmentsServices.topUpExtractAssets();
								}}
							/>
						{/if}
					</div>
				</div>
			</div>
		</Modal>
	{/if}

	{#if $ActiveInvestmentsStore.viewPositionOpen}
		<Modal bind:open={$ActiveInvestmentsStore.viewPositionOpen} contentClass="p-0 m0 bg-none shadow_n" width={850} message mobileBarTitle={$ActiveInvestmentsStore.viewPosition?.name}>
			<div slot="subtitle" class="p0 w100">
				<div class="d-flex flex-column w100 bg-frame p-3 b-r ss mb-3">
					{#if $device.desktop}
						<h6 class="t-6">{$ActiveInvestmentsStore.viewPosition?.name} Position Statistics</h6>
					{/if}
					{#if $ActiveInvestmentsStore.viewPositionChart.series.length && Math.max(...$ActiveInvestmentsStore.viewPositionChart.series) > 0}
						<Charts
							showLabel={false}
							showXScale={false}
							showYScales={true}
							showGrid={true}
							height={200}
							seriesDisplayFormat="currency"
							series={$ActiveInvestmentsStore.viewPositionChart.series}
							categories={$ActiveInvestmentsStore.viewPositionChart.categories}
						/>
					{/if}
				</div>
			</div>
			{#if $ActiveInvestmentsStore.viewPosition}
				<div class="w100 d-flex d-flex flex-column flex-md-row gap-4 p-3 p-md-0">
					<div class="d-flex w100 bg-blur p-0 b-r ss b-1 b-light w100">
						<table class="w100 confirmTable fs90">
							<tr>
								<td class="text-neutral">Position Name</td>
								<td class="t-6">{$ActiveInvestmentsStore.viewPosition?.name} <span class="t-5 fs80 text-neutral ms-2">ID: {$ActiveInvestmentsStore.viewPosition?.id}</span></td>
							</tr>
							<tr>
								<td class="text-neutral">Type</td>
								<td class="t-6">{Object.keys(eInvestmentType).find((key) => eInvestmentType[key] === $ActiveInvestmentsStore.viewPosition?.type)}</td>
							</tr>
							<tr>
								<td class="text-neutral">Investment Date</td>
								<td class="t-6">
									{FormatString.Date($ActiveInvestmentsStore.viewPosition?.createDate ?? '')}
									<!-- <WalletAddress shorten address={txDetails?.fromAddress ?? ''} coinCode={txDetails?.Account?.coins?.[0]?.coinCode ?? ''} network={txDetails?.Account?.coins?.[0]?.network ?? ''} /> -->
								</td>
							</tr>
							<tr>
								<td class="text-neutral">Invested Amount</td>
								<td class="t-6">
									{FormatString.Currency(($ActiveInvestmentsStore.viewPosition?.todayDepositFiat ?? 0) - ($ActiveInvestmentsStore.viewPosition?.todayWithdrawFiat ?? 0))}
								</td>
							</tr>
							<tr>
								<td class="text-neutral">Current Balance</td>
								<td class="t-6">
									{FormatString.Currency($ActiveInvestmentsStore.viewPosition?.todayBalanceFiat ?? 0)}
									<PNLText
										className="t-5 fs90"
										showIcon={false}
										previousValue={$ActiveInvestmentsStore.viewPosition?.todayDepositFiat - $ActiveInvestmentsStore.viewPosition?.todayWithdrawFiat}
										currentValue={$ActiveInvestmentsStore.viewPosition?.todayBalanceFiat}
									/>

									<!-- <WalletAddress shorten address={txDetails?.fromAddress ?? ''} coinCode={txDetails?.Account?.coins?.[0]?.coinCode ?? ''} network={txDetails?.Account?.coins?.[0]?.network ?? ''} /> -->
								</td>
							</tr>
							<tr>
								<td class="text-neutral">Expected APY</td>
								<td class="t-6">
									{FormatString.Percentage($ActiveInvestmentsStore.viewPosition?.apy ?? 0)}
									<!-- <WalletAddress shorten address={txDetails?.fromAddress ?? ''} coinCode={txDetails?.Account?.coins?.[0]?.coinCode ?? ''} network={txDetails?.Account?.coins?.[0]?.network ?? ''} /> -->
								</td>
							</tr>
							<tr>
								<td class="text-neutral">APY</td>
								<td class="t-6">
									{FormatString.Percentage($ActiveInvestmentsStore.viewPosition?.avgAPY ?? 0)}
								</td>
							</tr>
							<tr>
								<td class="text-neutral">30D Balance Change</td>
								<td class="t-6">
									{FormatString.Currency(
										$ActiveInvestmentsStore.viewPosition?.monthBalanceFiat - $ActiveInvestmentsStore.viewPosition?.monthDepositFiat - $ActiveInvestmentsStore.viewPosition?.monthWithdrawFiat
									)}
									<PNLText
										className="t-5"
										showIcon={false}
										previousValue={$ActiveInvestmentsStore.viewPosition?.monthDepositFiat - $ActiveInvestmentsStore.viewPosition?.monthWithdrawFiat}
										currentValue={$ActiveInvestmentsStore.viewPosition?.monthBalanceFiat}
									/>
								</td>
							</tr>
							<!-- <tr>
								<td class="text-neutral">All-Time Earnings</td>
								<td class="t-6">
									{FormatString.Currency($ActiveInvestmentsStore.viewPosition?.todayEarnFiat)} -->
							<!-- <span class="t-5 fs90 text-success">{calculatePercentDifference(item.startPrincipalFiat, item.todayEarnFiat + item.startPrincipalFiat, 2)}%</span> -->
							<!-- <PNLText
										className="t-5 fs90"
										showIcon={false}
										previousValue={$ActiveInvestmentsStore.viewPosition?.startPrincipalFiat}
										currentValue={$ActiveInvestmentsStore.viewPosition?.startPrincipalFiat + $ActiveInvestmentsStore.viewPosition?.todayEarnFiat}
									/> -->
							<!-- </td>
							</tr> -->
							<tr>
								<td class="text-neutral">Position URL</td>
								<td class="t-6">
									{#if $ActiveInvestmentsStore.viewPosition?.url}
										<Link href={$ActiveInvestmentsStore.viewPosition.url} icon="external-link" iconAlign="right" iconSize={14} target="_blank" class="t-6">
											{$ActiveInvestmentsStore.viewPosition.protocol}
										</Link>
									{/if}
								</td>
							</tr>
							<!-- <tr>
							<td class="text-neutral">Funding Wallet</td>
							<td class="t-6">
								{#if $ActiveInvestmentsStore.viewPosition?.fundingAccount}
									<div class="d-flex flex-row gap-1 ai-c jc-between">
										<WalletAddress
											shorten
											address={$InvestmentOptionsStore.fundingAccount?.address ?? ''}
											coinCode={$InvestmentOptionsStore.fundingAccount?.coins?.[0]?.coinCode ?? ''}
											network={$InvestmentOptionsStore.fundingAccount?.coins?.[0]?.network ?? ''}
										/>
										{#if $InvestmentOptionsStore.fundingAccount?.coldStorageID}
											<span class="ns fs80 t-6 lh-sm p-2 b-r bg-default mt-1 d-flex flex-row gap-2 justify-content-start justify-content-md-center align-items-center">
												<SvgIcon icon="key" size={$device.desktop ? 11 : 16} className="text-warning" />Requires MPC Signature</span
											>
										{/if}
									</div>
								{:else}
									Unknown Wallet
								{/if}
							</td>
						</tr> -->
						</table>
					</div>
					<div class="w100 d-flex flex-column gap-3" style={$device.desktop ? 'max-width:300px; min-width:200px;' : 'width:100%'}>
						<div class="w100 d-flex flex-column gap-1 {$device.desktop ? 'bg-blur' : 'bg-lightgrey'} b-r p-3 ss mb-2">
							<Label text="Position" />
							<h5 class="t-6 mb-3">{FormatString.Currency($ActiveInvestmentsStore.viewPosition?.todayBalanceFiat ?? 0)}</h5>

							<!-- <div class="d-flex flex-row gap-1 w100">
								{#each $ActiveInvestmentsStore.viewPosition?.entries as entry}
									<div class="b-r" style="width:50%; height:4px; background:url({assets}/content/icons/icons/crypto/{entry.coinCode}.svg) repeat center center; background-size:1px;"></div>
								{/each}
							</div>

							<div class="d-flex flex-row gap-2 w100 mb-3">
								{#each $ActiveInvestmentsStore.viewPosition?.entries as entry}
									<span>
										<SvgIcon coinCode={entry.coinCode ?? ''} showCoinCode={false} size={14} />
										<span class="t-5 fs80">50%</span>
									</span>
								{/each}
							</div> -->

							<div class="d-flex flex-column gap-2 w100">
								{#each $ActiveInvestmentsStore.viewPosition?.entries as entry}
									<span class="d-flex flex-row gap-2 ai-c jc-between">
										<div>
											<SvgIcon coinCode={entry.coinCode ?? ''} showCoinCode={false} size={20} />
											<span class="t-6 fs100 lh-1">
												{FormatString.Currency(entry.balance, { showCurrency: true, forceCrypto: true, currency: entry.coinCode })}
											</span>
										</div>
										<!-- <div>
											<span class="t-4 fs80 text-neutral lh-1">
												{FormatString.Currency(entry.balance, { currency: entry.coinCode, forceCrypto: true, showCurrency: true })}
											</span>
										</div> -->
									</span>
								{/each}
							</div>
						</div>

						<div class="w100 d-flex flex-column gap-1 {$device.desktop ? 'bg-blur' : 'bg-lightgrey'} b-r p-3 ss">
							<Label text="Fees Earned" />
							<h5 class="t-6 mb-3">{FormatString.Currency($ActiveInvestmentsStore.viewPosition?.todayEarnFiat ?? 0)}</h5>

							<!-- <div class="d-flex flex-row gap-1 w100">
								{#each $ActiveInvestmentsStore.viewPosition?.entries as entry}
									<div class="b-r" style="width:50%; height:4px; background:url({assets}/content/icons/icons/crypto/{entry.coinCode}.svg) repeat center center; background-size:1px;"></div>
								{/each}
							</div> -->

							<!-- <div class="d-flex flex-row gap-2 w100 mb-3">
								{#each $ActiveInvestmentsStore.viewPosition?.entries as entry}
									<span>
										<SvgIcon coinCode={entry.coinCode ?? ''} showCoinCode={false} size={14} />
										<span class="t-5 fs80">50%</span>
									</span>
								{/each}
							</div> -->

							<div class="d-flex flex-column gap-2 w100">
								{#each $ActiveInvestmentsStore.viewPosition?.entries as entry}
									<span class="d-flex flex-row gap-2 ai-c jc-between">
										<div>
											<SvgIcon coinCode={entry.coinCode ?? ''} showCoinCode={false} size={20} />
											<span class="t-5 fs100 lh-1">
												{FormatString.Currency(entry.earned, { currency: entry.coinCode, forceCrypto: true, showCurrency: true })}
											</span>
										</div>
										<!-- <div>
											<span class="t-4 fs80 text-neutral lh-1">
												{FormatString.Currency(entry.earned, { currency: entry.coinCode, forceCrypto: true, showCurrency: true })}
											</span>
										</div> -->
									</span>
								{/each}
							</div>
						</div>
					</div>
				</div>
			{:else}
				<div class="d-flex flex-column gap-3">
					<span class="t-5 fs90">No active staking position</span>
				</div>
			{/if}
		</Modal>
	{/if}
{:else}
	<div class="d-flex flex-column gap-2 w100 h-100 ai-c jc-c">
		<h5>Currently only available on desktop</h5>
	</div>
{/if}

<style>
	.confirmTable tr td {
		padding: 10px 10px;
	}
	.confirmTable tr:not(:last-child) td {
		border-bottom: 1px solid var(--border-color);
	}
	.confirmTable tr td:first-child {
		max-width: 150px;
		width: 150px;
		font-weight: 500;
		font-size: 0.7rem;
	}

	.av_inv_hline:before {
		content: '';
		display: block;
		width: 1px;
		height: calc(100% - 25px - 22px);
		top: 25px;
		left: 8px;
		position: absolute;
		background-color: var(--bba-primary);
		opacity: 0.4;
		z-index: 1;
	}

	.av_inv_hline.purple:before {
		background-color: var(--bg-primary-alt) !important;
	}

	.av_inv_hline_dot:before {
		content: '';
		display: block;
		width: 8px;
		height: 8px;
		top: calc(50% - 4px);
		left: -21.5px;
		position: absolute;
		/* background-color: var(--bba-primary); */
		border-radius: 50%;
		z-index: 2;
		backdrop-filter: blur(10px);
		border: 1px solid var(--bba-primary);
	}

	.av_inv_hline.purple .av_inv_hline_dot:before {
		border-color: var(--bg-primary-alt) !important;
	}

	:global(.av_inv_boxbg svg) {
		opacity: 0.03;
		user-select: none;
		pointer-events: none;
	}
</style>
