<script lang="ts">
	import { Context, Link, SvgIcon, Button, Input, Device } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { device } from '$lib/services/utilities/general';
	import { deleteParams, gotoAdvanced, reservedURLParameters } from '$lib/services/utilities/urls';
	import { accounts, accountsIncludingSub, route } from '$lib/services/utilities/stores';
	import WalletGroupLoader from '../loaders/components/WalletMenuLoader.svelte';
	import { scale, type TransitionConfig } from 'svelte/transition';
	import { Accounts, getAccounts, AccountsInterface } from './services';
	import { onMount } from 'svelte';
	import AccountDetails from './AccountDetails.svelte';
	import { AccountsManagePageInterface, AppSettingsInterface } from '../Accounts/services';
	import Wizard from '../Accounts/Wizard.svelte';
	import { page } from '$app/stores';
	import { goto, afterNavigate } from '$app/navigation';
	import EditAccount from '../Accounts/EditAccount.svelte';
	import EditApp from '../Accounts/EditApp.svelte';
	import DashboardToolBar from '$lib/components/Dashboard/components/DashboardToolBar.svelte';
	import BalanceViewer from '$lib/components/Dashboard/components/BalanceViewer.svelte';
	import type Sortable from 'sortablejs';

	let core = new Accounts(),
		_sortable: Sortable,
		isMounted = false;

	onMount(async () => {
		if (!$accounts.length) {
			await getAccounts({ cache: true });
		}
		if (!$accountsIncludingSub.length) {
			await getAccounts({
				forceRerender: false,
				loader: false,
				returnIncludingSubAccounts: true,
				cache: true
			});
		}
		let hasFilter = core.getFilters();
		let autoHideZeroAccounts = false;

		if ($accounts.length > 30) {
			autoHideZeroAccounts = true;
		}

		if (hasFilter) {
			$AccountsInterface.ui.rememberFilter = true;
			if (hasFilter.balanceFilter && hasFilter.balanceFilterAmount) {
				autoHideZeroAccounts = false;
			}
			core.setAllFilters(hasFilter);
		}

		if (autoHideZeroAccounts) {
			setAutoHideZeroAccounts();
		}

		if (
			$route.params[reservedURLParameters.accounts_wizard_key] ==
			reservedURLParameters.accounts_wizard_value.wallet
		) {
			openWizard = true;
		}
		if ($route.params[reservedURLParameters.account_id_key]) {
			let id = Number($route.params[reservedURLParameters.account_id_key]);
			let account = $accountsIncludingSub.find((i: iAccountView3) => i.id == id);
			if (account) {
				core.details(account);
			} else {
				let params = deleteParams({ [reservedURLParameters.account_id_key]: null }, true);
				// goto($page.route, params, { mode: 'replace' });
				gotoAdvanced($page.url.pathname, params, { replaceState: true, replaceParams: true });
			}
		}

		isMounted = true;
	});

	let accountSmallList = false,
		balanceFilterRef: Input,
		sortResults: (number | iAccountView3)[] | undefined,
		unmaskTmr: NodeJS.Timeout,
		cAnim = 0,
		openWizard = false;

	$: if (!$AccountsInterface.ui.dashSettings) {
		accountSmallList = false;
	}

	$: if ($AccountsInterface.ui.balanceFilter.filterMod && $AccountsInterface.ui.rememberFilter)
		core.handleFilters();

	$: anyFilter =
		$AccountsInterface.ui.filteringAssets || $AccountsInterface.ui.balanceFilter.isActive;

	const enableSortable = async () => {
		$AccountsInterface.ui.dashSettings = !$AccountsInterface.ui.dashSettings;

		if ($AccountsInterface.ui.dashSettings) {
			import('sortablejs').then((module) => {
				let Sortable = module.default;
				setTimeout(() => {
					var el: HTMLElement | undefined =
						(document.querySelector('#accountsList') as HTMLElement) || undefined;
					if (el) {
						if (typeof _sortable !== 'undefined') {
							_sortable.destroy();
						}
						sortResults = undefined;
						_sortable = Sortable.create(el, {
							animation: 250,
							delay: 80,
							delayOnTouchOnly: true,
							dataIdAttr: 'data-id',
							scroll: document.body, // or HTMLElement
							forceFallback: true,
							dragoverBubble: true,
							fallbackTolerance: $device.desktop ? 30 : 0,
							scrollSensitivity: 150, // px, how near the mouse must be to an edge to start scrolling.
							scrollSpeed: 200, // px
							onEnd: async () => {
								// let ids = _sortable.toArray() || [];
								let ids: string[] = [];
								let children: any = _sortable.el.querySelectorAll('div[data-id]');
								if (children.length > 0) {
									for (let c of children) {
										const dataId = c.getAttribute('data-id');
										if (dataId) ids.push(dataId);
									}
									if (ids.length > 0) {
										sortResults = await core.sortAccounts(ids);
									}
								}
							}
						});
					}
				}, 100);
			});
		} else {
			if (_sortable) {
				_sortable.option('disabled', true);
			}
			if (sortResults) {
				await getAccounts({ forceRerender: true, cache: true, forceNewCache: true });
			}
			sortResults = undefined;
		}
	};

	const handleBalanceFilter = () => {
		clearTimeout(unmaskTmr);
		unmaskTmr = setTimeout(() => {
			if ($AccountsInterface.ui.balanceFilter.filterAmount) {
				$AccountsInterface.ui.balanceFilter.isActive = true;
			} else {
				$AccountsInterface.ui.balanceFilter.isActive = false;
			}
			core.handleFilters();
		}, 50);
	};

	const setAutoHideZeroAccounts = () => {
		$AccountsInterface.ui.balanceFilter.isActive = true;
		if (balanceFilterRef) {
			balanceFilterRef.value = $AccountsInterface.ui.balanceFilter.filterAmount;
		}
	};

	const accountClick = (node: tMouseEventH, account: iAccountView3) => {
		let target = node.target;
		if (
			target &&
			((target as Element).classList.contains('bbContext') ||
				(target as Element).closest('.bbContext'))
		) {
			return;
		} else if (account.typeAccount == 'apiconnector') {
			return;
		}

		if (account.multiCoin) {
			if (account.showSubAccounts) {
				account.showSubAccounts = false;
			} else {
				account.showSubAccounts = true;
			}
			$accounts = $accounts;
		} else {
			core.details(account);
		}
	};

	const animateWallet = (node: Element): TransitionConfig => {
		cAnim += 1;
		if ($accounts.length < 20) {
			return scale(node, { duration: 150 + (cAnim > 5 ? 250 : cAnim * 50), start: 0.95 });
		}
		return scale(node, { start: 0.95 });
	};

	const handleNewAccount = () => {
		openWizard = true;
	};

	afterNavigate(() => {
		if (
			!openWizard &&
			$route.params[reservedURLParameters.accounts_wizard_key] ==
				reservedURLParameters.accounts_wizard_value.wallet
		) {
			openWizard = true;
		}
	});
	let showPane = false;

	const handleClick = (e: tMouseEventH, sub: iAccountView3) => {
		if (!$AccountsInterface.ui.dashSettings) {
			accountClick(e, sub);
		}
	};
