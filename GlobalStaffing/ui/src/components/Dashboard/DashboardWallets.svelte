<script lang="ts">
	import { Context, Link, SvgIcon, Button, SearchExpand, Input, Label, Dropdown, Device, Checkbox, Boundary, BottomSheet } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import { device, src, isSafe } from '../../services/utilities/general';
	import { AccountsInterface, VisibleAccountsCount } from './services';
	import { accounts } from '../../services/utilities/stores';
	import WalletLoader from '../loaders/WalletLoader.svelte';
	import { scale, fly } from 'svelte/transition';
	import { Accounts, accountActivity, getAccounts } from './services';
	import { onMount } from 'svelte';
	import AccountDetails from './AccountDetails.svelte';
	import Wizard from '../Accounts/Wizard.svelte';
	import { goto, afterUrlChange, params, activeRoute } from '@roxi/routify';
	import EditAccount from '../Accounts/Tabs/EditAccount.svelte';

	let core = new Accounts(),
		_sortable,
		isMounted = false;

	onMount(async () => {
		if (!$accounts.length) {
			await getAccounts();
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

		isMounted = true;
	});

	const transferFromAccount = (id) => {
		$goto($activeRoute.leaf.node.path, { w: 'transfer', s: id });
	};
	const payFromAccount = (id) => {
		$goto($activeRoute.leaf.node.path, { w: 'pay', s: id });
	};

	let editType = '';
	let modalOpen = false;
	let data;
	const editAccount = (object) => {
		let type = 'accountW';
		console.log(object, object.typeAccount);
		// return;
		data = object;

		if (object.typeAccount == 'debitcard') {
			type = 'accountD';
			editType = 'cards';
			modalOpen = true;
		} else if (object.typeAccount == 'bankconnector') {
			type = 'accountB';
			return $goto('/settings/accounts/banks');
		} else if (object.typeAccount == 'apiconnector') {
			type = 'accountC';
			editType = 'apps';
			modalOpen = true;
		} else {
			editType = 'wallet';
			modalOpen = true;
		}
		// window['redirectStorage']('/Accounts', 'editAcc', type + object.id);
		// $goto('/settings/accounts');
	};

	const handleClose = async (e = true) => {
		console.log('closing', data);
		editType = '';
		modalOpen = false;
		data = undefined;
	};

	const saveAccount = async (dt) => {
		console.log(dt);
		// dt.status = 3;
		// dt.forceOriginalBlockchain = !dt.forceOriginalBlockchain;
		// let result = await core.saveApp(dt);
		// if (result) {
		// 	success = true;
		// 	modalInfo = true;
		// }
	};

	/* ---------- FILTERS ---------- */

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
				await getAccounts(true);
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

	/* ---------- END FILTERS ---------- */

	const accountClick = (node, account) => {
		let target = node ? node.target : '';
		if (target && (target.classList.contains('gsContextMenu') || target.closest('.gsContextMenu'))) {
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
		<div
			class="dash_hdr_w d-flex {$device.mobile ? 'flex-column gap-0 justify-content-center' : 'flex-row mb-3 gap-3'} align-items-center w100"
			class:dashSettings={$AccountsInterface.ui.dashSettings}>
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
					<div class="dash_m_balance d-flex flex-column justify-content-center align-items-center bg-primary pb-4 pt-3">
						<span class="db fs120 mfs160 t-bold lh-1 mb-1 bg-primary-text">{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span>
						<span class="db text-muted fs70 w100 lh-1 nowrap text-center text-md-start bg-primary-text">Total Available Balance</span>
					</div>
				</Device>
				<div class="dash_toolbar d-flex flex-row gap-2 dash_settings_tb justify-content-between justify-content-md-end px-3 px-md-2 px-md-0 mb-2 mb-md-3 mb-md-0">
					<Device type="desktop">
						<SearchExpand
							on:complete={() => core.countVisibleAccounts()}
							bind:searchString={$AccountsInterface.ui.searchString}
							expanded={$device.desktop}
							element="accounts_w"
							child="account_wrp"
							side="right"
							maxWidth={230} />
					</Device>

					<div class="d-flex flex-row bg-white mbg-none p0 ss msn br-100 mor2">
						<Context
							data-tip="Filters"
							className="dashScope hasTitle btn-{anyFilter ? 'primary' : 'white-default'} btr0 bbr0"
							icon="filter"
							iconSize="xxxs"
							keepOpen
							activate
							contextClass="mb-0 pb-0">
							<span class="gs_cm_title d-flex align-items-center w100">
								Filters
								<Button text="Clear All" size="xs" kind="white" className="ms-auto" onClick={() => core.clearFilters()} />
							</span>

							<Label text="Asset" className="px-3 mt-3" />
							{#each $AccountsInterface.objects.availableAssets as asset}
								<span
									class="gs_cm_item"
									class:active={$AccountsInterface.ui.filterredAssets.length > 0 && $AccountsInterface.ui.filterredAssets.includes(asset.coinCode)}
									on:click={() => core.filterAsset(asset.coinCode)}>
									<span
										><SvgIcon coinCode={asset.coinCode} showCoinCode={false} />
										<span class="p-a" style="margin-top: 5px; margin-left: 5px;">{asset.displayName}</span></span>
								</span>
							{/each}

							<Label text="Balance" className="px-3 mt-3" />

							<div class="d-flex flex-row gap-2 px-3 mt-2 mb-2">
								<Dropdown
									className="wfc"
									items={[
										{ text: 'Show >', value: '>' },
										{ text: 'Show <', value: '<' },
										{ text: 'Show =', value: '=' },
									]}
									size="sm"
									bind:selectedValue={$AccountsInterface.ui.balanceFilter.filterMod} />
								<Input
									size="md"
									autoFocus={$device.desktop}
									className="w100"
									format="currency"
									placeholder="Amount..."
									bind:valueUnmasked={$AccountsInterface.ui.balanceFilter.filterAmount}
									bind:this={balanceFilterRef}
									onInput={handleBalanceFilter} />
							</div>

							<!-- <span class="gs_cm_item" on:click={()=> {hideEmpty = !hideEmpty; checkFiltering()}} class:active={hideEmpty} >Hide Empty Accounts</span> -->
							<div class="d-flex w100 align-items-center justify-content-center p-2 bg-default mt-4">
								<Checkbox text="Remember" className="AlignCenter" size="sm" on:checked={() => core.handleFilters()} bind:checked={$AccountsInterface.ui.rememberFilter} />
							</div>
						</Context>
						<Button
							data-tip="Wallets View Options"
							kind="white-default"
							className="p0 br-100 btl0 bbl0 dash_setBtn {$AccountsInterface.ui.dashSettings ? 'active' : ''}"
							icon="settings"
							iconSize="xxs"
							onClick={enableSortable} />
					</div>

					{#if $AccountsInterface.ui.dashSettings && $device.desktop && $accounts.length > 10}
						<Button
							kind="white-default"
							className="p0 br-100 dash_setBtn ss {accountSmallList ? 'active' : ''}"
							icon="minimize"
							iconSize="xxs"
							onClick={() => (accountSmallList = !accountSmallList)} />
					{/if}

					<Button
						kind={$device.mobile ? 'white' : 'primary'}
						className="p0 br-100 newAccountWizard_btn mor-1 dash_setBtn ss"
						icon="add-plus"
						iconSize="xxxxs"
						data-tip="New Wallet/Connector"
						onClick={handleNewAccount} />
				</div>
			</div>
		</div>
		<!-- LIST OF ACCOUNTS-->
		{#if $accounts.length > 0}
			<div
				id="accountsList"
				class="d-flex {$AccountsInterface.ui.dashSettings || $AccountsInterface.ui.largeList
					? $device.mobile
						? 'gap-0'
						: 'gap-2'
					: $device.mobile
					? 'gap-0'
					: 'gap-3'} flex-column accounts_w mb-4"
				class:px-={$device.mobile}
				class:py-1={$device.mobile}
				class:dashSettings={$AccountsInterface.ui.dashSettings}
				class:ns={$AccountsInterface.ui.dashSettings}>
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
								class:z10={a.coins && a.coins.length > 1 && !$AccountsInterface.ui.dashSettings}
								class:isBB={a.isBB}
								class:minimal={$AccountsInterface.ui.dashSettings && accountSmallList}
								class:c-p={a.subAccounts && a.subAccounts.length > 0 && !$AccountsInterface.ui.dashSettings}>
								<div class="account_i d-flex flex-row align-items-center w100 gap-2 w100 px-3 justify-content-between c-p" on:click={(el) => accountClick(el, a)}>
									<!-- ACCOUNT LEFT SECTION | ASSET ICON AND NAMES -->
									<div
										class="d-flex acc_tl flex-row align-items-center gap-2 {$AccountsInterface.ui.dashSettings
											? accountSmallList
												? 'py-2'
												: 'py-3'
											: $AccountsInterface.ui.largeList
											? 'py-3'
											: 'py-4'}">
										<div class="acc_i">
											<div class="acc_i_c br-100 d-flex align-items-center justify-content-center" style="width:35px; height:35px;">
												{#if a.nftStore || a.typeAccount == 'apiconnector' || a.typeAccount == 'bankconnector' || a.typeAccount == 'debitcard' || a.isCreditAccount}
													<div class="d-flex align-items-center justify-content-center">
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
															size={a.typeAccount == 'debitcard' ? 20 : 22} />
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
														<span class="br-100 fs80 text-default t-6 lh-1 bbCoinBadge p-r bba-h-primary" style="top:-1px"
															><SvgIcon icon="bolt" className="bba-primary bbCoinBolt" />BB</span>
													{/if}
												</span>
											{/if}
											<span class="t-6 {!$AccountsInterface.ui.dashSettings ? 'fs100' : 'fs90'} mfs90 lh-sm acc_name">{a.displayNameDashboard}</span>
											<span class="dn-i">{a.address}</span>
										</div>
									</div>

									<!-- ACCOUNT RIGHT SECTION | BALANCE AND OPTIONS -->
									<div class="d-flex acc_tr flex-row {!$AccountsInterface.ui.dashSettings ? 'gap-2 gap-md-3' : 'gap-2'} align-self-stretch align-items-center">
										<div class="acc_balance d-flex flex-column align-items-end flex-wrap gap-1 ms-auto nowrap text-end">
											<span
												class="fs125 mfs100 t-6 p0 m0 lh-1"
												class:fs100={$AccountsInterface.ui.dashSettings}
												class:fs110={$AccountsInterface.ui.largeList && !$AccountsInterface.ui.dashSettings}>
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
										<div class="ms-auto nowrap d-flex align-self-stretch align-items-center">
											<div class="ms-auto nowrap" class:dn-i={!$AccountsInterface.ui.dashSettings} class:ps-2={accountSmallList}>
												<Link
													onClick={() => core.favoriteAccount(a)}
													icon={a.favorite ? 'pin-unset' : 'pin-set'}
													iconSize={a.favorite ? 'xxs' : 'xs'}
													kind="muted"
													className="text-muted {a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet' ? 'invisible' : ''}"
													data-tip="{a.favorite ? 'Unpin From' : 'Pin to'} Dashboard" />
												<SvgIcon icon="braille" className="text-muted" size="xxxxs" data-tip="Sort" />
											</div>

											{#if !$AccountsInterface.ui.dashSettings && !a.nftStore && !a.multiCoin}
												<Context
													className="ms-auto"
													items={[
														// a.typeAccount != "apiconnector" ? {text: "Account Overview", value: "0", onClick: () => core.details(a)} : null,
														// a.subAccounts && a.subAccounts.length > 0 ? {text: a.showSubAccounts ? "Hide Sub Accounts" : "Show Sub Accounts", value: "99", onClick: () => !a.showSubAccounts ? a.showSubAccounts = true : a.showSubAccounts = false} : null,
														// a.subAccounts && a.subAccounts.length > 0 ? {} : null,
														a.typeAccount == 'debitcard' ? { text: 'Fund Card', value: '1', onClick: () => $goto('/transfer', { d: a.id }) } : null,
														(a.isTransferAllowed || a.typeAccount == 'debitcard' || a.typeAccount == 'bankconnector') &&
														!a.multiCoin &&
														!a.nftStore &&
														a.typeAccount != 'apiconnector'
															? { text: 'Account Activity', value: '0', onClick: () => accountActivity(a) }
															: null,
														a.isDefault ? { text: 'Pay Bills', value: '1', onClick: () => payFromAccount(a.id) } : null,
														a.isTransferAllowed ? { text: 'Transfer Funds', value: '4', onClick: () => transferFromAccount(a.id) } : null,
														a.isDepositAllowed ? { text: 'Deposit Funds', value: '2', onClick: () => core.details(a) } : null,
														// a.type == 3 ? {text: "Withdraw", value: "3", onClick: () => withdrawAccount(a.id)} : null,
														{},
														a.typeAccount != 'bankconnector' && a.typeAccount != 'apiconnector' && a.blockchainInternalURL && a.isBB && !a.isCreditAccount
															? {
																	text: 'Internal Blockchain',
																	value: '5',
																	onClick: () => window.open(a.blockchainInternalURL, '_blank'),
															  }
															: null,
														a.typeAccount != 'bankconnector' && a.typeAccount != 'apiconnector' && a.blockchainExternalURL && !a.isCreditAccount
															? {
																	text: a.isBB ? 'External Blockchain' : 'View Blockchain',
																	value: '6',
																	onClick: () => window.open(a.blockchainExternalURL, '_blank'),
															  }
															: null,
														!a.isDefault && a.typeAccount != 'rewardswallet' ? { text: 'Unpin From Dashboard', value: a.id, onClick: () => core.favoriteAccount(a) } : null,
														{},
														!a.isCreditAccount ? { text: 'Edit Account', value: a.id, onClick: () => editAccount(a) } : null,
														!a.isDefault && a.typeAccount != 'rewardswallet' && !a.isCreditAccount
															? { text: 'Delete Account', value: a.id, onClick: () => core.deleteApp(a) }
															: null,
													]} />
											{/if}
											{#if a.nftStore && !$AccountsInterface.ui.dashSettings}
												<Button
													kind="default"
													data-tip="Mining Machines Details"
													className="nftStatsBtn gsContextMenu"
													icon="invest"
													iconSize={45}
													onClick={() => core.details(a)} />
											{/if}
											{#if a.multiCoin && !$AccountsInterface.ui.dashSettings}
												<div class="d-flex align-items-center justify-content-center" style="width:40px;">
													<SvgIcon icon={a.showSubAccounts ? 'arrow-up' : 'arrow-down'} size={16} />
												</div>
											{/if}
										</div>
									</div>
								</div>

								{#if a.typeAccount == 'rewardswallet'}
									<Device type="desktop,tablet">
										<hr class="m0 p0" />
									</Device>
									<div class="d-flex {$AccountsInterface.ui.largeList ? ($device.mobile ? 'px-3 pb-3' : 'px20 py-2') : $device.mobile ? 'px-3 pb-3' : 'p20'} flex-wrap acc_psec">
										{#if a.typeAccount == 'rewardswallet'}
											<div class="d-flex flex-{$device.mobile ? 'column' : 'row'} justify-content-around w100 align-items-start">
												<div class="d-flex flex-row justify-content-start {$device.mobile ? 'w100' : 'flex-2'}">
													<div class="d-flex flex-row {$device.mobile ? 'gap-x-1 w100 justify-content-between mt-2' : 'gap-x-5 justify-content-start'}">
														<div class="d-flex flex-column justify-content-start">
															<span class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100">{a.investAPR}%</span>
															<span class="text-muted fs70 w100">Reward</span>
														</div>
														<div class="d-flex flex-column justify-content-start">
															<span class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100">{FormatString.Currency(a.coins[0].investedEarnedFiat)}</span>
															<span class="text-muted fs70 w100">Life-time Earnings</span>
														</div>
														<div class="d-flex flex-column justify-content-start">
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
								<div class="mw_wrp d-flex flex-column gap-2 algn-self-center justify-content-between AlignCenter text-start align-items-center p-r" class:active={a.showSubAccounts}>
									{#if a.showSubAccounts}
										<div class="d-flex w100 flex-column gap-2">
											{#each a.subAccounts as sub, i}
												{#if sub.coins && sub.coins.length}
													<!-- transition:fly|local={{ duration: 160 + (i > 5 ? 250 : i * 50), y: -25 }} -->
													<div class="mw_i dt bg-white ss br-100 p-1 ps-2 w100 c-p" on:click={(el) => accountClick(el, sub)}>
														<div class="row align-items-center nowrap">
															<div class="col-4">
																<div class="d-flex flex-row align-items-center gap-2">
																	<span on:click={() => core.details(sub)}>
																		<SvgIcon coinCode={sub.coins[0].coinCode} showCoinCode={false} size={26} />
																	</span>
																	<div class="d-flex flex-column align-items-start">
																		<span class="fs110 lh-1 t-6">{sub.displayNameDashboard}</span>
																	</div>
																</div>
															</div>
															{#if !sub.multiCoin}
																<div class="col-4 mfs70">
																	{#if $AccountsInterface.objects.machinesPendingBalance[sub.coins[0].coinCode]}
																		<div class="d-flex flex-row align-items-center justify-content-center gap-1" data-tip="Pending Balance (Auto Withdrawal)">
																			<SvgIcon icon="time-left" className="me-1" size={18} />
																			<div class="d-flex flex-column">
																				<span class="fs90 t-6 lh-1" style="margin-bottom: 1px;">
																					{FormatString.Currency($AccountsInterface.objects.machinesPendingBalance[sub.coins[0].coinCode].pendingFiat)}
																				</span>
																				<span class="fs80 lh-1"
																					>{$AccountsInterface.objects.machinesPendingBalance[sub.coins[0].coinCode].pendingCoin}
																					{sub.coins[0].coinCodeDisplay}</span>
																			</div>
																		</div>
																	{/if}
																</div>
															{/if}
															<div class="col-{sub.multiCoin ? 8 : 4}">
																<div class="d-flex flex-row align-items-stretch justify-content-end gap-2 gap-md-3">
																	<div class="d-flex flex-column align-items-end justify-content-center">
																		<span class="fs110 mfs80 t-6 lh-1" style="margin-bottom: 2px;">{FormatString.Currency(sub.coins[0].balanceFiat)}</span>
																		<span class="fs90 mfs70 lh-1 mfs80">{sub.coins[0].balanceCoin} {sub.coins[0].coinCodeDisplay}</span>
																	</div>
																	<Context
																		className="text-start"
																		kind="white"
																		items={[
																			// sub.typeAccount != "apiconnector" ? {text: "Account Overview", value: "0", onClick: () => core.details(sub)} : null,
																			sub.typeAccount != 'apiconnector' ? { text: 'Account Activity', value: '0', onClick: () => accountActivity(sub) } : null,
																			sub.isDefault ? { text: 'Pay Bills', value: '1', onClick: () => payFromAccount(sub.id) } : null,
																			sub.isDepositAllowed ? { text: 'Deposit Funds', value: '2', onClick: () => core.details(sub) } : null,
																			sub.isTransferAllowed ? { text: 'Transfer Funds', value: '4', onClick: () => transferFromAccount(sub.id) } : null,
																			{},
																			sub.typeAccount != 'bankconnector' && sub.typeAccount != 'apiconnector' && sub.blockchainInternalURL && sub.isBB
																				? {
																						text: 'Internal Blockchain',
																						value: '5',
																						onClick: () => window.open(sub.blockchainInternalURL, '_blank'),
																				  }
																				: null,
																			sub.typeAccount != 'bankconnector' && sub.typeAccount != 'apiconnector' && sub.blockchainExternalURL
																				? {
																						text: sub.isBB ? 'External Blockchain' : 'View Blockchain',
																						value: '6',
																						onClick: () => window.open(sub.blockchainExternalURL, '_blank'),
																				  }
																				: null,
																			{ text: 'Edit Account', value: sub.id, onClick: () => editAccount(sub) },
																		]} />
																</div>
															</div>
														</div>
													</div>
												{/if}
											{/each}
										</div>
									{/if}

									<span
										class="mw_exp w100 db text-center fs75 t-6 text-muted-light ns c-p d-flex justify-content-center align-content-center gap-2"
										on:click={() => (!a.showSubAccounts ? (a.showSubAccounts = true) : (a.showSubAccounts = false))}>
										<span>{!a.showSubAccounts ? 'Expand Wallets' : 'Collapse Wallets'}</span>
									</span>
								</div>
							{/if}
						</div>
					{/if}
				{/each}

				<!-- {#if $VisibleAccountsCount < $accounts.filter((a) => a.favorite || a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet').length}
				<div class="d-flex flex-column gap-0 justify-content-center align-items-center">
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
{#if modalOpen}
	<EditAccount isDashboard={true} {editType} {data} handleClose={() => handleClose()} saveAccount={() => saveAccount(data)} />
{/if}

<style>
	.dashSettings .acc_i_c {
		zoom: 0.7;
	}

	.dashScope {
		background: var(--bg-white);
		border-radius: 5px;
		padding: 5px;
		width: 32px;
		height: 32px;
		position: relative;
		margin: -4px 0 0 15px;
	}
	:global(.dashScope .gs_cm_item) {
		position: relative;
		padding-left: 42px;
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
		width: 40px;
		min-width: 40px !important;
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
		.dash_hdr_w {
			min-height: 50px;
		}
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
		.accounts_w {
			background: var(--bg-white);
			border-radius: 25px;
		}
		.dash_toolbar {
			background: var(--bg-primary);
			position: relative;
		}
		.dash_toolbar::after {
			content: '';
			width: 100%;
			height: 30px;
			background: var(--bg-primary);
			position: absolute;
			top: 100%;
			left: 0;
			z-index: -1;
		}
		.account_w {
			border-bottom: 1px solid var(--border-color);
		}
		.account_wrp:first-of-type .account_w {
			border-top-left-radius: 25px;
			border-top-right-radius: 25px;
		}
		.account_wrp:last-of-type .account_w {
			border-bottom: none;
		}
		.mw_wrp {
			width: 100%;
		}
		.mw_wrp.active {
			padding: 20px 10px 10px;
		}
	}
</style>
