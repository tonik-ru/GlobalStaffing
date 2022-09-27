<script lang="ts">
	import PageEmpty from '../modals/PageEmpty.svelte';
	import {
		SvgIcon,
		Label,
		Button,
		WalletAddress,
		Device,
		Image,
		DataGrid,
		Dropdown,
		ToggleButton,
		Charts,
		ChartsMinimal,
		Link,
		ModalHandler,
		ImageGallery,
		HoverMenu,
		Context,
	} from '../../services/elements';
	import { device, src } from '../../services/utilities/general';
	import { FormatString, round } from '../../services/utilities/format';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	import QR from '../Invoices/QR.svelte';
	import { Accounts, Transactions, accountActivity, NFTs, MachinesData, AccountsInterface, NFTContracts } from './services';
	import NFTType from './NFTType.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import PendingTransaction from './PendingTransaction.svelte';
	import RecentTransaction from './RecentTransaction.svelte';
	import { accounts, accountsIncludingSub } from '../../services/utilities/stores';
	import { fly } from 'svelte/transition';
	import { delegate } from 'tippy.js';
	import { goto } from '@roxi/routify';

	export let open = false;
	export let data = undefined;

	const coreAccounts = new Accounts();
	const core = new Transactions();
	const dispatch = createEventDispatcher();

	let coins = [];
	let networks = [];

	if (data && data.coins) {
		for (let dc of data.coins) {
			coins.push(dc.coinCode);
			networks.push(dc.network);
		}
	}

	let walletAddress = data.address;
	let activityDays = 3;
	let showingMore = false;
	let modalOpen = false;

	let tippyIntance = [];
	onMount(async () => {
		if (data && data.nfts && data.nfts.length > 0) {
			tippyIntance = delegate('body', {
				target: '[data-t]',
				content: (reference) => {
					return reference.getAttribute('data-t');
				},
				theme: 'translucent',
				animation: false,
				interactive: false,
				allowHTML: true,
				appendTo: document.body,
			});
		}
	});

	onDestroy(() => {
		if (tippyIntance.length > 0) {
			tippyIntance[0].destroy();
		}
	});

	let promise = Promise.resolve(undefined);
	const activity = async (walletAddress, days) => {
		promise = core.accountDetailsGetTransactions(walletAddress, days);
		showingMore = false;
	};

	activity(walletAddress, activityDays);
</script>

