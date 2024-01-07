<script lang="ts">
	import PageEmpty from '../modals/PageEmpty.svelte';
	import {
		SvgIcon,
		Label,
		Button,
		WalletAddress,
		Device,
		Image,
		Grid,
		Dropdown,
		ToggleButton,
		Charts,
		ChartsMinimal,
		Link,
		ModalHandler,
		ImageGallery,
		HoverMenu,
		InView,
		Context
	} from '$lib/services/elements';
	import { device, assets } from '$lib/services/utilities/general';
	import { FormatString, round } from '$lib/services/utilities/format';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	import QrDeposit from '../Desposit/QRDeposit.svelte';
	import { Accounts, Transactions, accountActivity, NFTs, MachinesData, AccountsInterface as DashboardAccountsInterface, NFTContracts } from './services';
	import NFTType from './NFTType.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import PendingTransaction from './PendingTransaction.svelte';
	import RecentTransaction from './RecentTransaction.svelte';
	import { accountsIncludingSub, accounts } from '$lib/services/utilities/stores';
	import { fly } from 'svelte/transition';
	import { delegate, type DelegateInstance, type Props } from 'tippy.js';
	import { gotoAdvanced } from '$lib/services/utilities/urls';
	import { eAccountType } from '$lib/services/misc/types';
	import LineLoader from '../loaders/LineLoader.svelte';
	import { TransferRules } from '$lib/components/Settings/TransferRules/services';
	import { cryptoAddressValidator } from '$lib/services/utilities/format';

	export let open = false;
	export let data: iAccountView3;
	const coreAccounts = new Accounts();
	const core = new Transactions();
	const dispatch = createEventDispatcher();
	const _TransferRules = new TransferRules();

	let coins: string[] = [];
	let networks: string[] = [];

	let account: iAccountView3;

	let walletAddress = '';
	let activityDays = 3;
	let filterByCoin: string = '';
	let showingMore = false;
	let tippyIntance: DelegateInstance<Props>[] = [];
	let blockchainExternalURL = '';
	let blockchainInternalURL = '';
	let accountAddress = '';
	let balanceLastError = '';
	let accountID = -1;
	let isMounted = false;
	let allAccountsCombined: iAccountView3[] = [];

	onMount(async () => {
		allAccountsCombined = [...$accountsIncludingSub, ...$accounts];
		account = allAccountsCombined.find((a: iAccountView3) => a.id === data.id) as iAccountView3;

		if (account) {
			walletAddress = account != undefined ? account.address : '';
			blockchainExternalURL = account ? account.blockchainExternalURL : '';
			blockchainInternalURL = account ? account.blockchainInternalURL : '';
			accountAddress = account ? account.address : '';
			balanceLastError = account ? account.balanceLastError : '';
			accountID = account ? account.id : -1;

			if (account.nfts && account.nfts.length > 0) {
				tippyIntance = delegate('body', {
					target: '[data-t]',
					content: (reference: any) => {
						return reference.getAttribute('data-t');
					},
					theme: 'translucent',
					animation: false,
					interactive: false,
					allowHTML: true,
					appendTo: document.body
				});
			}

			if (account.address) {
				account.address = cryptoAddressValidator(account.address, account.coins[0]?.coinCode, account.coins[0]?.network);
			}
		}

		walletAddress = data ? data.address : account && account.address ? account.address : '';

		if (open) {
			await activity(walletAddress, activityDays);
		}

		if (account && account.coins) {
			for (let dc of account.coins) {
				coins.push(dc.coinCode);
				networks.push(dc.network);
			}
		}

		isMounted = true;
	});

	onDestroy(() => {
		open = false;
		if (tippyIntance.length > 0) {
			tippyIntance[0].destroy();
		}
	});

	let promise: Promise<iDashboardTransactions | undefined> = Promise.resolve(undefined);
	const activity = async (wallet: string, days: number, coinCode?: string) => {
		promise = core.accountDetailsGetTransactions(wallet, days, coinCode);
		showingMore = false;
	};

	const getItems = () => {
		return $accountsIncludingSub.filter((a: iAccountView3) => a.isTransferAllowed && !a.nftStore && !a.multiCoin && !a.isCreditAccount && a.type !== eAccountType.InterestWalet);
	};
