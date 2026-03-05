<script lang="ts">
	import { eAccountType, eNftContractTypeResolution } from '$lib/services/misc/types';
	import { fly } from 'svelte/transition';
	import { delegate, type DelegateInstance, type Props } from 'tippy.js';
	import { device, assets, isProduction } from '$lib/services/utilities/general';
	import { FormatString, round } from '$lib/services/utilities/format';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Accounts, Transactions, NFTs, MachinesData, AccountsInterface as DashboardAccountsInterface, NFTContracts, GasReplenishWalletModifyInterface, GasReplenishWalletModify } from './services';
	import { TransactionDetailsInterface } from '$lib/components/Transactions/services';
	import { TransferRules } from '$lib/components/Settings/TransferRules/services';
	import { cryptoAddressValidator } from '$lib/services/utilities/format';
	import { accountsIncludingSub, accounts, accountsTokens, accountsWithBalance, subAccountsWithBalance, accountInformation } from '$lib/services/utilities/stores';
	import { gotoAdvanced } from '$lib/services/utilities/urls';
	import { accountEdit } from '$lib/components/Accounts/services';
	import { MPCKeyValidationStore } from '$lib/components/MPC/services';
	import { goto } from '$app/navigation';

	import NFTType from './NFTType.svelte';
	import PageEmpty from '../modals/PageEmpty.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import WalletAddress from '$lib/components/elements/WalletAddress.svelte';
	import Grid from '$lib/components/elements/DataGrid/Grid.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import Charts from '$lib/components/elements/Charts.svelte';
	import ChartsMinimal from '$lib/components/elements/ChartsMinimal.svelte';
	import Link from '$lib/components/elements/Link.svelte';
	import ModalHandler from '$lib/components/modals/ModalHandler.svelte';
	import ImageGallery from '$lib/components/elements/ImageGallery.svelte';
	import HoverMenu from '$lib/components/elements/HoverMenu.svelte';
	import InView from '$lib/components/elements/InView.svelte';
	import Context from '$lib/components/elements/Context.svelte';
	import Currency from '$lib/components/elements/Currency.svelte';
	import Search from '$lib/components/elements/Search.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import PendingTransaction from './PendingTransaction.svelte';
	import RecentTransaction from './RecentTransaction.svelte';
	import DeFiBadge from './components/DeFiBadge.svelte';
	import BBBadge from './components/BBBadge.svelte';
	import AppBalance from './AppBalance.svelte';
	import ColdBadge from './components/ColdBadge.svelte';
	import GasBadge from './components/GasBadge.svelte';
	import StakeBadge from './components/StakeBadge.svelte';
	import ContentLoader from '$lib/components/loaders/ContentLoader.svelte';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	import { Modal } from '$services/elements';

	export let open = false;
	export let data: iAccountView3;
	const coreAccounts = new Accounts();
	const core = new Transactions();
	const coreGasReplenishWalletModify = new GasReplenishWalletModify();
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

	$: allAccountsCombined = [] as iAccountView3[];
	$: singleAssetWallet = account?.multiCoin ? false : true;
	$: if ($accountsIncludingSub && isMounted) {
		handleAccounts();
	}

	onMount(async () => {
		isMounted = true;
	});

	onDestroy(() => {
		open = false;
		if (tippyIntance.length > 0) {
			tippyIntance[0].destroy();
		}
	});

	const handleAccounts = async () => {
		allAccountsCombined = [...$accountsIncludingSub, ...$accounts];
		account = allAccountsCombined.find((a: iAccountView3) => a.id === data.id) as iAccountView3;
		if (account) {
			walletAddress = account != undefined ? account.address : '';
			blockchainExternalURL = account ? account.blockchainExternalURL : '';
			blockchainInternalURL = account ? account.blockchainInternalURL : '';
			accountAddress = account ? account.address : '';
			balanceLastError = account ? account.balanceLastError : '';
			accountID = account ? account.id : -1;

			filterByCoin = account.coins[0]?.coinCode;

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

			singleAssetWallet = account.multiCoin ? false : true;

			if (open) {
				await activity(walletAddress, activityDays, filterByCoin);
			}
		}

		walletAddress = data ? data.address : account && account.address ? account.address : '';

		if (account && account.coins) {
			for (let dc of account.coins) {
				coins.push(dc.coinCode);
				networks.push(dc.network);
			}
		}
	};

	let promise: Promise<iDashboardTransactions | undefined> = Promise.resolve(undefined);
	const activity = async (wallet: string, days: number, coinCode?: string) => {
		if ($permissions.activity || $permissions.payment) {
			promise = core.accountDetailsGetTransactions(wallet, days, coinCode);
			showingMore = false;
		}
	};

	const getItems = () => {
		return $accountsIncludingSub.filter(
			(a: iAccountView3) => a.isTransferAllowed && (!a.nftStore || (a.nftStore && !a.bbWallet)) && !a.multiCoin && !a.isCreditAccount && a.type !== eAccountType.InterestWalet
		);
	};

	const handleActivityCoinFilter = () => {
		// filterByCoin = account?.coins[0]?.coinCode;
		activity(walletAddress, activityDays, filterByCoin);
	};

	const handleMPCKeyTest = async (account: iAccountView3) => {
		await $MPCKeyValidationStore.init(account);
	};

	const handleTransfer = async () => {
		await coreAccounts.detailsClose();
		$TransactionDetailsInterface.open = false;
		await coreAccounts.transferFromAccount(account.id);
	};