{#if open && data}
	<svelte:component
		this={PageEmpty}
		{open}
		{data}
		width={$NFTs.length > 0 ? 900 : 850}
		kind="crystal"
		centerAlign={data.nfts && data.nfts.length > 0 && $device.desktop ? false : true}
		hideContent={data.nfts && data.nfts.length > 0 ? true : undefined}
		{...$$restProps}
		on:close={() => dispatch('close')}>
		<div slot="subtitle" class="">
			<div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
				<div class="d-flex i-vc justify-content-between gap-1 w100">
					<div class="d-flex i-vc justify-content-center justify-content-md-start gap-4 flex-column flex-md-row w100 p-4 p-md-0">
						{#if data.typeAccount != 'debitcard' && data.typeAccount != 'bankconnector' && data.typeAccount != 'apiconnector' && !data.nftStore && !data.multiCoin}
							{#if data.isDepositAllowed}
								<div class="d-flex flex-column align-items-center {$device.desktop ? 'bg-white p-3 b-r ss maxW_2' : 'mz8'}">
									<QR value={data.address} size={$device.mobile ? '80' : '150'} title={data.name} text="Deposit {coins.join(', ')} only!" />
									<span class="fs80 text-center w90 nowrap"
										>Deposit <span class="t-6">
											{coins.join(', ')}
										</span> only!</span>
								</div>
							{/if}
						{/if}
						<div class="mw100 {$device.mobile ? 'd-flex flex-column align-items-center gap-1' : 'gap-1 justify-content-start'}">
							<h5 class="mb-1">{data.displayName}</h5>

							{#if !data.nftStore && !data.multiCoin}
								{#if data.isDepositAllowed && data.typeAccount != 'debitcard' && data.typeAccount != 'bankconnector' && data.typeAccount != 'apiconnector'}
									<WalletAddress address={data.address} className="mb-2" />
								{/if}
								<span class="d-flex gap-2 align-items-center">
									{#if data.typeAccount == 'apiconnector'}
										<span class="fs90 text-muted">{coins.join(', ')}</span>
									{:else if data.coins.length > 1}
										<span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted">Asset: </span>{coins.join(', ')}</span>
									{:else}
										<span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted">Asset: </span><SvgIcon coinCode={data.coins[0].coinCodeDisplay} size={18} /></span>
									{/if}
								</span>
								<span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted jc-c">Network:</span> {networks.join(', ')}</span>
								<span class="d-flex gap-2 align-items-center"
									><span class="fs90 text-muted jc-c">Fiat Balance:</span>
									<span class="t-6">{FormatString.Currency(data.balanceFiat)}</span></span>
								{#if data.coins.length > 1}
									<!-- <span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted jc-c">Coin Balance:</span>  <span class="t-6">{data.coins[0].balanceCoin} {data.coins[0].coinCode}</span></span> -->
								{:else}
									<span class="d-flex gap-2 align-items-center">
										<span class="fs90 text-muted jc-c">Coin Balance:</span>
										<span class="t-6">{data.coins[0].balanceCoin} {data.coins[0].coinCodeDisplay}</span>
									</span>
								{/if}

								{#if $AccountsInterface.objects.machinesPendingBalance && $AccountsInterface.objects.machinesPendingBalance[data.coins[0].coinCode]}
									<span class="d-flex gap-2 align-items-center">
										<span class="fs90 text-muted jc-c">Pending Balance:</span>
										<span class="t-6">
											{FormatString.Currency($AccountsInterface.objects.machinesPendingBalance[data.coins[0].coinCode].pendingFiat)}
											<span class="fs80 lh-1">{$AccountsInterface.objects.machinesPendingBalance[data.coins[0].coinCode].pendingCoin} {data.coins[0].coinCode}</span>
										</span>
									</span>
								{/if}
							{/if}
						</div>
					</div>
				</div>
				<div class="d-flex justify-content-center flex-column gap-2 px-4 p-md-0 px-md-0">
					{#if !data.nftStore && !data.multiCoin}
						{#if data.typeAccount != 'apiconnector'}
							<Button text="Account Activity" size="md" className="btn-md-sm" icon="graph" kind="default round btn-w1" onClick={() => accountActivity(data)} />
						{/if}
						{#if data.typeAccount != 'debitcard' && data.typeAccount != 'bankconnector' && data.typeAccount != 'apiconnector'}
							{#if data.isBB}
								<Button
									text="Internal Blockchain"
									size="md"
									className="btn-md-sm"
									icon="cube"
									kind="default round btn-w1"
									onClick={() => window.open(data.blockchainInternalURL, '_blank')} />
							{/if}
							{#if data.blockchainExternalURL}
								<Button
									text="{data.isBB ? 'External ' : 'View '}Blockchain"
									size="md"
									className="btn-md-sm"
									kind="default round btn-w1"
									icon="cube"
									onClick={() => window.open(data.blockchainExternalURL, '_blank')} />
							{/if}
						{/if}
						{#if data.typeAccount == 'debitcard'}
							<Button text="Fund Card" size="md" className="btn-md-sm" icon="graph" kind="default round btn-w1" onClick={() => $goto('/transfer')} />
						{/if}
					{/if}
				</div>
			</div>

			{#if data.balanceLastError}
				<div class="m_balanceError bg-white p-3 shadow-ticket msn b-r mt-3">
					<div class="d-flex flex-row justify-content-between align-items-center mb-3">
						<h6 class="m0 p0"><SvgIcon icon="warning-red" size={14} /> Balance Error</h6>
						<Button kind="danger round" size="xs" text="Help" icon="helpdesk" onClick={() => (modalOpen = true)} />
					</div>
					<div class="db w100">
						{data.balanceLastError}
					</div>
				</div>
			{/if}

			<!-- NFT COLLECTION -->

			{#if $NFTs.length > 0}
				<div class="nftCollection mt-4 {$device.mobile ? '' : 'p-4'} p-md-0 mb-4">
					<h6 class="mb-3 mpx-3">Mining Machines</h6>

					<DataGrid kind="minimal" flex={true} className="mb-0" componentClass="tlf">
						<Device type="desktop,tablet">
							<div class="g-h">
								<div class="g-c w15 nowrap">Type</div>
								<div class="g-c flex-2">Name</div>
								<div class="g-c justify-content-center">Ownership</div>
								<div class="g-c  justify-content-center">QTY</div>
								<div class="g-c justify-content-center">Active Miners</div>
								<!-- <div class="g-c text-center align-items-center justify-content-center">Payments</div> -->
								<div class="g-c text-center" />
							</div>
						</Device>
						{#each $NFTs as nft, i}
							<div in:fly={{ duration: 500, y: 100 }} class="g-r flex-wrap mp0 nft_machine_row mmb-4">
								{#if !$device.mobile}
									<div class="g-c align-items-center"><NFTType type={nft.nftType} /></div>
								{/if}
								<div class="g-c flex-2 align-items-center justify-content-center fs90 mps-3 mpt-3 mor1 mfs110 mt-6">{nft.name}</div>
								{#if $device.mobile}
									<div class="flex-break" />
								{/if}
								<div class="g-c align-items-center justify-content-center mps-3 mfs80 mpe-1">
									{#if $device.mobile}
										<span class="text-muted">Ownership: </span>
									{/if}
									{nft.owners[0].ownershipPercent}%
								</div>
								<div class="g-c align-items-center justify-content-center mfs80 mpe-1">
									{#if $device.mobile}
										<span class="text-muted">QTY: </span>
									{/if}
									{nft.assets.length}
								</div>
								<div class="g-c align-items-center justify-content-center mfs80">
									{#if $device.mobile}
										<span class="text-muted">Active Miners: </span>
									{/if}
									{$MachinesData.length > 0 ? $MachinesData[i].LatestActiveMiners : '--'}
								</div>
								{#if $device.mobile}
									<div class="flex-break" />
								{/if}
								<!-- <div class="g-c align-items-center justify-content-center mfs80">
									{#key nft.poolMinWithdrawAmount}
										<Button
											icon="pencil-square-o"
											size="xs"
											kind="white"
											data-tip="Minimal Auto Withdrawal Amount"
											iconAlign="right"
											className="px-0 py-1 t-4"
											text={nft.poolMinWithdrawAmount + ' ' + nft.coinCode}
											onClick={() => coreAccounts.changeMinWithdraw(i)} />
									{/key}
								</div> -->
								{#if $device.mobile}
									<div class="flex-break" />
								{/if}
								<div class="g-c align-items-center nft_contract_btn mps-3 mpt-3 p-r z3">
									<HoverMenu
										beforeOpen={async () => coreAccounts.getNFTContracts(nft)}
										items={$NFTContracts[nft.id] || []}
										itemsConstructor="text:name,value:id"
										on:select={(e) => coreAccounts.getNFTContract(nft, e.detail.selectedValue)}
										title="Contracts">
										<svelte:fragment slot="trigger">
											<Button icon="pdf" iconSize={20} size="xs" kind="default" className="round nft_c_btn" text="Contracts" />
										</svelte:fragment>
										<!-- <svelte:fragment slot="menu">
											<Button icon="pdf" iconSize={20} size="xs" kind="default" className="round nft_c_btn" text="Contracts" onClick={() => core.getNFTContract(nft)} />
										</svelte:fragment> -->
									</HoverMenu>
									<Context items={[{ text: 'Change Payments Account', onClick: () => coreAccounts.modifyNFTPaymentsAccount(nft, data) }]} size="xs" />
									<!-- {#if data.nftStore}
						<Button text="Change Payments Account" size="md" className="btn-md-sm" kind="default round btn-w1" onClick={() => coreAccounts.modifyNFTPaymentsAccount()} />
					{/if} -->
								</div>

								<div class="flex-break" />

								<div class="nft_asset_w {$device.mobile ? 'mmt--3' : 'bg-default b-r-b-r b-r-b-l bt-lightgrey p-3'}  d-flex flex-column w100 gap-2">
									{#if $MachinesData[i] == undefined}
										<div class="bg-white ss b-r p-3 w100 mb-2">
											<div class="row g-3">
												<div class="col col-6 col-md-6">
													<ActivityLoader height="170" />
												</div>
												<div class="col col-6 col-md-6">
													<ActivityLoader height="170" />
												</div>
											</div>
										</div>
									{/if}
									{#if $MachinesData.length > 0}
										<div class="ss b-r p-3 w100 mb-2 {$device.mobile ? '' : 'bg-white'}">
											<div class="d-flex align-items-center justify-content-between gap-3 gap-md-1  mb-3 mt-3 mt-md-0 ">
												<div class="mdn">
													<h6>Machines Stats</h6>
												</div>
												<ToggleButton
													nav
													size="sm"
													iconPosition="left"
													iconSize={18}
													className=" p-r"
													items={[
														{ text: 'Hourly', value: 1, icon: 'equalizer' },
														{ text: 'Daily', value: 2, icon: 'graph' },
													]}
													bind:selectedValue={$MachinesData[i].type}
													on:select={() => coreAccounts.machineResolution(nft.id, $MachinesData[i].type, i)} />

												{#if $MachinesData[i].poolURL}
													<Button
														text="Pool"
														kind="default round {$device.mobile ? 'btn-w1' : ''}"
														size={$device.mobile ? 'sm' : ''}
														onClick={() => window.open($MachinesData[i].poolURL, '_blank')} />
												{/if}
											</div>

											{#key $MachinesData[i]}
												<div class="row {$device.mobile ? 'g-1' : 'g-3'}" style={$device.mobile ? 'zoom:0.65' : ''}>
													<div class="col col-6 col-md-6">
														<Label text="Active Units" />
														<Charts categories={$MachinesData[i].categories} series={$MachinesData[i].activeMinerData} height={210} title="Active Units" />
													</div>
													<div class="col col-6 col-md-6">
														<Label text="Hash Rate" />
														<Charts categories={$MachinesData[i].categories} series={$MachinesData[i].hashrateData} height={210} title="Hash Rate" />
													</div>
												</div>
											{/key}
										</div>
									{/if}

									{#if $NFTs && $NFTs[i] && $NFTs[i].expand}
										<div in:fly={{ y: -50, duration: 200 }} class="d-flex flex-column w100 gap-2">
											{#each nft.assets as asset, assetIndex}
												<div class="nft_asset bg-white ss b-r p-3">
													<div class="row g-2">
														<div class="col-12 col-md-8">
															<div class="d-flex flex-row gap-2 align-items-center">
																<div class="p-r">
																	{#if asset.images && asset.images.length > 0}
																		<ImageGallery
																			images={asset.images}
																			pathPrefix="/asset/"
																			itemsConstructor="image:filename"
																			dynamicGallery={true}
																			className=""
																			buttonText=""
																			buttonIcon="image-full"
																			buttonIconSize={24}
																			buttonClass="btn-circle" />
																	{:else}
																		<Image src="{src}/assets/content/icons/app/miner.png" />
																	{/if}
																</div>
																<div class="d-flex flex-column gap-1">
																	<span class="t-6 fs100 lh-1">{asset.name}</span>
																	<span class="fs90 lh-1 db w100 nowrap">
																		<span class="text-muted-light ns t-6">S/N: </span>{asset.serialNumber}
																	</span>
																</div>
															</div>
														</div>

														{#if $MachinesData[i] && $MachinesData[i].workers && $MachinesData[i].workers.length > 0}
															<div class="col-12 col-md-4 d-flex align-items-center">
																<div class="d-flex flex-row gap-2 align-items-center justify-content-between justify-content-md-end w100">
																	<div class="d-flex flex-row gap-4">
																		<div class="d-flex flex-column">
																			<Label text="Current Hash Rate" className="mb-0 nowrap" />
																			<span class="fs90 lh-1 nowrap"
																				><span class="fs120 lh-1">~</span>{round($MachinesData[i].workers[assetIndex].hourHashrate, 3)} TH</span>
																		</div>
																		<div class="d-flex flex-column">
																			<Label text="Power&nbsp;&nbsp;&nbsp;&nbsp;" className="mb-0 nowrap" />
																			<span class="fs90 lh-1 nowrap">{asset.power} kW</span>
																		</div>
																		<div class="d-flex flex-column">
																			<ChartsMinimal
																				chartPadding={0}
																				height={40}
																				width={60}
																				lineSmooth={0}
																				categories={$MachinesData[i].workers[assetIndex].hashrateLabels}
																				series={$MachinesData[i].workers[assetIndex].hashrateValues} />
																		</div>
																	</div>

																	<div class="d-flex flex-column justify-content-center align-items-center" style="min-width:42px">
																		{#if !$MachinesData[i].workers[assetIndex].active}
																			--
																		{:else if $MachinesData[i].workers[assetIndex].active == 1}
																			<SvgIcon size={24} icon="check-circle-green" data-tip="Machine is running" />
																		{:else if $MachinesData[i].workers[assetIndex].active == 2}
																			{#if asset.tasksCount > 0}
																				<SvgIcon size={18} icon="screwdriver" className="text-warning" data-tip="Solving problem" />
																				<Link text="Status" className="fs70" onClick={() => core.helpClick(asset, '', 'view')} />
																			{:else}
																				<SvgIcon size={24} icon="warning-black" className="text-warning" data-tip="Machine is running partially" />
																				<Link
																					text="Support"
																					className="fs70"
																					onClick={() => core.helpClick(asset, 'Machine is running partially', 'Repairs')} />
																			{/if}
																		{:else if $MachinesData[i].workers[assetIndex].active == 3}
																			{#if asset.tasksCount > 0}
																				<SvgIcon size={18} icon="screwdriver" className="text-warning" data-tip="Solving problem" />
																				<Link text="Status" className="fs70" onClick={() => core.helpClick(asset, '', 'view')} />
																			{:else}
																				<SvgIcon
																					size={24}
																					icon="warning-black"
																					className="text-warning"
																					data-tip="Machine is running - interruption detected" />
																				<Link
																					text="Support"
																					className="fs70"
																					onClick={() => core.helpClick(asset, 'Machine is running - interruption detected', 'Repairs')} />
																			{/if}
																		{:else if asset.tasksCount > 0}
																			<SvgIcon size={18} icon="screwdriver" className="text-warning" data-tip="Solving problem" />
																			<Link text="Status" className="fs70" onClick={() => core.helpClick(asset, '', 'view')} />
																		{:else}
																			<SvgIcon size={24} icon="warning-red" data-tip="Machine is down" />
																			<Link text="Help" kind="default" className="fs90" onClick={() => core.helpClick(asset, 'Machine is down', 'Repairs')} />
																		{/if}
																		<!-- <Link text="Help" kind="default" className="fs90" onClick={() => core.helpClick(asset, 'Machine is down', 'Repairs')} /> -->
																	</div>
																	<!-- <div class="d-flex flex-column justify-content-center align-items-center" style="min-width:42px">
																			<SvgIcon icon="warning-red" data-tip="Machine is down" />
																			<Link text="Support" className="fs70" />
																		</div> -->
																</div>
															</div>
														{/if}
													</div>
												</div>
											{/each}
										</div>
									{/if}

									<div class="mpx-3 mmb-3 w100">
										<Button
											kind="default"
											size="sm"
											className="w100"
											iconAlign="right"
											icon={$NFTs[i].expand ? 'arrow-up' : 'arrow-down'}
											text={$NFTs[i].expand ? 'Hide Machines' : 'Show Machines'}
											onClick={() => coreAccounts.expandMachines(i)} />
									</div>
								</div>
							</div>
						{/each}
					</DataGrid>
				</div>
			{/if}
		</div>

		{#if !data.nftStore}
			{#await promise}
				<ActivityLoader height="160" />
			{:then activities}
				<div class="recent">
					<div class="row gx-md-5 gy-5 gx-0">
						<div class="col col-12 p-r">
							<Dropdown
								size="xs"
								className="wfc p-a"
								style="top:0; {$device.mobile ? 'right:15px' : 'right:25px'} ;"
								items={[
									{ text: 'Today', value: 1 },
									{ text: '3 days', value: 3 },
									{ text: '10 days', value: 10 },
									{ text: '30 days', value: 30 },
									{ text: '60 days', value: 60 },
								]}
								bind:selectedValue={activityDays}
								on:select={() => activity(walletAddress, activityDays)} />

							{#if activities.recent.length > 0 || activities.pending.length > 0}
								<h6 class="mb-4">Recent Activities</h6>
								<div class="d-flex flex-column gap-2">
									{#if activities.pending.length > 0}
										<Label text="Pending Transactions" />
									{/if}

									{#each activities.pending as activity}
										<PendingTransaction data={activity} {core} expand />
									{/each}

									{#if activities.recent.length > 0}
										<Label text="Recent Activity" className="mt-3" />
									{/if}

									{#each activities.recent as activity, i}
										<RecentTransaction data={activity} {core} expand className={i > 10 && !showingMore ? 'dn-i' : ''} />
									{/each}

									{#if activities.recent.length > 10 && !showingMore}
										<Button text="Show More" size="md" kind="default round btn-w1 mt-2 dAlignCenter" onClick={() => (showingMore = true)} />
									{:else}
										<Button
											text="View All Transactions"
											size="md"
											icon="graph"
											kind="default round btn-w1 mt-2 dAlignCenter"
											onClick={() => $goto(`/activity`, { id: data.address })} />
									{/if}
								</div>
							{:else}
								<h6 class="mb-4">Recent Activity</h6>
								<div class="b-r bg-default text-center p-3">
									<span class="db text-center t-i mb-2">No Recent Activity</span>
									<Button
										text="View All Transactions"
										size="md"
										className="btn-md-sm"
										icon="graph"
										kind="white round btn-w1"
										onClick={() => $goto(`/activity`, { id: data.address })} />
								</div>
							{/if}
						</div>
					</div>
				</div>
			{:catch error}
				<p style="color: red">{error.message}</p>
			{/await}
		{/if}
	</svelte:component>
{/if}

{#if $AccountsInterface.modals.HelpDeskModal.open}
	<ModalHandler
		type="helpdesk"
		taskID={1}
		componentClass="shadow-none"
		kind="crystal"
		on:close={() => core.helpClickExit()}
		bind:open={$AccountsInterface.modals.HelpDeskModal.open}
		addonData={{ transactionID: data.ID, lastError: data.lastError, balanceLastError: data.balanceLastError }} />
{/if}

{#if $AccountsInterface.modals.NFTModal.modalOpen}
	<ModalHandler
		bind:open={$AccountsInterface.modals.NFTModal.modalOpen}
		width={400}
		title="Modify Payment"
		actionText="Confirm"
		singleAction={false}
		widget
		differentiateCloseClick
		keepOpen={false}
		on:submit={() =>
			coreAccounts.modifyMinWithdrawal(
				$NFTs[$AccountsInterface.modals.NFTModal.nftIndex].id,
				$NFTs[$AccountsInterface.modals.NFTModal.nftIndex].poolMinWithdrawAmount,
				$NFTs[$AccountsInterface.modals.NFTModal.nftIndex].coinCode
			)}
		on:clickclose={() => {
			$NFTs[$AccountsInterface.modals.NFTModal.nftIndex].poolMinWithdrawAmount = coreAccounts.currentMinWithdraw;
		}}>
		<div class="d-flex justify-content-between gap-2 mb-2">
			<div class="text-muted text-start">Min. Payment</div>
			<div class="t-6 text-end">0.001 BTC</div>
		</div>
		<div class="d-flex justify-content-between gap-2 mb-4">
			<div class="text-muted text-start">Current Payment</div>
			<div class="t-6 text-end">{coreAccounts.currentMinWithdraw} {$NFTs[$AccountsInterface.modals.NFTModal.nftIndex].coinCode}</div>
		</div>

		<ToggleButton
			bind:selectedValue={$NFTs[$AccountsInterface.modals.NFTModal.nftIndex].poolMinWithdrawAmount}
			spread
			items={[
				{ text: 0.001, value: 0.001 },
				{ text: 0.01, value: 0.01 },
				{ text: 0.1, value: 0.1 },
				{ text: 1, value: 1 },
			]} />
	</ModalHandler>
{/if}

{#if $AccountsInterface.modals.modifyNFTPayments.open}
	<ModalHandler
		bind:open={$AccountsInterface.modals.modifyNFTPayments.open}
		title="Payments Account"
		actionText="Confirm"
		singleAction={false}
		widget
		width={450}
		on:submit={() => coreAccounts.saveNFTPaymentsAccount(data)}>
		<div class="d-flex flex-column gap-2 flex-wrap">
			<Dropdown
				label="Receiving Account"
				forceDefault={[{ displayNameShort: 'Automatic', id: 0 }]}
				required
				search
				placeholder="Select receiving account"
				items={$accountsIncludingSub.filter((a) => a.isTransferAllowed && !a.nftStore && !a.multiCoin && !a.isCreditAccount)}
				itemsConstructor="text:displayNameShort,value:id"
				bind:selectedValue={$AccountsInterface.modals.modifyNFTPayments.selectedID} />
		</div>
	</ModalHandler>
{/if}

<style>
	:global(.nft_c_btn svg) {
		width: 14px !important;
	}

	:global(.nft_asset img) {
		height: 40px;
	}

	.m_balanceError > div {
		word-break: break-all;
		font-size: 10px;
		max-height: 100px;
		-webkit-overflow-scrolling: touch !important;
		overflow: auto;
	}

	/* MOBILE ONLY */
	@media (max-width: 767px) {
		.m_balanceError > div {
			max-height: 160px;
		}
	}
</style>
