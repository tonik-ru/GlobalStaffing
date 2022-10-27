<script lang="ts">
	import { Context, Link, SvgIcon, Button, SearchExpand, Input, Label, Dropdown, Device, Checkbox, Boundary, BottomSheet } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import { device, src, isSafe } from '../../services/utilities/general';
	import { deleteParams } from '../../services/utilities/urls';
	import { accounts, accountsIncludingSub } from '../../services/utilities/stores';
	import WalletLoader from '../loaders/WalletLoader.svelte';
	import { scale, fly } from 'svelte/transition';
	import { Accounts, accountActivity, getAccounts, AccountsInterface } from './services';
	import { onMount } from 'svelte';
	import AccountDetails from './AccountDetails.svelte';
	import { AccountsEditInterface } from '../Accounts/services';
	import Wizard from '../Accounts/Wizard.svelte';
	import { goto, afterUrlChange, params, activeRoute } from '@roxi/routify';
	import EditAccount from '../Accounts/EditAccount.svelte';

	let core = new Accounts(),
		_sortable,
		isMounted = false;

	onMount(async () => {
		if (!$accounts.length) {
			await getAccounts({ cache: true });
		}
		if (!$accountsIncludingSub.length) {
			await getAccounts({ forceRerender: false, loader: false, returnIncludingSubAccounts: true, cache: true });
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

		if ($params.w == 'wallet') {
			openWizard = true;
		}
		if ($params.aid) {
			let id = $params.aid;
			let account = $accountsIncludingSub.find((i) => i.id == id);
			if (account) {
				core.details(account);
			} else {
				let params = deleteParams({ ['aid']: null }, true);
				$goto($activeRoute.leaf.node.path, { ...params }, { mode: 'replace' });
			}
		}

		isMounted = true;
	});

	let accountSmallList = false,
		balanceFilterRef,
		sortResults,
		unmaskTmr,
		cAnim = 0,
		openWizard = false;

	$: if (!$AccountsInterface.ui.dashSettings) {
		accountSmallList = false;
	}

	$: if ($AccountsInterface.ui.balanceFilter.filterMod && $AccountsInterface.ui.rememberFilter) core.handleFilters();

	$: anyFilter = $AccountsInterface.ui.filteringAssets || $AccountsInterface.ui.balanceFilter.isActive;

	const enableSortable = async () => {
		$AccountsInterface.ui.dashSettings = !$AccountsInterface.ui.dashSettings;

		if ($AccountsInterface.ui.dashSettings) {
			import('sortablejs').then((module) => {
				let Sortable = module.default;
				setTimeout(() => {
					var el = document.querySelector('#accountsList');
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
								let ids = [];
								let children = _sortable.el.querySelectorAll('div[data-id]');
								if (children.length > 0) {
									for (let c of children) {
										ids.push(c.getAttribute('data-id'));
									}
									if (ids.length > 0) {
										sortResults = await core.sortAccounts(ids);
									}
								}
							},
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

	const accountClick = (node, account) => {
		let target = node ? node.target : '';
		if (target && (target.classList.contains('bbContext') || target.closest('.bbContext'))) {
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

	const animateWallet = (node, args?) => {
		cAnim += 1;
		if ($accounts.length < 20) {
			return scale(node, { duration: 150 + (cAnim > 5 ? 250 : cAnim * 50), start: 0.95 });
		} else {
			return undefined;
		}
	};

	const handleNewAccount = () => {
		openWizard = true;
	};

	$afterUrlChange(() => {
		if (!openWizard && $params.w == 'wallet') {
			openWizard = true;
		}
	});
	let showPane = false;
</script>

{#if openWizard}
	<Wizard bind:open={openWizard} />
{/if}

<Boundary onError={console.error}>
	{#if isMounted}
		<!-- WALLETS TOP BAR WITH BALANCE AND FILTERS-->
		<div class="dash_hdr_w d-flex {$device.mobile ? 'flex-column gap-0 jc-c' : 'flex-row mb-3 gap-3'} ai-c w100" class:dashSettings={$AccountsInterface.ui.dashSettings}>
			<Device type="desktop,tablet">
				<div class="d-flex flex-column flex-1">
					<!-- <h5 class:mb0={anyFilter}>My Accounts</h5> -->
					<div class="text-start ps-lg-0 ps-xl-3">
						<span class="db fs120 t-6 lh-1 mb-1">{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span>
						<span class="db text-muted fs80 w100 lh-1 nowrap mt-1">Total Balance</span>
					</div>
				</div>
			</Device>

			<div class={$device.mobile ? 'w100 flex-1' : 'pe-lg-0 pe-xl-3'}>
				<Device type="mobile">
					<div class="dash_m_balance d-flex flex-column jc-c ai-c bg-panels pb-4 pt-3">
						<span class="db fs120 mfs200 t-bold lh-1 mb-1 bg-primary-text">{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span>
						<span class="db text-muted fs70 w100 lh-1 nowrap text-center text-md-start bg-primary-text">Total Available Balance</span>
					</div>
				</Device>
				<div class="dash_toolbar d-flex flex-row gap-2 dash_settings_tb jc-between justify-content-md-end px-3 px-md-0 pb-5 pb-md-0">
					<Device type="desktop">
						<SearchExpand
							on:complete={() => core.countVisibleAccounts()}
							bind:searchString={$AccountsInterface.ui.searchString}
							expanded={$device.desktop}
							element="accounts_w"
							child="account_wrp"
							side="right"
							maxWidth={230}
						/>
					</Device>

					<div class="d-flex flex-row bg-white mbg-none p0 ss msn br-100 mor2">
						<Context
							data-tip="Filters"
							className="hasTitle btn-{anyFilter ? 'primary selected' : 'white-default'} btr0 bbr0"
							icon="filter"
							iconSize="xxxs"
							keepOpen
							activate
							contextClass="mb-0 pb-0"
						>
							<span class="gs_cm_title d-flex ai-c w100">
								Filters
								<Button text="Clear All" size="xs" kind="white" className="ms-auto" onClick={() => core.clearFilters()} />
							</span>

							<div class="dashScope">
								{#each $AccountsInterface.objects.availableAssets as asset}
									<span
										class="gs_cm_item px-3 py-2 lh-sm d-flex"
										class:active={$AccountsInterface.ui.filterredAssets.length > 0 && $AccountsInterface.ui.filterredAssets.includes(asset.coinCode)}
										on:click={() => core.filterAsset(asset.coinCode)}
										on:keyup
									>
										<span class="d-flex flex-row gap-1 ai-c">
											<SvgIcon coinCode={asset.coinCode} showCoinCode={false} />
											<span>{asset.displayName}</span>
										</span>
									</span>
								{/each}
							</div>

							<Label text="Balance" className="px-3 mt-3" />

							<div class="d-flex flex-row gap-2 px-3 mt-2 mb-2">
								<Dropdown
									className="wfc"
									items={[
										{ text: 'Show >', value: '>' },
										{ text: 'Show <', value: '<' },
										{ text: 'Show =', value: '=' },
									]}
									size="md"
									bind:selectedValue={$AccountsInterface.ui.balanceFilter.filterMod}
								/>
								<Input
									size="md"
									autoFocus={$device.desktop}
									className="w100"
									format="currency"
									placeholder="Amount..."
									bind:valueUnmasked={$AccountsInterface.ui.balanceFilter.filterAmount}
									bind:this={balanceFilterRef}
									onInput={handleBalanceFilter}
								/>
							</div>

							<div class="d-flex w100 ai-c jc-c p-2 bg-default mt-4">
								<Checkbox text="Remember" className="AlignCenter" size="sm" on:checked={() => core.handleFilters()} bind:checked={$AccountsInterface.ui.rememberFilter} />
							</div>
						</Context>
						<Button
							data-tip="Wallets View Options"
							kind="white-default"
							className="p0 br-100 btl0 bbl0 dash_setBtn {$AccountsInterface.ui.dashSettings ? 'active' : ''}"
							icon="settings"
							size="md"
							iconSize="xxs"
							onClick={enableSortable}
						/>
					</div>

					{#if $AccountsInterface.ui.dashSettings && $device.desktop && $accounts.length > 10}
						<Button
							kind="white-default"
							className="p0 br-100 dash_setBtn ss {accountSmallList ? 'active' : ''}"
							icon="minimize"
							size="md"
							iconSize="xxs"
							onClick={() => (accountSmallList = !accountSmallList)}
						/>
					{/if}

					<Button
						kind={$device.mobile ? 'white' : 'primary'}
						className="p0 br-100 newAccountWizard_btn mor-1 dash_setBtn ss"
						icon="add-plus"
						size="md"
						iconSize="xxxxs"
						data-tip="New Wallet/Connector"
						onClick={handleNewAccount}
					/>
				</div>
			</div>
		</div>
		<!-- LIST OF ACCOUNTS-->
		{#if $accounts.length > 0}
			<div
				id="accountsList"
				class="d-flex {!$device.desktop ? 'gap-2 px-0 pt-2 pb-0' : 'gap-3'} flex-column accounts_w mb-4"
				class:gap-0={$AccountsInterface.ui.dashSettings || $AccountsInterface.ui.largeList}
				class:dashSettings={$AccountsInterface.ui.dashSettings}
				class:ns={$AccountsInterface.ui.dashSettings}
			>
				{#if !$device.desktop}
					<span class="text-center fs110 t-6 w100 m0 lh-md text-muted">{$AccountsInterface.ui.dashSettings ? 'All' : 'Pinned'} Wallets</span>
				{/if}
				{#each $accounts as a, i}
					<!-- {#if (a.favorite || dashSettings || a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet') && (dashSettings || ((!$AccountsInterface.ui.balanceFilter.isActive || ($AccountsInterface.ui.balanceFilter.filterMod == '<' && a.balanceFiat < $AccountsInterface.ui.balanceFilter.filterAmount) || ($AccountsInterface.ui.balanceFilter.filterMod == '>' && a.balanceFiat > $AccountsInterface.ui.balanceFilter.filterAmount) || ($AccountsInterface.ui.balanceFilter.filterMod == '=' && a.balanceFiat == $AccountsInterface.ui.balanceFilter.filterAmount)) && a.balanceFiat != 0 && (!$AccountsInterface.ui.filteringAssets || (a.coins && a.coins.length == 1 ? $AccountsInterface.ui.filterredAssets.includes(a.coins[0].coinCode) : a.coins.some((ac) => ac.balanceCoin > 0 && $AccountsInterface.ui.filterredAssets.includes(ac.coinCode))))))} -->
					{#if core.showAccount(a, $AccountsInterface.ui, i)}
						<div class="account_wrp">
							<div
								in:animateWallet
								data-id={a.id}
								class="account_w shadow-ticket msn d-flex flex-column bg-white b-r type-{a.typeAccount} account-item p-r"
								class:type-nft={a.nftStore}
								class:type-credit={a.isCreditAccount}
								class:shadow-fly={a.coins && a.coins.length > 1 && !$AccountsInterface.ui.dashSettings}
								class:z2={a.coins && a.coins.length > 1 && !$AccountsInterface.ui.dashSettings}
								class:isBB={a.isBB}
								class:minimal={$AccountsInterface.ui.dashSettings && accountSmallList}
								class:c-p={a.subAccounts && a.subAccounts.length > 0 && !$AccountsInterface.ui.dashSettings}
							>
								<div class="account_i d-flex flex-row ai-c w100 gap-2 w100 px-3 jc-between c-p" on:click={(el) => accountClick(el, a)} on:keyup>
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
											<div class="acc_i_c br-100 d-flex ai-c jc-c" style="width:35px; height:35px;">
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
															size={a.typeAccount == 'debitcard' ? 20 : 22}
														/>
													</div>
												{:else if a.coins && a.coins.length > 0}
													<SvgIcon icon={`/crypto/${a.coins[0].coinCode.toLowerCase()}`} fill="white" size={35} />
												{/if}
											</div>
										</div>
										<div class="acc_n d-flex flex-{accountSmallList ? 'row w100' : 'column'}">
											{#if !accountSmallList}
												<span class="{!$AccountsInterface.ui.dashSettings ? 'fs80 mfs70' : 'fs70'} text-muted acc_typename lh-1">
													{#if !a.nftStore && a.typeAccount != 'apiconnector' && a.typeAccount != 'rewardswallet' && a.typeAccount != 'bankconnector' && a.typeAccount != 'debitcard' && !a.isCreditAccount && a.coins && a.coins.length > 0 && a.coins[0].coinCodeDisplay}
														{a.coins[0].coinCodeDisplay}
													{/if}
													{a.typeName}
													{!a.isTransferAllowed && a.typeAccount != 'debitcard' && a.typeAccount != 'bankconnector' && !a.multiCoin && !a.nftStore ? ' | View Only' : ''}
													{#if a.isBB}
														<span class="br-100 fs80 text-default t-6 lh-1 bbCoinBadge p-r bba-h-primary" style="top:-1px">
															<SvgIcon icon="bolt" className="bba-primary bbCoinBolt" />BB
														</span>
													{/if}
												</span>
											{/if}
											<span class="t-6 {!$AccountsInterface.ui.dashSettings ? 'fs100' : 'fs90'} mfs90 lh-sm acc_name">{a.displayNameDashboard}</span>
											<span class="dn-i">{a.address}</span>
										</div>
									</div>

									<!-- ACCOUNT RIGHT SECTION | BALANCE AND OPTIONS -->
									<div class="d-flex acc_tr flex-row {!$AccountsInterface.ui.dashSettings ? 'gap-2 gap-md-3' : 'gap-2'} align-self-stretch ai-c">
										<div class="acc_balance d-flex flex-column ai-e flex-wrap gap-1 ms-auto nowrap text-end">
											<span
												class="fs125 mfs100 t-6 p0 m0 lh-1"
												class:fs100={$AccountsInterface.ui.dashSettings}
												class:fs110={$AccountsInterface.ui.largeList && !$AccountsInterface.ui.dashSettings}
											>
												{#if a.balanceLastError}
													<SvgIcon icon="warning-red" size={14} data-tip="Balance Error. Click for more information and help." />
												{/if}
												{FormatString.Currency(a.balanceFiat)}
											</span>
											{#if a.coins && a.coins.length > 0 && a.coins[0].coinCode != 'USDC' && a.coins[0].coinCode != 'USDT' && !a.isCreditAccount && !a.multiCoin}
												<span class="lh-1">{a.coins[0].balanceCoin + ' ' + a.coins[0].coinCodeDisplay}</span>
											{/if}
											{#if (a.typeAccount == 'bankconnector' || a.typeAccount == 'debitcard' || a.typeAccount == 'apiconnector') && a.balanceLastCheckDt && !a.balanceLastCheckDt.startsWith('00')}
												<span class="lh-1 fs70">Updated on {FormatString.Date(a.balanceLastCheckDt)}</span>
											{/if}
										</div>

										<!-- ACCOUNT OPTIONS AND SETTINGS-->
										<div class="ms-auto nowrap d-flex align-self-stretch ai-c">
											<div class="ms-auto nowrap d-flex ai-c gap-2" class:dn-i={!$AccountsInterface.ui.dashSettings} class:ps-2={accountSmallList}>
												<Link
													onClick={() => core.favoriteAccount(a)}
													icon={a.favorite ? 'pin-unset' : 'pin-set'}
													iconSize={a.favorite ? 'xxs' : 'xs'}
													iconAlign={'center'}
													kind="muted"
													className="text-muted d-flex ai-c{a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet' ? 'invisible' : ''}"
													data-tip="{a.favorite ? 'Unpin From' : 'Pin to'} Dashboard"
												/>
												<SvgIcon icon="braille" className="text-muted" size="xxxxs" data-tip="Sort" />
											</div>

											{#if !$AccountsInterface.ui.dashSettings && !a.nftStore}
												<Context className="ms-auto" items={core.generateAccountContextItems(a)} />
											{/if}
											{#if a.nftStore && !$AccountsInterface.ui.dashSettings}
												<Button kind="default" data-tip="Mining Machines Details" className="btn-circle" icon="invest" iconSize={45} onClick={() => core.details(a)} />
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
									<div class="d-flex {$AccountsInterface.ui.largeList ? ($device.mobile ? 'px-3 pb-3' : 'px20 py-2') : $device.mobile ? 'px-3 pb-3' : 'p20'} flex-wrap acc_psec">
										{#if a.typeAccount == 'rewardswallet'}
											<div class="d-flex flex-{$device.mobile ? 'column' : 'row'} jc-around w100 ai-s">
												<div class="d-flex flex-row jc-s {$device.mobile ? 'w100' : 'flex-2'}">
													<div class="d-flex flex-row {$device.mobile ? 'gap-x-1 w100 jc-between mt-2' : 'gap-x-5 jc-s'}">
														<div class="d-flex flex-column jc-s">
															<span class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100">{a.investAPR}%</span>
															<span class="text-muted fs70 w100">Reward</span>
														</div>
														<div class="d-flex flex-column jc-s">
															<span class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100">{FormatString.Currency(a.coins[0].investedEarnedFiat)}</span>
															<span class="text-muted fs70 w100">Life-time Earnings</span>
														</div>
														<div class="d-flex flex-column jc-s">
															<span class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100">{FormatString.Currency(a.coins[0].investedUnpaidFiat)}</span>
															<span class="text-muted fs70 w100">
																Unpaid Earnings
																{#if a.coins[0].investedUnpaidFiat > 0}
																	<span class="db cb">Next Payout: {FormatString.Date(a.investedPaydate)}</span>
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
								<div class="mw_wrp d-flex flex-column gap-2 algn-self-center jc-between AlignCenter text-start ai-c p-r" class:active={a.showSubAccounts}>
									{#if a.showSubAccounts}
										<div class="d-flex w100 flex-column gap-2">
											{#each a.subAccounts as sub, i}
												{#if sub.coins && sub.coins.length}
													<!-- transition:fly|local={{ duration: 160 + (i > 5 ? 250 : i * 50), y: -25 }} -->
													<div class="mw_i dt bg-white ss br-100 p-1 ps-2 w100 c-p" on:click={(el) => accountClick(el, sub)} on:keyup>
														<div class="row ai-c nowrap">
															<div class="col-4">
																<div class="d-flex flex-row ai-c gap-2">
																	<span on:click={() => core.details(sub)} on:keyup>
																		<SvgIcon coinCode={sub.coins[0].coinCode} showCoinCode={false} size={26} />
																	</span>
																	<div class="d-flex flex-column ai-s">
																		<span class="fs110 lh-1 t-6">{sub.displayNameDashboard}</span>
																	</div>
																</div>
															</div>
															{#if !sub.multiCoin}
																<div class="col-4 mfs70">
																	{#if $AccountsInterface.objects.machinesPendingBalance[sub.coins[0].coinCode]}
																		<div class="d-flex flex-row ai-c jc-c gap-1" data-tip="Pending Balance (Auto Withdrawal)">
																			<SvgIcon icon="time-left" className="me-1" size={18} />
																			<div class="d-flex flex-column">
																				<span class="fs90 t-6 lh-1" style="margin-bottom: 1px;">
																					{FormatString.Currency($AccountsInterface.objects.machinesPendingBalance[sub.coins[0].coinCode].pendingFiat)}
																				</span>
																				<span class="fs80 lh-1">
																					{$AccountsInterface.objects.machinesPendingBalance[sub.coins[0].coinCode].pendingCoin}
																					{sub.coins[0].coinCodeDisplay}
																				</span>
																			</div>
																		</div>
																	{/if}
																</div>
															{/if}
															<div class="col-{sub.multiCoin ? 8 : 4}">
																<div class="d-flex flex-row ai-stretch jc-e gap-2 gap-md-3">
																	<div class="d-flex flex-column ai-e jc-c">
																		<span class="fs110 mfs80 t-6 lh-1" style="margin-bottom: 2px;">{FormatString.Currency(sub.coins[0].balanceFiat)}</span>
																		<span class="fs90 mfs70 lh-1 mfs80">{sub.coins[0].balanceCoin} {sub.coins[0].coinCodeDisplay}</span>
																	</div>
																	<Context className="text-start" kind="white" items={core.generateSubAccountContextItems(sub)} />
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
										on:click={() => (!a.showSubAccounts ? (a.showSubAccounts = true) : (a.showSubAccounts = false))}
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
		{:else}
			<WalletLoader width="100%" />
			<WalletLoader width="100%" />
			<WalletLoader width="100%" />
		{/if}
	{:else}
		<WalletLoader width="100%" />
		<WalletLoader width="100%" />
		<WalletLoader width="100%" />
	{/if}

	{#if $AccountsInterface.objects.details}
		<AccountDetails open={$AccountsInterface.objects.details} data={$AccountsInterface.objects.detailsData} on:close={core.detailsClose} />
	{/if}
</Boundary>

{#if $AccountsEditInterface.open}
	<EditAccount bind:open={$AccountsEditInterface.open} dashboard />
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
		padding: 20px 15px 10px;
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
	}

	/* MOBILE ONLY */
	@media (max-width: 767px) {
		.dash_hdr_w {
			min-height: 130px;
			background: var(--panels-bg);
		}
		.account_wrp {
			z-index: 1;
		}
		.accounts_w {
			position: relative;
			margin-top: -20px;
			background: var(--bg-default);
			background: linear-gradient(180deg, var(--bg-default) 85%, var(--bg-white) 100%);
			box-shadow: var(--shadow-menu);
			/* background: var(--bg-default); */
			/* border-bottom-left-radius: 25px;
			border-bottom-right-radius: 25px; */
			border-radius: 25px;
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
			background: var(--panels-bg);
			position: relative;
		}

		.account_wrp:first-of-type .account_w {
			box-shadow: 0px -9px 22px 0px rgb(9 24 66 / 15%) !important;
			border-top-left-radius: 25px;
			border-top-right-radius: 25px;
		}
		.account_wrp:last-of-type .account_w {
			border-bottom-left-radius: 25px;
			border-bottom-right-radius: 25px;
		}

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
	}
</style>