</script>

{#if isMounted && open && account}
	<svelte:component
		this={Modal}
		{open}
		width={$NFTs.length > 0 ? 1100 : 950}
		kind={$device.desktop ? 'crystal' : 'crystal-clear'}
		message={$device.desktop}
		centerAlign={true}
		hideCloseButton
		onMountURLParameter={{ aid: account.id.toString() }}
		onDestroyURLParameter={{ aid: account.id.toString() }}
		componentClass="b-r shadow-ticket"
		contentClass="m0 shadow_n p-0 lg:p-4"
		allowFootSlot={true}
		actionText={singleAssetWallet && !$device.desktop ? 'Transfer / Pay' : undefined}
		mobileBarActionIcon={singleAssetWallet && !$device.desktop ? 'pencil-square-o' : undefined}
		mobileBarActionCallback={singleAssetWallet && !$device.desktop ? () => accountEdit(account) : undefined}
		on:submit={singleAssetWallet && !$device.desktop ? handleTransfer : undefined}
		{...$$restProps}
		mobileBarTitle={account.displayName}
		on:close={() => {
			dispatch('close');
			open = false;
		}}
	>
		<div>
			<div class="z3 relative p-3 md:p-0 {$device.desktop ? '' : ''}">
				<div class="flex flex-col">
					{#if $device.desktop || singleAssetWallet}
						<div class="bb-1 mb-1 flex flex-col items-center gap-2 p-4 lg:flex-row">
							<div class="flex flex-col">
								<div class="flex shrink-0 flex-col items-center gap-2 md:flex-row md:items-start">
									{#if singleAssetWallet && account.type !== eAccountType.DebitCard && account.typeAccount != 'bankconnector' && account.typeAccount != 'apiconnector'}
										<span>
											<SvgIcon coinCode={account?.coins[0]?.coinCodeDisplay} showCoinCode={false} className="mt-1 pt-1" size={$device.desktop ? 32 : 42} />
										</span>
									{/if}
									<div class="flex flex-col items-center gap-1 md:items-start lg:gap-0">
										<h5 class="m0 p0 mfs110">{account.displayName}</h5>

										{#if singleAssetWallet}
											{#if account.typeAccount != 'debitcard' && account.typeAccount != 'bankconnector' && account.typeAccount != 'apiconnector'}
												<div class="flex items-center justify-start gap-2">
													<WalletAddress address={account.address} coinCode={account.coins[0]?.coinCode} network={account.coins[0]?.network} />
													{#if account.autoReplenish || account.isBB || account.coldStorageID}
														<span class="ms-1 flex gap-1">
															{#if account.autoReplenish}
																<DeFiBadge className="bg-default lh-sm px-1 py-0 fs70 " --top="0" />
															{/if}
															{#if account.isBB}
																<BBBadge className="bg-default lh-sm px-1 py-0 fs70 " />
															{/if}
															{#if account.investBalance}
																<StakeBadge />
															{/if}
															{#if account.coldStorageID}
																<ColdBadge --top="0px" {account} allowShowKey={false} />
															{/if}
														</span>
													{/if}
												</div>
											{/if}
										{/if}
										{#if account.coldStorageID}
											<span class="lh-1 fs80 t-4 bg-primary-light br-100 b-l b-t b-b b-1 b-primary inline-flex items-center justify-center gap-1 ps-2 {$device.desktop ? 'mt-1 ' : 'mt-2 px-1 py-1'}">
												<span class="me-1 flex items-center justify-center gap-1">
													<SvgIcon icon="key" size={10} className="text-default" />
													<span class="t-5 fs90 text-uppercase text-default"> MPC Key ID: </span>
													<span class="t-6 text-primary">
														{account.id}-{account.name}
													</span>
												</span>
												<Context
													kind="transparent"
													round={true}
													size={16}
													iconSize={13}
													sizeY={18}
													sizeX={24}
													items={[{ text: 'Validate MPC Key', value: 'test', onClick: () => handleMPCKeyTest(account) }]}
												/>
											</span>
										{/if}
									</div>
								</div>
							</div>

							<div class="flex gap-2 {$device.desktop ? 'ms-auto' : 'mt-3'}">
								{#if account.coins.length}
									<span class="flex flex-col items-center gap-2 md:gap-1 lg:items-end">
										{#if !account.subAccount}
											<!-- <span class="fs80 t-4 lh-1 text-neutral">Available Balance</span> -->
											<Currency
												className="fs130 mfs150 t-6 lh-1"
												amount={$accountsWithBalance?.[account.id]?.coins[0]?.balanceCoin}
												coinCode={$accountsWithBalance?.[account.id]?.coins[0]?.coinCodeDisplay}
												forceCoinCode
											/>
											<Currency approximateAmont className="fs100 mfs110 t-4 lh-1" amount={$accountsWithBalance?.[account.id]?.balanceFiat} />
										{:else if account.subAccount}
											<Currency
												className="fs130 t-6 lh-1"
												amount={$subAccountsWithBalance?.[account.id]?.coins[0]?.balanceCoin}
												coinCode={$subAccountsWithBalance?.[account.id]?.coins[0]?.coinCodeDisplay}
												forceCoinCode
											/>
											<Currency approximateAmont className="fs100 t-4 lh-1" amount={$subAccountsWithBalance?.[account.id]?.balanceFiat} />
										{:else}
											<ContentLoader width={90} height={20} />
										{/if}
										<!-- <span class="t-6">{account.coins[0].balanceCoin} {account.coins[0].coinCodeDisplay}</span> -->
									</span>
								{/if}
							</div>
						</div>
					{/if}
					{#if singleAssetWallet && account?.coins[0]}
						<div class="flex flex-col p-4 lg:flex-row">
							<div class="flex flex-row justify-center lg:flex-col lg:justify-start">
								<table class="fs90 walletTable lh-md">
									<tr>
										<td class="text-uppercase t-6 fs85">Network:</td>
										<td>{account.coins[0].network}</td>
									</tr>
									{#if account.balanceFiat}
										<tr>
											<td class="text-uppercase t-6 fs85">Coin Price:</td>
											<td>1 {account.coins[0].coinCodeDisplay} = ~{FormatString.Currency(account.balanceFiat / account.coins[0].balanceCoin)}</td>
										</tr>
									{/if}

									<tr>
										<td class="text-uppercase t-6 fs85">Fiat Value:</td>
										<td>
											<Currency approximateAmont className="t-6" amount={$accountsWithBalance?.[account.id]?.balanceFiat} />

											<!-- <Currency
												className="t-6"
												amount={$accountsWithBalance?.[account.id]?.coins[0]?.balanceCoin}
												coinCode={$accountsWithBalance?.[account.id]?.coins[0]?.coinCodeDisplay}
												forceCoinCode
											/> -->
										</td>
									</tr>
									{#if account?.investBalance}
										<tr>
											<td class="text-uppercase t-6 fs85" style="vertical-align: top; padding-top: 2px;">Stake Value:</td>
											<td>
												<div class="flex flex-col items-start">
													<Currency className="t-6 lh-md" approximateAmont amount={account?.investBalance} />
													<span class="t-4 fs85 lh-sm text-neutral">Estimated value of active staking positions</span>
													<!-- <span class="t-4 fs85 lh-md bbLink">View Stakings</span> -->
													<!-- <Button
														text="View"
														kind="default"
														size={20}
														className="ms-1 px-1 py-0 fs80 t-6 minW5"
														icon="arrow-right"
														iconAlign="right"
														iconSize={4}
														onClick={() => {
															open = false;
															setTimeout(() => {
																gotoAdvanced('/earn');
															}, 200);
														}}
													/> -->
												</div>
											</td>
										</tr>
									{/if}

									{#if $DashboardAccountsInterface.objects.machinesPendingBalances && $DashboardAccountsInterface.objects.machinesPendingBalances[account.coins[0].coinCode]}
										<tr>
											<td class="text-uppercase t-6 fs85">Pending Balance:</td>
											<td>
												{FormatString.Currency($DashboardAccountsInterface.objects.machinesPendingBalances[account.coins[0].coinCode].pendingBalanceFiat)}
												<span class="fs80 lh-1">{$DashboardAccountsInterface.objects.machinesPendingBalances[account.coins[0].coinCode].pendingBalance} {account.coins[0].coinCode}</span>
											</td>
										</tr>
									{/if}

									<tr>
										<td class="text-uppercase t-6 fs85">Auto Transfer:</td>
										{#if account.transferRules?.length}
											<td class="">
												<span
													class="t-6 lh-1 bbLink flex items-center justify-start"
													on:click={() => _TransferRules.viewRules(account)}
													on:keyup={(e) => e.key === 'Enter' && _TransferRules.viewRules(account)}
													role="button"
													tabindex="0"
												>
													<SvgIcon
														icon="forward"
														className="{account.transferRules.filter((i) => i.isPause === true || String(i.approveDate).startsWith('000')).length === account.transferRules.length
															? 'text-muted'
															: 'text-success'} me-1"
														size={12}
													/>{account.transferRules.length} Rule{account.transferRules.length > 1 ? 's' : ''}
													{account.transferRules.filter((i) => i.isPause === true || String(i.approveDate).startsWith('000')).length === account.transferRules.length ? '(Paused)' : ''}</span
												>
											</td>
										{/if}
										{#if !account.transferRules || !account.transferRules?.length}
											<td>
												<span
													class="c-p flex items-center"
													on:click={() => _TransferRules.newTransferRule(account)}
													role="button"
													tabindex="0"
													on:keyup={(e) => e.key === 'Enter' && _TransferRules.newTransferRule(account)}
												>
													<SvgIcon icon="forward" className="text-success me-1" size={14} />
													Add Auto Transfer Rule
												</span>
											</td>
										{/if}
									</tr>

									{#if account.gasReplenishPossible}
										<!-- {#if account.gasReplenishAppID !== 0} -->
										<tr>
											<td class="text-uppercase t-6 fs85 pt-3">Gas Balance:</td>
											<td class="pt-3">
												<GasBadge appID={account.appID} showAll />
											</td>
										</tr>
										<!-- {/if} -->
										<tr>
											<td class="text-uppercase t-6 fs85">Replenish Source:</td>
											<td>
												<div class="flex items-center gap-2">
													<span class="fs90">
														{#if account.gasReplenishAppID !== 0}
															{$accounts.find((i) => i.appID === account.gasReplenishAppID)?.displayNameShort ?? 'Unknown'}
														{:else}
															Default
														{/if}
													</span>
													<Button
														text="Change"
														size={22}
														kind="default round"
														icon="gas"
														iconSize={10}
														iconSizeH={10}
														className="px-2 fs90 t-6"
														onClick={() => coreGasReplenishWalletModify.openModal(account)}
													/>
												</div>
											</td>
										</tr>
									{/if}
								</table>
							</div>

							{#if $device.desktop}
								<div class="flex flex-row gap-2 lg:flex-col {$device.desktop ? 'ms-auto' : 'mt-3 items-center justify-center'}">
									<div class="flex {$device.desktop ? 'ms-auto  items-center gap-2' : 'items-center justify-center'} flex-col-reverse gap-2 lg:flex-row">
										<div class="me-2 flex gap-2 lg:gap-1">
											<Button icon="pencil-square-o" kind="white" size="sm" data-tip="Edit Wallet" onClick={async () => await accountEdit(account)} />
											<!-- {#if account.typeAccount != 'debitcard' && account.typeAccount != 'bankconnector' && account.typeAccount != 'apiconnector'}
												{#if account.isBB}
													<Button size="xs" kind="white h-white" data-tip="Internal Blockchain" icon="cube" onClick={() => window.open(blockchainInternalURL, '_blank')} />
												{/if}
												{#if blockchainExternalURL}
													<Button size="xs" kind="white h-white" data-tip="External Blockchain" icon="cube" onClick={() => window.open(blockchainExternalURL, '_blank')} />
												{/if}
											{/if} -->
										</div>

										<div class="flex gap-2">
											{#if account.isTransferAllowed}
												<Button
													text="Transfer"
													className="btn-w1"
													size="sm"
													kind="default"
													onClick={async () => {
														await coreAccounts.detailsClose();
														$TransactionDetailsInterface.open = false;
														await coreAccounts.transferFromAccount(account.id);
													}}
												/>
											{/if}
											{#if account.isTransferAllowed}
												<Button
													text="Pay"
													style="min-width:80px"
													size="sm"
													className="btn-w1"
													kind="default"
													onClick={async () => {
														await coreAccounts.detailsClose();
														$TransactionDetailsInterface.open = false;
														await coreAccounts.payFromAccount(account.id);
													}}
												/>
											{/if}
											{#if account.typeAccount == 'debitcard'}
												<Button text="Fund" size="sm" onClick={() => gotoAdvanced('/transfer')} />
											{/if}
										</div>
									</div>
								</div>
							{/if}
						</div>
					{/if}
				</div>
				<div class="flex flex-col justify-center gap-2 px-4 lg:p-0 lg:px-0"></div>

				{#if singleAssetWallet && !$device.desktop}
					<div class=" block w-full!"><hr /></div>
				{/if}

				{#if account.balanceLastError}
					<div class="m_balanceError bt-1 bb-1 p-4">
						<div class="mb-3 flex flex-row items-center justify-between">
							<h6 class="m0 p0"><SvgIcon icon="warning-red" size={14} /> Balance Error</h6>
							<Button kind="danger round" size="xs" text="Help" icon="helpdesk" onClick={() => ($DashboardAccountsInterface.modals.HelpDeskModal.open = true)} />
						</div>
						<div class="db w-full!">
							{account.balanceLastError}
						</div>
					</div>
				{/if}

				{#if account.id && (account.type === eAccountType.IncomeWallet || account.type === eAccountType.StorageWallet) && (!account.nftStore || (account.nftStore && !account.bbWallet)) && ((account.startAmountFiat1month !== 0 && account.endAmountFiat1month !== 0) || !isProduction)}
					<div class="p-0 lg:p-6">
						<AppBalance {account} showEmpty={false} />
					</div>
				{/if}

				<!-- NFT COLLECTION -->
				{#if $NFTs.length > 0}
					<div class="nftCollection {$device.desktop ? 'p-4' : 'bg-default p-4'}">
						<div class="flex flex-row items-center justify-center lg:justify-between">
							<h6 class="m0 p0">Mining Machines</h6>
							<Search element="nftAssetsGrid" child="bbaInView" />
						</div>

						<div class="mb-4 flex flex-col justify-between lg:flex-row">
							<div class="flex justify-center lg:justify-start">
								{#if account.transferRules?.length}
									<span class="c-p flex items-center gap-2">
										<span class="fs90 text-muted justify-center">Auto Transfer:</span>
										<span
											class="t-6 lh-1 bbLink"
											on:click={() => _TransferRules.viewRules(account)}
											on:keyup={(e) => e.key === 'Enter' && _TransferRules.viewRules(account)}
											role="button"
											tabindex="0"
										>
											<SvgIcon icon="forward" className="text-success me-1" size={18} />{account.transferRules.length} Active Rule{account.transferRules.length > 1 ? 's' : ''}</span
										>
									</span>
								{/if}
							</div>
						</div>

						<Grid kind="minimal" mode="flex" className="mb-0 " componentClass="tlf nftAssetsGrid">
							{#each $NFTs as nft, i}
								<InView promise={async () => coreAccounts.loadMachineStats(nft)} keepAliveOnOutView promiseLoader>
									<div in:fly={{ y: 50, duration: 200 }} class="g-r mmb-3 mb-5 flex flex-col">
										<div class="mfs90 flex w-full! p-3 lg:p-0">
											{#if $device.desktop}
												<div class="g-c bb-0 flex flex-1 flex-col items-start">
													<span class="fs70 text-muted lh-sm t-6 mb-1">Type</span>
													<NFTType type={nft.nftType} />
												</div>
											{/if}
											<div class="g-c bb-0 flex flex-1 flex-col items-start">
												<span class="fs70 text-muted lh-sm t-6">Name</span>
												{nft.name}
											</div>

											<div class="g-c bb-0 flex flex-1 flex-col items-start">
												<span class="fs70 text-muted lh-sm t-6">Ownership</span>
												{nft.owners[0].ownershipPercent}%
											</div>
											<div class="g-c bb-0 flex flex-1 flex-col items-start">
												<span class="fs70 text-muted lh-sm t-6">QTY</span>
												{$MachinesData[nft.id]?.assetsCount}
											</div>
											<div class="g-c bb-0 flex flex-1 flex-col items-start">
												<span class="fs70 text-muted lh-sm t-6">Active</span>
												<!-- {$MachinesData.length > 0 ? $MachinesData[i].LatestActiveMiners : '--'} -->
											</div>

											<div class="g-c bb-0 flex flex-1 flex-row justify-end">
												<HoverMenu
													click
													beforeOpen={async () => coreAccounts.getNFTContracts(nft)}
													items={$NFTContracts[nft.id] || []}
													itemsConstructor="text:name,value:id"
													on:select={(e) => coreAccounts.getNFTContract(nft, e.detail.selectedValue)}
													title="Contracts"
												>
													<svelte:fragment slot="trigger">
														<Button icon="pdf" size="xs" kind="default" className="round nft_c_btn" text={$device.desktop ? 'Contracts' : ''} />
													</svelte:fragment>
													<!-- <svelte:fragment slot="menu">
													<Button icon="pdf" iconSize={20} size="xs" kind="default" className="round nft_c_btn" text="Contracts" onClick={() => core.getNFTContract(nft)} />
												</svelte:fragment> -->
												</HoverMenu>
												<Context items={[{ text: 'Change Hosting Payments Wallet', onClick: () => coreAccounts.modifyNFTPaymentsAccount(nft, account) }]} size="xs" />
											</div>
										</div>

										<div class="nft_asset_w {$device.mobile ? 'mmt--3' : 'bg-default b-r-b-r b-r-b-l bt-lightgrey p-3'}  flex w-full! flex-col gap-2">
											{#if !$MachinesData[nft.id]}
												<div class="ss b-r mb-2 w-full! bg-white p-3">
													<div class="row g-3">
														<div class="col col-lg-6 col-6">
															<ActivityLoader height="170" />
														</div>
														<div class="col col-lg-6 col-6">
															<ActivityLoader height="170" />
														</div>
													</div>
												</div>
											{/if}
											{#if $MachinesData && $MachinesData[nft.id]}
												<div class="ss b-r mb-2 w-full! p-3 {$device.mobile ? '' : 'bg-white'}">
													<div class="mt-3 mb-3 flex items-center justify-between gap-6 lg:mt-0 lg:gap-1">
														<div class="mdn">
															<h6 class="fs100">Machines Stats</h6>
														</div>
														<ToggleButton
															nav
															size={$device.desktop ? 'xs' : 'xs'}
															iconPosition="left"
															iconSize={$device.desktop ? 16 : 14}
															className=" relative"
															items={[
																{ text: 'Hourly', value: eNftContractTypeResolution.Hourly },
																{ text: 'Daily', value: eNftContractTypeResolution.Daily }
															]}
															bind:selectedValue={$MachinesData[nft.id].type}
															on:select={() => coreAccounts.machineResolution(nft.id, $MachinesData[nft.id].type ?? eNftContractTypeResolution.Daily)}
														/>

														{#if $MachinesData[nft.id]._poolURLsContext?.length}
															<Context size={$device.desktop ? 'sm' : 'xs'} kind="white" items={$MachinesData[nft.id]._poolURLsContext} />
														{/if}
													</div>

													{#key $MachinesData[nft.id]._typeKey}
														<div class="row {$device.mobile ? 'g-1' : 'g-3'}" style={$device.mobile ? 'zoom:0.65' : ''}>
															<div class="col col-lg-6 col-6">
																<Label text="Active Units" />
																<Charts id="accdets-01" categories={$MachinesData[nft.id].categories} series={$MachinesData[nft.id].activeMinerData} height={150} title="" />
															</div>
															<div class="col col-lg-6 col-6">
																<Label text="Hash Rate in {$MachinesData[nft.id].hashratePresentation}H" />

																<Charts id="accdets-02" categories={$MachinesData[nft.id].categories} series={$MachinesData[nft.id].hashrateData} height={150} title="" />
															</div>
														</div>
													{/key}
												</div>
											{/if}

											{#if $NFTs[i]?.expand}
												<div class="flex w-full! flex-col gap-2">
													{#each $NFTs[i].assets as asset}
														<InView let:isInView>
															<div class="nft_asset b-r bg-white p-3">
																<div class="row g-2">
																	<div class="col-lg-7 col-12">
																		<div class="flex flex-row items-center gap-2">
																			<div class="relative">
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
																					<span
																						class="block"
																						style="width:40px; height:40px; background:url({assets}/content/icons/icons/app/miner.png) center center no-repeat; background-size:contain; "
																					/>
																				{/if}
																			</div>
																			<div class="flex flex-col gap-1">
																				<span class="t-6 fs100 lh-1">{asset.name}</span>
																				<span class="fs90 lh-1 db nowrap w-full!">
																					<span class="text-muted-light ns t-6">S/N:</span>
																					{asset.serialNumber}
																				</span>
																			</div>
																		</div>
																	</div>

																	<div class="col-lg-5 col-12 flex items-center">
																		<div class="ms-auto flex flex-row items-center justify-between gap-2 lg:justify-end">
																			<div class="flex flex-row gap-6">
																				<div class="flex flex-col">
																					<Label text="Current Hash Rate" className="mb-0 nowrap" />
																					<span class="fs90 lh-1 nowrap">
																						<span class="fs120 lh-1">≈</span>
																						{round(asset.currentHashrate, 3)}
																						{$MachinesData[nft.id].workerHashratePresentation}H
																					</span>
																				</div>
																				<div class="flex flex-col">
																					<Label text="Power&nbsp;&nbsp;&nbsp;&nbsp;" className="mb-0 nowrap" />
																					<span class="fs90 lh-1 nowrap">{asset.power} kW</span>
																				</div>
																				<div class="flex flex-col">
																					{#if isInView}
																						<ChartsMinimal chartPadding={0} height={40} width={60} lineSmooth={0} categories={asset.hashrateLabels} series={asset.hashrateValues} />
																					{/if}
																				</div>
																			</div>

																			{#if isInView}
																				<div class="flex flex-col items-center justify-center" style="min-width:42px">
																					{#if !asset.activeStatus}
																						--
																					{:else if asset.activeStatus === 1}
																						<SvgIcon size={24} icon="check-circle-green" data-tip="Machine is running" />
																					{:else if asset.activeStatus === 2}
																						{#if asset.tasksCount > 0}
																							<SvgIcon size={18} icon="screwdriver" className="text-warning" data-tip="Solving problem" />
																							<Link text="Status" className="fs70" onClick={() => core.helpClick(asset, '', 'view')} />
																						{:else}
																							<SvgIcon size={24} icon="warning-black" className="text-warning" data-tip="Machine is running partially" />
																							<Link text="Support" className="fs70" onClick={() => core.helpClick(asset, 'Machine is running partially', 'Repairs')} />
																						{/if}
																					{:else if asset.activeStatus === 3}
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
																				</div>
																			{/if}
																		</div>
																	</div>
																</div>
															</div>
														</InView>
													{/each}
												</div>
											{/if}

											<div class="mpx-3 mmb-3 w-full!">
												<Button
													kind="default"
													size="sm"
													className="w-full!"
													iconAlign="right"
													icon={$NFTs[i].expand ? 'arrow-up' : 'arrow-down'}
													text={$NFTs[i].expand ? 'Hide Machines' : 'Show Machines'}
													onClick={() => coreAccounts.expandMachines(nft.id, $MachinesData[nft.id].type ?? eNftContractTypeResolution.Daily, i)}
												/>
											</div>
										</div>
									</div>
								</InView>
							{/each}
						</Grid>
					</div>
				{:else if !$NFTs.length && account.nftStore && account.bbWallet}
					<span class="AlignCenter p-4"> No Machines Data Available </span>
				{/if}
			</div>
			{#if !account.nftStore || (account.nftStore && !account.bbWallet)}
				{#await promise}
					<ActivityLoader height="160" />
				{:then activities}
					<div class="recent mt-0 mb-0 p-3 md:mt-4 md:mb-4 md:p-0 md:px-4">
						<div class="row gx-lg-5 gy-5 gx-0">
							<div class="col relative col-12">
								{#if $permissions.activity || $permissions.payment}
									<div class="mb-2 flex flex-col items-center justify-between lg:flex-row">
										<h6 class="mb0 pb0 mmb-4">Recent Activity</h6>

										{#if $permissions.activity}
											<div class="mAlignCenter mx-lg-end ms-lg-auto mmb-2 flex gap-2">
												{#if $accountsTokens.length}
													<Dropdown
														size="sm"
														className="wfc"
														style="top:0; {$device.mobile ? 'right:15px' : 'right:25px'} ;"
														forceDefault={[{ text: 'All Coins', value: '' }]}
														items={$accountsTokens}
														bind:selectedValue={filterByCoin}
														on:select={() => handleActivityCoinFilter()}
													/>
												{/if}

												<Dropdown
													size="sm"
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
													on:select={() => activity(walletAddress, activityDays, filterByCoin)}
												/>
											</div>
										{/if}
									</div>

									{#if activities && (activities.recent?.length > 0 || activities.pending.length > 0)}
										<div class="flex flex-col gap-2">
											{#if $permissions.payment}
												{#if activities.pending.length > 0}
													<Label text="Pending Transactions" />
												{/if}

												{#each activities.pending as activity}
													<PendingTransaction data={activity} {core} expand />
												{/each}
											{/if}

											{#if activities.recent.length > 0}
												<Label text="Recent Activity" className="mt-3" />
											{/if}

											{#each activities.recent as activity, i}
												<RecentTransaction data={activity} {core} expand className={i > 10 && !showingMore ? 'dn-i' : ''} />
											{/each}

											{#if activities.recent.length > 10 && !showingMore}
												<Button text="Show More" size="sm" kind="default round btn-w1 mt-2 dAlignCenter" onClick={() => (showingMore = true)} />
											{:else if $permissions.activity}
												<Button
													text="View All Transactions"
													size="md"
													icon="graph"
													kind="default round btn-w1 mt-2 dAlignCenter"
													onClick={async () => {
														await goto(`/activity?id=${accountAddress}`);
														open = false;
													}}
												/>
											{/if}
										</div>
									{:else}
										<div class="b-r bg-default p-3 text-center">
											<span class="db t-i text-center">No Recent Activity</span>
											{#if $permissions.activity}
												<Button
													text="View All Transactions"
													size="md"
													className="btn-lg-sm mt-2"
													icon="graph"
													kind="white round btn-w1"
													onClick={async () => {
														await goto(`/activity?id=${accountAddress}`);
														open = false;
													}}
												/>
											{/if}
										</div>
									{/if}
								{:else}
									<div class="b-r bg-default p-3 text-center">
										<span class="db t-i mb-2 text-center">No Permissions to View Activity</span>
									</div>
								{/if}
							</div>
						</div>
					</div>
				{:catch error}
					<p style="color: red">{error.message}</p>
				{/await}
			{/if}
		</div>

		<div slot="background">
			{#if !$device.desktop}
				<div class="mobileCoinBG ni ns z2 fixed" style="filter: blur(50px);-webkit-filter: blur(50px);">
					<SvgIcon coinCode={account?.coins[0]?.coinCodeDisplay} showCoinCode={false} size={600} />
				</div>
				<CanvasBlobBackground blur={10} className="w-full! !h-full fixed z1 top-0" width="100%" height="100%" opacity={0.1} speed={0.5} color1="#0025ff" color2="#fff" color3="#fff" />
			{/if}
		</div>
	</svelte:component>
{/if}

{#if $GasReplenishWalletModifyInterface.open}
	<ModalHandler
		bind:open={$GasReplenishWalletModifyInterface.open}
		title="Gas Refill Wallet"
		actionText="Confirm"
		kind="crystal"
		width={500}
		on:submit={() => coreGasReplenishWalletModify.saveAccount($GasReplenishWalletModifyInterface.wallet)}
	>
		<div class="flex flex-col gap-2">
			<h7 class="fs100"> Select the wallet that will be used to replenish the gas for this account. </h7>
			<Dropdown
				size="xl"
				search
				accounts={$GasReplenishWalletModifyInterface.availableWallets}
				forceDefault={[{ displayNameShort: 'Default', appID: 0, GroupID: 0 }]}
				label="Gas Refill Wallet"
				itemsConstructor="text:displayNameShort,value:appID,value2:GroupID"
				bind:selectedValue={$GasReplenishWalletModifyInterface.gasReplenishAppID}
				bind:selectedValue2={$GasReplenishWalletModifyInterface.gasReplenishAppGroupID}
				disabled={false}
			/>
			<span class="text-muted t-5 fs80">
				* Default mode will try to replenish from your {$permissions.settingsData.customer.allowGasReplenish ? 'default gas or system wallets.' : 'default gas wallet.'}
			</span>
		</div>
	</ModalHandler>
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
		<div class="mb-2 flex justify-between gap-2">
			<div class="text-muted text-left">Min. Payment</div>
			<div class="t-6 text-right">0.001 BTC</div>
		</div>
		<div class="mb-4 flex justify-between gap-2">
			<div class="text-muted text-left">Current Payment</div>
			<div class="t-6 text-right">{coreAccounts.currentMinWithdraw} {$NFTs[$DashboardAccountsInterface.modals.NFTModal.nftIndex].coinCode}</div>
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
		<div class="mb-3 flex flex-col flex-wrap gap-2">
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
			<div class="flex flex-col items-center justify-center gap-1 text-center">
				<SvgIcon icon="warning-black" className="text-warning" size={24} />
				{$DashboardAccountsInterface.modals.modifyNFTPayments.message}
			</div>
		{/if}
	</ModalHandler>
{/if}

<style>
	.walletTable tr > td:first-child {
		color: var(--text-muted);
		padding-right: 15px;
	}
	.walletTable tr > td {
		line-height: 1.6;
	}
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
	@media (max-width: 992px) {
		.m_balanceError > div {
			max-height: 160px;
		}

		.mobileCoinBG {
			position: fixed !important;
			z-index: 1;
			top: -40%;
			right: -70px;
			opacity: 0.2;
		}
		:global(.mobileCoinBG svg) {
			height: 600px !important;
		}
	}
</style>