</script>

{#if isMounted && open && account}
	<svelte:component
		this={PageEmpty}
		{open}
		width={$NFTs.length > 0 ? 900 : 850}
		kind="crystal"
		centerAlign={false}
		hideContent={account.nfts && account.nfts.length > 0 ? true : undefined}
		onMountURLParameter={{ aid: account.id }}
		onDestroyURLParameter={{ aid: account.id }}
		{...$$restProps}
		mobileBarTitle={account.nftStore ? account.displayName : undefined}
		on:close={() => {
			dispatch('close');
			open = false;
		}}
	>
		<div slot="subtitle" class="">
			<div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
				<div class="d-flex ai-c jc-between gap-1 w100">
					<div class="d-flex ai-c jc-s justify-content-md-start gap-4 flex-column flex-md-row w100 p-4 p-md-0">
						{#if account.typeAccount != 'debitcard' && account.typeAccount != 'bankconnector' && account.typeAccount != 'apiconnector' && !account.nftStore && !account.multiCoin}
							{#if account.isDepositAllowed}
								<div class="d-flex flex-column ai-c {$device.desktop ? 'bg-white p-3 b-r ss maxW_2' : 'mz8'}">
									<QrDeposit
										address={account.address}
										coinCode={account.coins[0]?.coinCode}
										network={account.coins[0]?.network}
										size={$device.mobile ? '80' : '150'}
										title={account.name}
										text="Deposit {coins.join(', ')} only!"
									/>
									<span class="fs80 text-center w90 nowrap">
										Deposit <span class="t-6">
											{coins.join(', ')}
										</span>
										only!
									</span>
								</div>
							{/if}
						{/if}
						<div class="mw100 {$device.mobile ? 'd-flex flex-column ai-c gap-1' : 'gap-1 jc-s'}">
							{#if !account.nftStore || $device.desktop}
								<h5 class="mb-1">{account.displayName}</h5>
							{/if}

							<div class="d-flex flex-column gap-1 mai-c">
								{#if !account.nftStore && !account.multiCoin}
									{#if account.isDepositAllowed && account.typeAccount != 'debitcard' && account.typeAccount != 'bankconnector' && account.typeAccount != 'apiconnector'}
										<WalletAddress address={account.address} coinCode={account.coins[0]?.coinCode} network={account.coins[0]?.network} className="mb-2" />
									{/if}
									<span class="d-flex gap-2 ai-c">
										{#if account.typeAccount == 'apiconnector'}
											<span class="fs90 text-muted">{coins.join(', ')}</span>
										{:else if account.coins.length > 1}
											<span class="d-flex gap-2 ai-c">
												<span class="fs90 text-muted">Asset:</span>
												{coins.join(', ')}
											</span>
										{:else}
											<span class="d-flex gap-2 ai-c">
												<span class="fs90 text-muted">Asset:</span>
												<SvgIcon coinCode={account.coins[0].coinCodeDisplay} size={18} />
											</span>
										{/if}
									</span>
									<span class="d-flex gap-2 ai-c">
										<span class="fs90 text-muted jc-c">Network:</span>
										{networks.join(', ')}
									</span>
									<span class="d-flex gap-2 ai-c">
										<span class="fs90 text-muted jc-c">Fiat Balance:</span>
										<span class="t-6">{FormatString.Currency(account.balanceFiat)}</span>
									</span>
									{#if account.balanceFiat}
										<span class="d-flex gap-2 ai-c">
											<span class="fs90 text-muted jc-c">Coin Price:</span>
											<span class="t-6">1 {account.coins[0].coinCodeDisplay} = ~{FormatString.Currency(account.balanceFiat / account.coins[0].balanceCoin)}</span>
										</span>
									{/if}
									{#if !account.coins.length}
										<span class="d-flex gap-2 ai-c">
											<span class="fs90 text-muted jc-c">Coin Balance:</span>
											<span class="t-6">{account.coins[0].balanceCoin} {account.coins[0].coinCodeDisplay}</span>
										</span>
									{/if}

									{#if $DashboardAccountsInterface.objects.machinesPendingBalances && $DashboardAccountsInterface.objects.machinesPendingBalances[account.coins[0].coinCode]}
										<span class="d-flex gap-2 ai-c">
											<span class="fs90 text-muted jc-c">Pending Balance:</span>
											<span class="t-6">
												{FormatString.Currency($DashboardAccountsInterface.objects.machinesPendingBalances[account.coins[0].coinCode].pendingBalanceFiat)}
												<span class="fs80 lh-1">{$DashboardAccountsInterface.objects.machinesPendingBalances[account.coins[0].coinCode].pendingBalance} {account.coins[0].coinCode}</span>
											</span>
										</span>
									{/if}

									{#if account.transferRules?.length}
										<span class="d-flex gap-2 ai-c c-p">
											<span class="fs90 text-muted jc-c">Auto Transfer:</span>
											<span class="t-6 lh-1 bbLink" on:click={() => _TransferRules.viewRules(account)}>
												<SvgIcon icon="forward" className="text-success me-1" size={18} />{account.transferRules.length} Active Rule{account.transferRules.length > 1 ? 's' : ''}</span
											>
										</span>
									{/if}

									<!-- {#if account.forwardToGroupID}
										<span class="d-flex gap-2 ai-c c-p" on:click={() => appSettings(account.appID)} on:keyup={() => appSettings(account.appID)}>
											<span class="fs90 text-muted jc-c">Forwarded To:</span>
											<span class="t-6"><SvgIcon icon="forward" className="text-success me-1" size={16} />{$ForwardToGroupName}</span>
										</span>
									{:else if !account.forwardToGroupID && (account.type == eAccountType.IncomeWallet || account.type == eAccountType.StorageWallet)}
										<Button
											text="Set Auto-Forward"
											disabled
											tip="Temporarily Disabled"
											icon="forward"
											size="xxs"
											kind="default"
											className="round mt-2 das-s"
											iconClass="text-success"
											onClick={() => appSettings(account.appID)}
										/> 
									 {/if} -->
								{/if}
							</div>
						</div>
					</div>
				</div>
				<div class="d-flex jc-c flex-column gap-2 px-4 p-md-0 px-md-0">
					{#if !account.nftStore && !account.multiCoin}
						{#if account && account.typeAccount != 'apiconnector'}
							<Button text="Account Activity" size="sm" className="btn-md-sm" icon="graph" kind="default round btn-w1" onClick={() => (account ? accountActivity(account) : undefined)} />
						{/if}
						{#if account.typeAccount != 'debitcard' && account.typeAccount != 'bankconnector' && account.typeAccount != 'apiconnector'}
							{#if account.isBB}
								<Button text="Internal Blockchain" size="sm" className="btn-md-sm" icon="cube" kind="default round btn-w1" onClick={() => window.open(blockchainInternalURL, '_blank')} />
							{/if}
							{#if blockchainExternalURL}
								<Button
									text="{account.isBB ? 'External ' : 'View '}Blockchain"
									size="sm"
									className="btn-md-sm"
									kind="default round btn-w1"
									icon="cube"
									onClick={() => window.open(blockchainExternalURL, '_blank')}
								/>
							{/if}
						{/if}
						{#if account.typeAccount == 'debitcard'}
							<Button text="Fund Card" size="sm" className="btn-md-sm" icon="graph" kind="default round btn-w1" onClick={() => gotoAdvanced('/transfer')} />
						{/if}
						{#if !account.transferRules || !account.transferRules?.length}
							<Button text="Set Auto Transfer" icon="forward" size="sm" kind="default" className="round btn-w1" iconClass="text-success" onClick={() => _TransferRules.newTransferRule(account)} />
						{/if}
					{/if}
				</div>
			</div>

			{#if account.balanceLastError}
				<div class="m_balanceError bg-white p-3 shadow-ticket b-r mt-3">
					<div class="d-flex flex-row jc-between ai-c mb-3">
						<h6 class="m0 p0"><SvgIcon icon="warning-red" size={14} /> Balance Error</h6>
						<Button kind="danger round" size="xs" text="Help" icon="helpdesk" onClick={() => ($DashboardAccountsInterface.modals.HelpDeskModal.open = true)} />
					</div>
					<div class="db w100">
						{account.balanceLastError}
					</div>
				</div>
			{/if}

			<!-- NFT COLLECTION -->

			{#if $NFTs.length > 0}
				<div class="nftCollection mt-4 {$device.mobile ? '' : 'p-4'} p-md-0 mb-4">
					<div class="d-flex flex-row justify-content-center justify-content-md-between">
						<h6 class="m0 p0">Mining Machines</h6>
					</div>

					<div class="d-flex flex-column flex-md-row jc-between mb-4">
						<div class="d-flex justify-content-center justify-content-md-start">
							{#if account.transferRules?.length}
								<span class="d-flex gap-2 ai-c c-p">
									<span class="fs90 text-muted jc-c">Auto Transfer:</span>
									<span class="t-6 lh-1 bbLink" on:click={() => _TransferRules.viewRules(account)}>
										<SvgIcon icon="forward" className="text-success me-1" size={18} />{account.transferRules.length} Active Rule{account.transferRules.length > 1 ? 's' : ''}</span
									>
								</span>
							{/if}
						</div>
						<!-- <Button text="Set Auto Transfer" icon="forward" size="sm" kind="default" className="round btn-w1" iconClass="text-success" onClick={() => _TransferRules.newTransferRule(account)} /> -->
					</div>

					<Grid kind="minimal" flex={true} className="mb-0" componentClass="tlf">
						<Device type="desktop,tablet">
							<div class="g-h">
								<div class="g-c w15 nowrap">Type</div>
								<div class="g-c flex-2">Name</div>
								<div class="g-c jc-c">Ownership</div>
								<div class="g-c jc-c">QTY</div>
								<div class="g-c jc-c">Active Miners</div>
								<!-- <div class="g-c text-center ai-c jc-c">Payments</div> -->
								<div class="g-c text-center flex-12" />
							</div>
						</Device>
						{#each $NFTs as nft, i}
							<div in:fly={{ duration: 500, y: 100 }} class="g-r flex-wrap mp0 nft_machine_row mb-4 mmb-4">
								{#if !$device.mobile}
									<div class="g-c ai-c"><NFTType type={nft.nftType} /></div>
								{/if}
								<div class="g-c flex-2 ai-c jc-s fs90 mps-3 mpt-3 mor1 mfs110 mt-6">{nft.name}</div>
								{#if $device.mobile}
									<div class="flex-break" />
								{/if}
								<div class="g-c ai-c jc-c mps-3 mfs80 mpe-1">
									{#if $device.mobile}
										<span class="text-muted">Ownership:</span>
									{/if}
									{nft.owners[0].ownershipPercent}%
								</div>
								<div class="g-c ai-c jc-c mfs80 mpe-1">
									{#if $device.mobile}
										<span class="text-muted">QTY:</span>
									{/if}
									{$MachinesData[i]?.assetsCount}
								</div>
								<div class="g-c ai-c jc-c mfs80">
									{#if $device.mobile}
										<span class="text-muted">Active Miners:</span>
									{/if}
									{$MachinesData.length > 0 ? $MachinesData[i].LatestActiveMiners : '--'}
								</div>
								{#if $device.mobile}
									<div class="flex-break" />
								{/if}
								<!-- <div class="g-c ai-c jc-c mfs80">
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
								<div class="g-c ai-c flex-12 nft_contract_btn mps-3 mpt-3 p-r z3">
									<HoverMenu
										click
										beforeOpen={async () => coreAccounts.getNFTContracts(nft)}
										items={$NFTContracts[nft.id] || []}
										itemsConstructor="text:name,value:id"
										on:select={(e) => coreAccounts.getNFTContract(nft, e.detail.selectedValue)}
										title="Contracts"
									>
										<svelte:fragment slot="trigger">
											<Button icon="pdf" iconSize={20} size="xs" kind="default" className="round nft_c_btn" text="Contracts" />
										</svelte:fragment>
										<!-- <svelte:fragment slot="menu">
											<Button icon="pdf" iconSize={20} size="xs" kind="default" className="round nft_c_btn" text="Contracts" onClick={() => core.getNFTContract(nft)} />
										</svelte:fragment> -->
									</HoverMenu>
									<Context items={[{ text: 'Change Hosting Payments Wallet', onClick: () => coreAccounts.modifyNFTPaymentsAccount(nft, account) }]} size="xs" />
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
											<div class="d-flex ai-c jc-between gap-3 gap-md-1 mb-3 mt-3 mt-md-0">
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
														{ text: 'Daily', value: 2, icon: 'graph' }
													]}
													bind:selectedValue={$MachinesData[i].type}
													on:select={() => coreAccounts.machineResolution(nft.id, $MachinesData[i].type, i)}
												/>

												{#if $MachinesData[i].poolURL}
													<Button text="Pool" kind="default round {$device.mobile ? 'btn-w1' : ''}" size="sm" onClick={() => window.open($MachinesData[i].poolURL, '_blank')} />
												{/if}
											</div>

											{#key $MachinesData[i]}
												<div class="row {$device.mobile ? 'g-1' : 'g-3'}" style={$device.mobile ? 'zoom:0.65' : ''}>
													<div class="col col-6 col-md-6">
														<Label text="Active Units" />
														<Charts categories={$MachinesData[i].categories} series={$MachinesData[i].activeMinerData} height={210} title="" />
													</div>
													<div class="col col-6 col-md-6">
														<Label text="Hash Rate in {$MachinesData[i].hashratePresentation}H" />

														<Charts categories={$MachinesData[i].categories} series={$MachinesData[i].hashrateData} height={210} title="" />
													</div>
												</div>
											{/key}
										</div>
									{/if}

									{#if $NFTs && $NFTs[i] && $NFTs[i].expand}
										<div in:fly={{ y: -50, duration: 200 }} class="d-flex flex-column w100 gap-2">
											{#each nft.assets as asset, assetIndex}
												<InView let:isInView>
													<div class="nft_asset bg-white ss b-r p-3">
														<div class="row g-2">
															<div class="col-12 col-md-7">
																<div class="d-flex flex-row gap-2 ai-c">
																	<div class="p-r">
																		{#if asset.images && asset.images.length > 0 && isInView}
																			<ImageGallery
																				images={asset.images}
																				pathPrefix="/asset/"
																				itemsConstructor="image:filename"
																				dynamicGallery={true}
																				className=""
																				buttonText=""
																				buttonIcon="image-full"
																				buttonIconSize={24}
																				buttonClass="btn-circle"
																			/>
																		{:else if isInView}
																			<Image src="{assets}/content/icons/app/miner.png" />
																		{/if}
																	</div>
																	<div class="d-flex flex-column gap-1">
																		<span class="t-6 fs100 lh-1">{asset.name}</span>
																		<span class="fs90 lh-1 db w100 nowrap">
																			<span class="text-muted-light ns t-6">S/N:</span>
																			{asset.serialNumber}
																		</span>
																	</div>
																</div>
															</div>

															{#if $MachinesData[i] && $MachinesData[i].workers && $MachinesData[i].workers.length > 0}
																<div class="col-12 col-md-5 d-flex ai-c">
																	<div class="d-flex flex-row gap-2 ai-c jc-between justify-content-md-end ms-auto">
																		<div class="d-flex flex-row gap-4">
																			<div class="d-flex flex-column">
																				<Label text="Current Hash Rate" className="mb-0 nowrap" />
																				<span class="fs90 lh-1 nowrap">
																					<span class="fs120 lh-1">~</span>
																					{round($MachinesData[i].workers[assetIndex].hourHashrate, 3)}
																					{$MachinesData[i].hashratePresentation}H
																				</span>
																			</div>
																			<div class="d-flex flex-column">
																				<Label text="Power&nbsp;&nbsp;&nbsp;&nbsp;" className="mb-0 nowrap" />
																				<span class="fs90 lh-1 nowrap">{asset.power} kW</span>
																			</div>
																			<div class="d-flex flex-column">
																				{#if isInView}
																					<ChartsMinimal
																						chartPadding={0}
																						height={40}
																						width={60}
																						lineSmooth={0}
																						categories={$MachinesData[i].workers[assetIndex].hashrateLabels}
																						series={$MachinesData[i].workers[assetIndex].hashrateValues}
																					/>
																				{/if}
																			</div>
																		</div>

																		{#if isInView}
																			<div class="d-flex flex-column jc-c ai-c" style="min-width:42px">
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
																						<Link text="Support" className="fs70" onClick={() => core.helpClick(asset, 'Machine is running partially', 'Repairs')} />
																					{/if}
																				{:else if $MachinesData[i].workers[assetIndex].active == 3}
																					{#if asset.tasksCount > 0}
																						<SvgIcon size={18} icon="screwdriver" className="text-warning" data-tip="Solving problem" />
																						<Link text="Status" className="fs70" onClick={() => core.helpClick(asset, '', 'view')} />
																					{:else}
																						<SvgIcon size={24} icon="warning-black" className="text-warning" data-tip="Machine is running - interruption detected" />
																						<Link text="Support" className="fs70" onClick={() => core.helpClick(asset, 'Machine is running - interruption detected', 'Repairs')} />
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
																		{/if}
																		<!-- <div class="d-flex flex-column jc-c ai-c" style="min-width:42px">
																			<SvgIcon icon="warning-red" data-tip="Machine is down" />
																			<Link text="Support" className="fs70" />
																		</div> -->
																	</div>
																</div>
															{/if}
														</div>
													</div>
												</InView>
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
											onClick={() => coreAccounts.expandMachines(i)}
										/>
									</div>
								</div>
							</div>
						{/each}
					</Grid>
				</div>
			{/if}
		</div>

		{#if !account.nftStore}
			{#await promise}
				<ActivityLoader height="160" />
			{:then activities}
				<div class="recent">
					<div class="row gx-md-5 gy-5 gx-0">
						<div class="col col-12 p-r">
							<div class="d-flex flex-row ai-c jc-between mb-2">
								<h6 class="mb0 pb0">Recent Activity</h6>

								<div class="d-flex ms-auto gap-2">
									{#if account?.coins?.length > 1}
										<Dropdown
											size="md"
											className="wfc"
											style="top:0; {$device.mobile ? 'right:15px' : 'right:25px'} ;"
											forceDefault={[{ coinCodeDisplay: 'All', coinCode: '' }]}
											items={account.coins}
											itemsConstructor="text:coinCodeDisplay,value:coinCode"
											bind:selectedValue={filterByCoin}
											on:select={() => activity(walletAddress, activityDays, filterByCoin)}
										/>
									{/if}

									<Dropdown
										size="md"
										className="wfc"
										style="top:0; {$device.mobile ? 'right:15px' : 'right:25px'} ;"
										items={[
											{ text: 'Today', value: 1 },
											{ text: '3 days', value: 3 },
											{ text: '10 days', value: 10 },
											{ text: '30 days', value: 30 },
											{ text: '60 days', value: 60 }
										]}
										bind:selectedValue={activityDays}
										on:select={() => activity(walletAddress, activityDays)}
									/>
								</div>
							</div>

							{#if activities && (activities.recent?.length > 0 || activities.pending.length > 0)}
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
										<Button text="Show More" size="sm" kind="default round btn-w1 mt-2 dAlignCenter" onClick={() => (showingMore = true)} />
									{:else}
										<Button text="View All Transactions" size="md" icon="graph" kind="default round btn-w1 mt-2 dAlignCenter" onClick={() => gotoAdvanced(`/activity`, { id: accountAddress })} />
									{/if}
								</div>
							{:else}
								<div class="b-r bg-default text-center p-3">
									<span class="db text-center t-i mb-2">No Recent Activity</span>
									<Button text="View All Transactions" size="md" className="btn-md-sm" icon="graph" kind="white round btn-w1" onClick={() => gotoAdvanced(`/activity`, { id: accountAddress })} />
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

{#if $DashboardAccountsInterface.modals.HelpDeskModal.open}
	<ModalHandler
		type="helpdesk"
		taskID={1}
		componentClass="shadow-none"
		kind="crystal"
		on:close={() => core.helpClickExit()}
		bind:open={$DashboardAccountsInterface.modals.HelpDeskModal.open}
		addonData={{ transactionID: accountID, lastError: 'data.lastError', balanceLastError: balanceLastError }}
	/>
{/if}

{#if $DashboardAccountsInterface.modals.NFTModal.modalOpen}
	<ModalHandler
		bind:open={$DashboardAccountsInterface.modals.NFTModal.modalOpen}
		width={400}
		title="Modify Payment"
		actionText="Confirm"
		singleAction={false}
		widget
		differentiateCloseClick
		keepOpen={false}
		on:submit={() =>
			coreAccounts.modifyMinWithdrawal(
				$NFTs[$DashboardAccountsInterface.modals.NFTModal.nftIndex].id,
				$NFTs[$DashboardAccountsInterface.modals.NFTModal.nftIndex].poolMinWithdrawAmount,
				$NFTs[$DashboardAccountsInterface.modals.NFTModal.nftIndex].coinCode
			)}
		on:clickclose={() => {
			$NFTs[$DashboardAccountsInterface.modals.NFTModal.nftIndex].poolMinWithdrawAmount = coreAccounts.currentMinWithdraw;
		}}
	>
		<div class="d-flex jc-between gap-2 mb-2">
			<div class="text-muted text-start">Min. Payment</div>
			<div class="t-6 text-end">0.001 BTC</div>
		</div>
		<div class="d-flex jc-between gap-2 mb-4">
			<div class="text-muted text-start">Current Payment</div>
			<div class="t-6 text-end">{coreAccounts.currentMinWithdraw} {$NFTs[$DashboardAccountsInterface.modals.NFTModal.nftIndex].coinCode}</div>
		</div>

		<ToggleButton
			bind:selectedValue={$NFTs[$DashboardAccountsInterface.modals.NFTModal.nftIndex].poolMinWithdrawAmount}
			spread
			items={[
				{ text: 0.001, value: 0.001 },
				{ text: 0.01, value: 0.01 },
				{ text: 0.1, value: 0.1 },
				{ text: 1, value: 1 }
			]}
		/>
	</ModalHandler>
{/if}

{#if $DashboardAccountsInterface.modals.modifyNFTPayments.open}
	<ModalHandler
		bind:open={$DashboardAccountsInterface.modals.modifyNFTPayments.open}
		title="Hosting Payments Wallet"
		actionText="Confirm"
		singleAction={false}
		widget
		width={500}
		on:submit={() => coreAccounts.saveNFTPaymentsAccount(account)}
	>
		<div class="d-flex flex-column gap-2 flex-wrap mb-3">
			<Dropdown
				label="Paying Wallet"
				forceDefault={[{ displayNameShort: 'Automatic', id: 0 }]}
				required
				search
				placeholder="Select paying wallet"
				items={getItems()}
				itemsConstructor="text:displayNameShort,value:id"
				bind:selectedValue={$DashboardAccountsInterface.modals.modifyNFTPayments.selectedID}
			/>
		</div>

		{#if $DashboardAccountsInterface.modals.modifyNFTPayments.message && $DashboardAccountsInterface.modals.modifyNFTPayments.selectedID === 0}
			<div class="d-flex flex-column gap-1 jc-c ai-c text-center">
				<SvgIcon icon="warning-black" className="text-warning" size={24} />
				{$DashboardAccountsInterface.modals.modifyNFTPayments.message}
			</div>
		{/if}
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