</script>

{#if openWizard}
	<Wizard bind:open={openWizard} />
{/if}

{#if isMounted}
	<!-- WALLETS TOP BAR WITH BALANCE AND FILTERS-->
	<div
		class="dash_hdr_w d-flex {$device.mobile
			? 'flex-column gap-0 jc-c'
			: 'flex-row mb-4 gap-3'} ai-c w100"
		class:dashSettings={$AccountsInterface.ui.dashSettings}
	>
		<Device type="desktop,tablet">
			<div class="d-flex flex-column flex-1">
				<!-- <h5 class:mb0={anyFilter}>My Accounts</h5> -->
				<div class="text-start">
					<span class="db fs130 t-6 lh-1 mb-1"
						>{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span
					>
					<span class="db text-muted fs80 w100 lh-1 nowrap mt-1">Total Balance</span>
				</div>
			</div>
		</Device>

		<div class={$device.mobile ? 'w100 flex-1' : ''}>
			<Device type="mobile">
				<div class="dash_m_balance d-flex flex-column jc-c ai-c bg-panels pb-4 pt-3">
					<span class="db fs120 mfs200 t-bold lh-1 mb-2 bg-panels-text"
						>{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span
					>
					<span
						class="db text-muted fs70 mt-1 w100 lh-1 nowrap text-center text-md-start bg-panels-text"
						>Total Available Balance</span
					>
				</div>
				<BalanceViewer />
			</Device>
			<div
				class="dash_toolbar d-flex flex-row gap-2 dash_settings_tb jc-between justify-content-md-end px-3 px-md-0 pb-3 pb-md-0"
			>
				<Device type="desktop,tablet">
					<DashboardToolBar
						bind:core
						bind:AccountsInterface={$AccountsInterface}
						bind:anyFilter
						bind:balanceFilterRef
						{handleBalanceFilter}
						{enableSortable}
					/>
				</Device>
				<span class="d-flex flex-row gap-2 ai-c" on:click={handleNewAccount} on:keyup>
					<Button
						kind={!$device.mobile ? 'primary' : 'none'}
						className="p0 br-100 dash_setBtn cnw_btn ss msn"
						icon="add-plus"
						size="md"
						iconSize={$device.desktop ? 14 : 14}
						data-tip="New Wallet/Connector"
					/>
					{#if $device.mobile}
						<span class="fs100 lh-1 bg-panels-text t-6" style="opacity: 0.8">New Wallet</span>
					{/if}
				</span>
			</div>
		</div>
	</div>
	<!-- LIST OF ACCOUNTS-->
	{#if $accounts.length > 0}
		{#if $device.mobile}
			<div class="d-flex flex-row gap-1 jc-between ai-c px-3 mt-2">
				<span class="text-start fs130 t-6 w100 m0 lh-md px-0 py-3"
					>{$AccountsInterface.ui.dashSettings ? 'All' : 'Pinned'} Wallets</span
				>
				<DashboardToolBar
					bind:core
					bind:AccountsInterface={$AccountsInterface}
					bind:anyFilter
					bind:balanceFilterRef
					{handleBalanceFilter}
					{enableSortable}
				/>
			</div>
		{/if}
		<div
			id="accountsList"
			class="d-flex {$device.mobile ? 'gap-2 px-2' : 'gap-3'} flex-column accounts_w mb-4"
			class:gap-0={$AccountsInterface.ui.dashSettings || $AccountsInterface.ui.largeList}
			class:dashSettings={$AccountsInterface.ui.dashSettings}
			class:ns={$AccountsInterface.ui.dashSettings}
		>
			{#each $accounts as a, i}
				<!-- {#if (a.favorite || dashSettings || a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet') && (dashSettings || ((!$AccountsInterface.ui.balanceFilter.isActive || ($AccountsInterface.ui.balanceFilter.filterMod == '<' && a.balanceFiat < $AccountsInterface.ui.balanceFilter.filterAmount) || ($AccountsInterface.ui.balanceFilter.filterMod == '>' && a.balanceFiat > $AccountsInterface.ui.balanceFilter.filterAmount) || ($AccountsInterface.ui.balanceFilter.filterMod == '=' && a.balanceFiat == $AccountsInterface.ui.balanceFilter.filterAmount)) && a.balanceFiat != 0 && (!$AccountsInterface.ui.filteringAssets || (a.coins && a.coins.length == 1 ? $AccountsInterface.ui.filterredAssets.includes(a.coins[0].coinCode) : a.coins.some((ac) => ac.balanceCoin > 0 && $AccountsInterface.ui.filterredAssets.includes(ac.coinCode))))))} -->
				{#if core.showAccount(a, $AccountsInterface.ui, i)}
					<div class="account_wrp">
						<div
							in:animateWallet
							data-id={a.id}
							class="account_w shadow-ticket msn d-flex flex-column bg-white b-r type-{a.typeAccount} account-item p-r mb-1 mb-md-0"
							class:type-nft={a.nftStore}
							class:type-credit={a.isCreditAccount}
							class:shadow-fly={a.coins &&
								a.coins.length > 1 &&
								!$AccountsInterface.ui.dashSettings}
							class:z2={a.coins && a.coins.length > 1 && !$AccountsInterface.ui.dashSettings}
							class:isBB={a.isBB}
							class:minimal={$AccountsInterface.ui.dashSettings && accountSmallList}
							class:c-p={a.subAccounts &&
								a.subAccounts.length > 0 &&
								!$AccountsInterface.ui.dashSettings}
						>
							<div
								class="account_i d-flex flex-row ai-c w100 gap-2 w100 px-2 px-md-3 jc-between c-p"
								on:click={(e) => handleClick(e, a)}
								on:keyup
							>
								<!-- ACCOUNT LEFT SECTION | ASSET ICON AND NAMES -->
								<div
									class="d-flex acc_tl flex-row ai-c gap-2 {$AccountsInterface.ui.dashSettings
										? accountSmallList
											? 'py-2'
											: 'py-3'
										: $AccountsInterface.ui.largeList
										? 'py-3'
										: 'py-4'}"
								>
									<div class="acc_i">
										<div
											class="acc_i_c br-100 d-flex ai-c jc-c ms-1 ms-md-0"
											style={$device.desktop
												? 'width:35px; height:35px;'
												: 'width:30px; height:30px;'}
										>
											{#if a.nftStore || a.typeAccount == 'apiconnector' || a.typeAccount == 'bankconnector' || a.typeAccount == 'debitcard' || a.isCreditAccount}
												<div class="d-flex ai-c jc-c">
													<SvgIcon
														icon={a.typeAccount == 'apiconnector'
															? 'plug'
															: a.typeAccount == 'bankconnector'
															? 'bank'
															: a.typeAccount == 'debitcard'
															? 'card'
															: a.isCreditAccount
															? 'credit'
															: 'nftstore'}
														fill="white"
														size={$device.desktop
															? a.typeAccount == 'debitcard'
																? 20
																: 22
															: a.typeAccount == 'debitcard'
															? 16
															: 18}
													/>
												</div>
											{:else if a.coins && a.coins.length > 0}
												<SvgIcon
													icon={`/crypto/${a.coins[0].coinCode.toLowerCase()}`}
													fill="white"
													size={$device.desktop ? 35 : 30}
												/>
											{/if}
										</div>
									</div>
									<div class="acc_n d-flex flex-{accountSmallList ? 'row w100' : 'column'}">
										{#if !accountSmallList}
											<span
												class="{!$AccountsInterface.ui.dashSettings
													? 'fs80 mfs70'
													: 'fs70'} text-muted acc_typename lh-1"
											>
												{#if !a.nftStore && a.typeAccount != 'apiconnector' && a.typeAccount != 'rewardswallet' && a.typeAccount != 'bankconnector' && a.typeAccount != 'debitcard' && !a.isCreditAccount && a.coins && a.coins.length > 0 && a.coins[0].coinCodeDisplay}
													{a.coins[0].coinCodeDisplay}
												{/if}
												{a.typeName}
												{!a.isTransferAllowed &&
												a.typeAccount != 'debitcard' &&
												a.typeAccount != 'bankconnector' &&
												!a.multiCoin &&
												!a.nftStore
													? ' | View Only'
													: ''}
												{#if a.isBB}
													<span
														class="br-100 fs80 text-default t-6 lh-1 bbCoinBadge p-r"
														style="top:-1px"
													>
														<SvgIcon icon="bolt" className="bba-primary bbCoinBolt" />BB
													</span>
												{/if}
												{#if a.forwardToGroupID}
													<span class="br-100 fs80 text-default t-6 lh-1 p-r" style="top:-2px">
														<SvgIcon
															icon="forward"
															className="text-success me-1"
															size={12}
														/>{$device.mobile ? '' : 'Forwarded'}
													</span>
												{/if}
											</span>
										{/if}
										<span
											class="t-6 {!$AccountsInterface.ui.dashSettings
												? 'fs100'
												: 'fs90'} mfs90 lh-sm acc_name ai-c"
										>
											{a.displayNameDashboard}
											{#if $device.desktop}
												<SvgIcon icon="arrow-right" className="accNameArrow" size={11} />
											{/if}
										</span>
										<span class="dn-i">{a.address}</span>
									</div>
								</div>

								<!-- ACCOUNT RIGHT SECTION | BALANCE AND OPTIONS -->
								<div
									class="d-flex acc_tr flex-row {!$AccountsInterface.ui.dashSettings
										? 'gap-2'
										: 'gap-2'} align-self-stretch ai-c"
								>
									<div
										class="acc_balance d-flex flex-column ai-e flex-wrap gap-1 ms-auto nowrap text-end"
									>
										<span
											class="fs125 mfs100 t-6 p0 m0 lh-1"
											class:fs100={$AccountsInterface.ui.dashSettings}
											class:fs110={$AccountsInterface.ui.largeList &&
												!$AccountsInterface.ui.dashSettings}
										>
											{#if a.balanceLastError}
												<SvgIcon
													icon="warning-red"
													size={14}
													data-tip="Balance Error. Click for more information and help."
												/>
											{/if}
											{FormatString.Currency(a.balanceFiat)}
										</span>
										{#if a.coins && a.coins.length > 0 && a.coins[0].coinCode != 'USDC' && a.coins[0].coinCode != 'USDT' && !a.isCreditAccount && !a.multiCoin}
											<span class="lh-1"
												>{a.coins[0].balanceCoin + ' ' + a.coins[0].coinCodeDisplay}</span
											>
										{/if}
										{#if (a.typeAccount == 'bankconnector' || a.typeAccount == 'debitcard' || a.typeAccount == 'apiconnector') && a.balanceLastCheckDt && !a.balanceLastCheckDt.startsWith('00')}
											<span class="lh-1 fs70"
												>Updated on {FormatString.Date(a.balanceLastCheckDt)}</span
											>
										{/if}
									</div>

									<!-- ACCOUNT OPTIONS AND SETTINGS-->
									<div class="ms-auto nowrap d-flex align-self-stretch ai-c">
										<div
											class="ms-auto nowrap d-flex ai-c gap-2"
											class:dn-i={!$AccountsInterface.ui.dashSettings}
											class:ps-2={accountSmallList}
										>
											<Link
												onClick={() => core.favoriteAccount(a)}
												icon={a.favorite ? 'pin-unset' : 'pin-set'}
												iconSize={a.favorite ? 'xxs' : 'xs'}
												iconAlign={'center'}
												kind="muted"
												className="text-muted d-flex ai-c{a.typeAccount == 'primarywallet' ||
												a.typeAccount == 'rewardswallet' ||
												a.isCreditAccount ||
												!a.id
													? ' invisible'
													: ''}"
												data-tip="{a.favorite ? 'Unpin From' : 'Pin to'} Dashboard"
											/>
											<SvgIcon icon="braille" className="text-muted" size="xxxxs" data-tip="Sort" />
										</div>

										{#if !$AccountsInterface.ui.dashSettings && !a.nftStore}
											<Context
												className="ms-auto transparent"
												items={core.generateAccountContextItems(a)}
											/>
										{/if}
										{#if a.nftStore && !$AccountsInterface.ui.dashSettings}
											<Button
												kind="transparent"
												data-tip="Mining Machines Details"
												className="btn-circle"
												icon="invest"
												iconSize={20}
												onClick={() => core.details(a)}
											/>
										{/if}
										<!-- {#if a.multiCoin && !$AccountsInterface.ui.dashSettings}
												<div class="d-flex ai-c jc-c" style="width:40px;">
													<SvgIcon icon={a.showSubAccounts ? 'arrow-up' : 'arrow-down'} size={16} />
												</div>
											{/if} -->
									</div>
								</div>
							</div>

							{#if a.typeAccount == 'rewardswallet'}
								<Device type="desktop,tablet">
									<hr class="m0 p0" />
								</Device>
								<div
									class="d-flex {$AccountsInterface.ui.largeList
										? $device.mobile
											? 'px-3 pb-3'
											: 'px20 py-2'
										: $device.mobile
										? 'px-3 pb-3'
										: 'p20'} flex-wrap acc_psec"
								>
									{#if a.typeAccount == 'rewardswallet'}
										<div
											class="d-flex flex-{$device.mobile ? 'column' : 'row'} jc-around w100 ai-s"
										>
											<div class="d-flex flex-row jc-s {$device.mobile ? 'w100' : 'flex-2'}">
												<div
													class="d-flex flex-row {$device.mobile
														? 'gap-x-1 w100 jc-between mt-2'
														: 'gap-x-5 jc-s'}"
												>
													<div class="d-flex flex-column jc-s">
														<span
															class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100"
															>{a.investAPR}%</span
														>
														<span class="text-muted fs70 w100">Reward</span>
													</div>
													<div class="d-flex flex-column jc-s">
														<span
															class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100"
															>{FormatString.Currency(a.coins[0].investedEarnedFiat)}</span
														>
														<span class="text-muted fs70 w100">Life-time Earnings</span>
													</div>
													<div class="d-flex flex-column jc-s">
														<span
															class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100"
															>{FormatString.Currency(a.coins[0].investedUnpaidFiat)}</span
														>
														<span class="text-muted fs70 w100">
															Unpaid Earnings
															{#if a.coins[0].investedUnpaidFiat > 0}
																<span class="db cb"
																	>Next Payout: {FormatString.Date(a.investedPaydate)}</span
																>
															{/if}
														</span>
													</div>
												</div>
											</div>
										</div>
									{/if}
								</div>
							{/if}
						</div>
						<!-- SUB ACCOUNTS MULTI WALLETS -->
						{#if a.subAccounts && a.subAccounts.length > 0 && !$AccountsInterface.ui.dashSettings}
							<div
								class="mw_wrp d-flex flex-column gap-2 algn-self-center jc-between AlignCenter text-start ai-c p-r"
								class:active={a.showSubAccounts}
							>
								{#if a.showSubAccounts}
									<div class="d-flex w100 flex-column gap-1">
										{#each a.subAccounts as sub, i}
											{#if sub.coins && sub.coins.length}
												<!-- transition:fly={{ duration: 160 + (i > 5 ? 250 : i * 50), y: -25 }} -->
												<div
													class="mw_i dt bg-white ss br-100 ps-2 ps-1 w100 c-p"
													on:click={(e) => handleClick(e, sub)}
													on:keyup
												>
													<div class="row ai-c nowrap">
														<div class="col-5">
															<div class="d-flex flex-row ai-c gap-2">
																<span on:click={() => core.details(sub)} on:keyup>
																	<SvgIcon
																		coinCode={sub.coins[0].coinCode}
																		showCoinCode={false}
																		size={26}
																	/>
																</span>
																<div class="d-flex flex-row ai-c gap-1">
																	<span class="fs110 lh-1 t-6">{sub.displayNameDashboard}</span>
																	{#if $device.desktop}
																		<SvgIcon
																			icon="arrow-right"
																			className="accNameArrow"
																			size={11}
																		/>
																	{/if}
																</div>
															</div>
														</div>
														<!-- {#if !sub.multiCoin}
															<div class="col-4 mfs70">
																{#if $AccountsInterface.objects.machinesPendingBalances[sub.coins[0].coinCode]}
																	<div class="d-flex flex-row ai-c jc-s gap-1" data-tip="Pending Balance (Auto Withdrawal)">
																		<SvgIcon icon="time-left" className="me-1" size={18} />
																		<div class="d-flex flex-column">
																			<span class="fs70 text-muted">Pending Balance</span>
																			<span class="fs90 t-6 lh-1" style="margin-bottom: 1px;">
																				{FormatString.Currency($AccountsInterface.objects.machinesPendingBalances[sub.coins[0].coinCode].pendingBalanceFiat)}
																			</span>
																			<span class="fs80 lh-1">
																				{$AccountsInterface.objects.machinesPendingBalances[sub.coins[0].coinCode].pendingBalance}
																				{sub.coins[0].coinCodeDisplay}
																			</span>
																		</div>
																	</div>
																{/if}
															</div>
														{/if} -->
														<div class="col-{sub.multiCoin ? 7 : 7}">
															<div class="d-flex flex-row ai-stretch jc-e gap-2 gap-md-2">
																<div class="d-flex flex-column ai-e jc-c">
																	<span class="fs100 mfs80 t-6 lh-1" style="margin-bottom: 2px;">
																		<span class="d-flex ai-c gap-1">
																			{#if !sub.multiCoin && $AccountsInterface.objects.machinesPendingBalances[sub.coins[0].coinCode]}
																				<!-- <Button
																					icon="time-left"
																					kind="success"
																					className="btn-circle xs"
																					iconSize={11}
																					size="sm"
																				/> -->
																				<span
																					class="bg-default p-1 bg-default-text br-100 lh-1 fs70 px-2"
																					data-tip="Pending Balance {FormatString.Currency(
																						$AccountsInterface.objects.machinesPendingBalances[
																							sub.coins[0].coinCode
																						].pendingBalanceFiat
																					)}">Pending</span
																				>
																				<!-- <SvgIcon
																					icon="time-left"
																					className="text-success"
																					data-tip="Pending Balance {FormatString.Currency(
																						$AccountsInterface.objects.machinesPendingBalances[
																							sub.coins[0].coinCode
																						].pendingBalanceFiat
																					)}"
																					size={12}
																				/> -->
																			{/if}
																			{FormatString.Currency(sub.coins[0].balanceFiat)}
																		</span>
																	</span>
																	<span class="fs75 mfs70 lh-1 mfs80"
																		>{sub.coins[0].balanceCoin} {sub.coins[0].coinCodeDisplay}</span
																	>
																</div>
																<Context
																	className="text-start"
																	kind="white"
																	items={core.generateSubAccountContextItems(sub)}
																/>
															</div>
														</div>
													</div>
												</div>
											{/if}
										{/each}
									</div>
								{/if}

								<span
									class="mw_exp w100 db text-center fs75 t-6 text-muted-light ns c-p d-flex jc-c ac-c gap-2"
									on:click={() =>
										!a.showSubAccounts ? (a.showSubAccounts = true) : (a.showSubAccounts = false)}
									on:keyup
								>
									<span>{!a.showSubAccounts ? 'Expand Wallets' : 'Collapse Wallets'}</span>
								</span>
							</div>
						{/if}
					</div>
				{/if}
			{/each}

			<!-- {#if $VisibleAccountsCount < $accounts.filter((a) => a.favorite || a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet').length}
				<div class="d-flex flex-column gap-0 jc-c ai-c">
					<p class="text-center fs80 text-muted-light t-6 mt-2 mb-2">
						Showing {$VisibleAccountsCount} out of {$accounts.filter((a) => a.favorite || a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet').length} Wallets
					</p>
					<Button text="Show All" kind="default" size="xs" className="round btn-w1 AlignCenter" onClick={() => core.clearFilters(true)} />
				</div>
			{/if} -->
		</div>
	{:else if !isMounted}
		<WalletGroupLoader />
	{/if}
{:else}
	<WalletGroupLoader />
{/if}

{#if $AccountsInterface.objects.details}
	<AccountDetails
		open={$AccountsInterface.objects.details}
		data={$AccountsInterface.objects.detailsData}
		on:close={core.detailsClose}
	/>
{/if}

{#if $AccountsManagePageInterface.accountEditInterface.open}
	<EditAccount bind:open={$AccountsManagePageInterface.accountEditInterface.open} dashboard />
{/if}

{#if $AppSettingsInterface.ui.open}
	<EditApp bind:open={$AppSettingsInterface.ui.open} />
{/if}

<style>
	.dashSettings .acc_i_c {
		zoom: 0.7;
	}

	:global(.dashScope .gs_cm_item) {
		position: relative;
		padding-left: 42px !important;
	}
	:global(.dashScope .gs_cm_item:before) {
		content: '';
		display: block;
		width: 16px;
		height: 16px;
		position: absolute;
		top: calc(50% - 8px);
		left: 15px;
		background: url('/assets/content/icons/checkbox-empty.svg') center center no-repeat;
		background-size: 16px;
		opacity: 0.4;
	}
	:global(.dashScope .gs_cm_item.active:before) {
		background: url('/assets/content/icons/checkbox-full.svg') center center no-repeat;
		opacity: 0.8;
	}

	:global(.dash_setBtn) {
		width: var(--control-size-md);
		min-width: var(--control-size-md) !important;
	}

	.accounts_w {
		transition: gap 0.2s ease;
	}
	.account_i {
		transition: padding 0.3s ease;
	}
	.dashSettings .account_w > hr,
	.dashSettings .acc_psec {
		display: none !important;
	}
	.dashSettings .account_i {
		border-bottom: 1px solid var(--border-color);
		border-bottom-left-radius: 0 !important;
		border-bottom-right-radius: 0 !important;
	}

	.minimal .account_i {
		padding: 5px 8px !important;
	}
	.minimal .account_i .acc_i {
		zoom: 0.6;
	}
	.minimal .acc_balance {
		zoom: 0.9;
	}

	.d_fltr_tbb {
		min-height: 22px;
		padding: 2px 5px;
	}

	/* multi wallets */
	.mw_wrp {
		width: 98%;
		background: var(--bg-default);
		border-bottom-left-radius: var(--border-radius);
		border-bottom-right-radius: var(--border-radius);
		padding: 1px 15px 1px;
		transition: all 0.3s ease;
	}
	.mw_wrp.active {
		padding: 10px 10px 5px;
	}

	.mw_wrp .mw_exp {
		position: relative;
		padding-top: 5px;
		padding-bottom: 5px;
	}
	.mw_wrp.active .mw_exp {
		position: relative;
	}
	.mw_wrp.active .mw_exp:after {
		content: '';
		display: block;
		width: 80px;
		height: 3px;
		border-radius: 10px;
		background: #d2d6e3;
		position: absolute;
		bottom: -2px;
		left: calc(50% - 40px);
	}

	:global(.nftStatsBtn svg) {
		height: 18px !important;
	}

	/* DESKTOP AND TABLET */
	@media (min-width: 768px) {
		.mw_wrp:not(.active) {
			transition: all 0.2s ease;
		}
		.mw_wrp:not(.active):hover {
			padding-top: 9px;
		}
		.mw_exp:hover {
			color: var(--bba-primary);
		}
	}
	/* DESKTOP */
	@media (min-width: 992px) {
		.acc_name {
			margin-top: 2px;
		}
		.account_i:hover,
		.mw_i:hover {
			background: var(--bg-whitesmoke) !important;
		}
		:global(.accNameArrow) {
			opacity: 0 !important;
			transform: translateX(-10px);
			transition: all 0.2s ease;
		}
		:global(.account_i:hover .accNameArrow, .mw_i:hover .accNameArrow) {
			opacity: 1 !important;
			transform: translateX(0px);
		}
	}

	/* MOBILE ONLY */
	@media (max-width: 767px) {
		.dash_hdr_w {
			min-height: 130px;
			background: var(--bg-panels);
			border-bottom-left-radius: 25px;
			border-bottom-right-radius: 25px;
		}
		.account_wrp {
			z-index: 1;
		}
		.accounts_w {
			position: relative;
			/* margin-top: -20px; */
			/* background: var(--bg-default);
			background: linear-gradient(180deg, var(--bg-default) 85%, var(--bg-white) 100%);
			box-shadow: var(--shadow-menu); */
			/* background: var(--bg-default); */
			/* border-bottom-left-radius: 25px;
			border-bottom-right-radius: 25px; */
			/* border-radius: 25px; */
		}
		/* .accounts_w::after {
			content: '';
			width: 100%;
			height: 45px;
			background: var(--bg-default);
			position: absolute;
			top: 0%;
			left: 0;
			z-index: 0;
		} */

		.dash_toolbar {
			background: var(--bg-panels);
			position: relative;
			border-bottom-left-radius: 25px;
			border-bottom-right-radius: 25px;
		}

		/* .account_wrp:first-of-type .account_w {
			box-shadow: 0px -9px 22px -8px rgb(9 24 66 / 15%) !important;
			border-top-left-radius: 25px;
			border-top-right-radius: 25px;
		}
		.account_wrp:last-of-type .account_w {
			border-bottom-left-radius: 25px;
			border-bottom-right-radius: 25px;
		} */

		.account_wrp:last-of-type .account_w {
			border-bottom: none;
		}
		.mw_wrp {
			width: 100%;
			border-top: 1px solid var(--border-color-light);
			background: var(--bg-whitesmoke);
		}
		.mw_wrp.active {
			padding: 20px 10px 10px;
		}

		:global(.cnw_btn, .cnw_btn.active) {
			border: 2px solid var(--bg-panels-text) !important;
			color: var(--bg-panels-text) !important;
			opacity: 0.7;
			width: 40px;
			min-width: 40px !important;
			height: 40px;
		}
		:global(.cnw_btn.active) {
			opacity: 1;
		}
	}
</style>
