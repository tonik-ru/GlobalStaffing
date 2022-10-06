<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, SearchExpand, Context, ColorCircle, DataGrid, Device, Dropdown, SvgIcon } from './../../services/elements';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { onMount } from 'svelte';
	import { AccountsInterface, Accounts, AccountsEditInterface } from './services';
	import { device } from '../../services/utilities/general';
	import { FormatString } from '../../services/utilities/format';
	import { goto } from '@roxi/routify';
	import EditAccount from './EditAccount.svelte';
	import { Accounts as DashboardAccounts, AccountsInterface as AccountsDashboard } from '../Dashboard/services';
	import AccountDetails from '../Dashboard/AccountDetails.svelte';
	import { exchangeTypes, getKeyByValue, accountType } from '../../services/misc/types';
	import Wizard from './Wizard.svelte';
	import { URLParams } from '../../services/utilities/urls';

	const core = new Accounts();
	let ref;

	let coreDashboard = new DashboardAccounts(),
		filterAccounts = 1,
		isMounted = false,
		emptyResults = false,
		search = '';

	onMount(async () => {
		await core.initPage();
		if (
			$AccountsInterface.objects.banks.length == 0 &&
			$AccountsInterface.objects.wallets.length == 0 &&
			$AccountsInterface.objects.apps.length == 0 &&
			$AccountsInterface.objects.cards.length == 0
		) {
			emptyResults = true;
		}
		let _URLParams = new URLParams();
		let typeParam = _URLParams.getParam('type');
		if (typeParam !== undefined) {
			let categories = getCategories();
			let index = categories.findIndex((e) => {
				return String(e.value) == typeParam;
			});
			if (index > 0) {
				filterAccounts = Number(typeParam);
				await core.toggleList(typeParam);
			}
		}
		isMounted = true;
	});

	const handleClose = async (reload = true) => {
		if (reload == true) {
			await core.close();
			await core.initPage();
		} else {
			await core.closeModal();
		}
	};

	const transferFromAccount = (id) => {
		$goto('/transfer');
	};

	const accountClick = (node, account, type) => {
		let target = node ? node.target : '';
		if (target && (target.classList.contains('gsContextMenu') || target.closest('.gsContextMenu') || target.classList.contains('iconOnly') || target.classList.contains('pinButton'))) {
			return;
		} else if ($AccountsInterface.objects.wallets[account].typeAccount == 'apiconnector') {
			return;
		}

		if ($AccountsInterface.objects.wallets[account].multiCoin) {
			$AccountsInterface.objects.wallets[account].showSubAccounts = !$AccountsInterface.objects.wallets[account].showSubAccounts;
			// $accounts = $accounts;
		} else {
			let dt = type == 'wallet' ? $AccountsInterface.objects.wallets[account] : $AccountsInterface.objects.cards[account];
			coreDashboard.details(dt);
		}
	};

	const getCategories = () => {
		let categories = [{ text: 'All', value: 1 }];
		if ($AccountsInterface.objects.wallets.length > 0) {
			categories.push({ text: 'Wallets', value: 2 });
		}
		if ($AccountsInterface.objects.apps.length > 0) {
			categories.push({ text: 'API Connectors', value: 3 });
		}
		if ($AccountsInterface.objects.banks.length > 0) {
			categories.push({ text: 'Bank Connectors', value: 4 });
		}
		if ($AccountsInterface.objects.cards.length > 0) {
			categories.push({ text: 'Debit Cards', value: 5 });
		}
		return categories;
	};
</script>

{#if $AccountsDashboard.objects.details}
	<AccountDetails open={$AccountsDashboard.objects.details} data={$AccountsDashboard.objects.detailsData} on:close={coreDashboard.detailsClose} />
{/if}
{#if isMounted}
	<div class="container">
		<div class="row g-3 g-lg-4 g-xl-5">
			<div class="col col-12">
				<div class="d-flex flex-column gap-4">
					<div class="d-flex flex-row jc-between ai-c w100">
						<div class="d-flex">
							{#if !emptyResults}
								<Dropdown
									bind:selectedValue={filterAccounts}
									items={getCategories()}
									on:select={(e) => {
										core.toggleList(filterAccounts);
									}} />
							{/if}
						</div>
						<div class="d-flex">
							{#if !emptyResults}
								<SearchExpand
									componentClass="brd025 b-1 no-shadow"
									on:complete={() => core.afterSearch()}
									bind:searchString={search}
									expanded={$device.desktop}
									element="accounts_w"
									child="account_wrp"
									side="right"
									className="d-flex"
									maxWidth={230}
									width={45} />
							{/if}
						</div>
					</div>
					<div class="accounts_w">
						{#if filterAccounts == 1 || filterAccounts == 2}
							{#if $AccountsInterface.objects.wallets.length > 0}
								<div class="mb-1 d-flex jc-between ai-c wallets_title" class:mb-4={$AccountsInterface.states.showWallets == false} class:dn-i={$AccountsInterface.ui.w_count == 0}>
									<span class="d-flex flex-row c-p ai-c gap-2 ns" on:click={() => core.toggleList('wallets')}>
										<span class="bg-default p-1 br-100 lh-1 d-flex ai-c jc-c" style="width:26px; height:26px;">
											<SvgIcon icon="add-plus" size={14} className="transform-animate {$AccountsInterface.states.showWallets ? 'r45' : ''}" />
										</span>
										<span class="t-6 fs120 lh-1">Wallets</span>
										<small class="text-muted">({$AccountsInterface.ui.w_count})</small>
									</span>
								</div>
								<div class="{$AccountsInterface.states.showWallets == true ? '' : 'd-none'} wallets" class:dn-i={$AccountsInterface.ui.w_count == 0}>
									<DataGrid mobileFlex={false} kind="minimal" flex={true} className="mb-3" componentClass="tlf gap-2">
										<Device type="desktop,tablet">
											<div class="g-h">
												<div class="g-c w10 nowrap">Pinned</div>
												<div class="g-c flex-2">Name</div>
												<div class="g-c">Coin</div>
												<div class="g-c jc-c">Transfers</div>
												<div class="g-c jc-e">Balance</div>
												<div class="g-c action" />
											</div>
										</Device>
										{#each $AccountsInterface.objects.wallets as wallet, i}
											<div class="account_wrp" bind:this={$AccountsInterface.ui.ref.wallets[i]}>
												<div class="accounts_w">
													<div class="g-r flex-wrap account_i ai-c ss c-p" class:mb-0={wallet.multiCoin} on:click={(el) => accountClick(el, i, 'wallet')}>
														{#if $device.desktop}
															<div class="g-c w10 nowrap">
																<Button
																	className="pinButton"
																	icon={wallet.favorite || wallet.isDefault || wallet.type == accountType.InterestWalet ? 'pin-unset' : 'pin-set'}
																	kind={wallet.favorite || wallet.isDefault || wallet.type == accountType.InterestWalet ? 'success' : 'default'}
																	iconSize="xs"
																	disabled={wallet.isDefault || wallet.type == accountType.InterestWalet}
																	onClick={() => core.unpin(wallet)} />
															</div>
														{/if}
														<div class="g-c {$device.desktop ? 'flex-2' : 'flex-1'}">
															<div class="acc_n d-flex flex-column">
																<span class="fs80 mfs70 text-muted acc_typename lh-1">
																	{wallet.typeName}
																	{!wallet.isTransferAllowed &&
																	wallet.typeAccount != 'debitcard' &&
																	wallet.typeAccount != 'bankconnector' &&
																	!wallet.multiCoin &&
																	!wallet.nftStore
																		? ' | View Only'
																		: ''}
																	{#if wallet.isBB}
																		<span class="br-100 fs80 text-default t-6 lh-1 bbCoinBadge p-r bba-h-primary" style="top:-1px"
																			><SvgIcon icon="bolt" className="bba-primary bbCoinBolt" />BB</span>
																	{/if}
																</span>
																<span class="t-6 fs100 mfs90 lh-sm acc_name">{wallet.displayName}</span>
															</div>
														</div>

														<div class="g-c mor1 flex-1 coinIcon">
															{#if !wallet.multiCoin}
																{#if wallet.coins.length > 0}
																	<SvgIcon coinCode={wallet.coins[0].coinCode} showCoinCode={$device.desktop ? true : false} size={26} />
																{:else}
																	-
																{/if}
															{:else}
																<div class="d-flex ai-c">
																	<ColorCircle text={$device.desktop ? 'Multi Coin' : ''} size={26} />
																	<span class="ms-1 nowrap lh-1 fs90 mfs80">MultiCoin</span>
																</div>
															{/if}
														</div>
														{#if $device.desktop}
															<div class="g-c flex-1 jc-c">
																<SvgIcon className={wallet.isTransferAllowed ? 'text-success' : 'text-warning'} icon={wallet.isTransferAllowed ? 'check' : 'cross'} />
															</div>
														{/if}
														<div class="g-c flex-1 jc-e total">
															<span class="t-6">
																{FormatString.Currency(wallet.balanceFiat)}
															</span>
															<!-- <SvgIcon className={wallet.checkBalance ? 'text-success' : 'text-warning'} icon={wallet.checkBalance ? 'check' : 'cross'} /> -->
														</div>
														<div class="g-c action">
															<div class="d-flex gap-1 jc-e ">
																{#if wallet.multiCoin}
																	<div class="d-flex ai-c jc-c" style="width:40px;margin-left: 5px;">
																		<SvgIcon icon={wallet.showSubAccounts ? 'arrow-up' : 'arrow-down'} size={16} />
																	</div>
																{/if}
																{#if !wallet.nftStore && !wallet.multiCoin}
																	<Context items={coreDashboard.generateAccountContextItems(wallet, true)} />
																{/if}
															</div>
														</div>
													</div>
													<!-- SUB ACCOUNTS MULTI WALLETS -->
													{#if wallet.subAccounts && wallet.subAccounts.length > 0}
														<div
															class="mw_wrp d-flex flex-column gap-2 algn-self-center jc-between AlignCenter text-start ai-c p-r {wallet.showSubAccounts
																? 'w100'
																: 'w98'}"
															class:active={wallet.showSubAccounts}>
															{#if wallet.showSubAccounts}
																<div class="d-flex w100 flex-column gap-2">
																	{#each wallet.subAccounts as sub, i}
																		{#if sub.coins && sub.coins.length}
																			<!-- transition:fly|local={{ duration: 160 + (i > 5 ? 250 : i * 50), y: -25 }} -->
																			<div class="mw_i dt bg-white ss br-100 p-1 ps-2 pe-3 w100 c-p" on:click={(el) => accountClick(el, i, 'wallet')}>
																				<div class="d-flex jc-around ai-c gap-3">
																					<div class="d-flex flex-row ai-c gap-2 w25">
																						<span>
																							<SvgIcon coinCode={sub.coins[0].coinCode} showCoinCode={false} size={26} />
																						</span>
																						<div class="d-flex flex-column ai-s">
																							<span class="lh-1 t-6">{sub.displayNameDashboard}</span>
																						</div>
																					</div>
																					<div class="flex-1">
																						<span class="lh-1" style="margin-bottom: 2px;">{sub.address}</span>
																					</div>
																					<div class="d-flex flex-row ai-c jc-c">
																						<span class="t-6 lh-1" style="margin-bottom: 2px;">{FormatString.Currency(sub.coins[0].balanceFiat)}</span>
																						<!-- <span class="lh-1">{sub.coins[0].balanceCoin} {sub.coins[0].coinCodeDisplay}</span> -->
																						<Context
																							className="text-start"
																							kind="white"
																							size="xs"
																							items={coreDashboard.generateSubAccountContextItems(sub)} />
																					</div>
																				</div>
																			</div>
																		{/if}
																	{/each}
																</div>
															{/if}

															<span
																class="mw_exp w100 db text-center fs75 t-6 text-muted-light ns c-p d-flex jc-c ac-c gap-2"
																on:click={() => (!wallet.showSubAccounts ? (wallet.showSubAccounts = true) : (wallet.showSubAccounts = false))}>
																<span>{!wallet.showSubAccounts ? 'Expand Wallets' : 'Collapse Wallets'}</span>
															</span>
														</div>
													{/if}
												</div>
											</div>
										{/each}
									</DataGrid>
								</div>
							{/if}
						{/if}
						{#if filterAccounts == 1 || filterAccounts == 3}
							{#if $AccountsInterface.objects.apps.length > 0}
								<div class="mb-1 d-flex jc-between apps_title" class:mb-4={!$AccountsInterface.states.showApps} class:dn-i={$AccountsInterface.ui.a_count == 0}>
									<span class="d-flex flex-row c-p ai-c gap-2" on:click={() => core.toggleList('apps')}>
										<span class="bg-default p-1 br-100 lh-1 d-flex ai-c jc-c" style="width:26px; height:26px;">
											<SvgIcon icon="add-plus" size={14} className="transform-animate {$AccountsInterface.states.showApps ? 'r45' : ''}" />
										</span>
										<span class="t-6 fs120 lh-1">API Connectors</span>
										<small class="text-muted">({$AccountsInterface.ui.a_count})</small>
									</span>
								</div>
								<div class="{$AccountsInterface.states.showApps ? '' : 'd-none'} apps" class:dn-i={$AccountsInterface.ui.a_count == 0}>
									<DataGrid mobileFlex={false} kind="minimal" flex={true} className="mb-3" componentClass="tlf gap-2">
										<Device type="desktop,tablet">
											<div class="g-h">
												<div class="g-c w10 nowrap">Pinned</div>
												<div class="g-c flex-2">Name</div>
												<div class="g-c">API Key</div>
												<div class="g-c action" />
											</div>
										</Device>
										{#each $AccountsInterface.objects.apps as app, i}
											<div class="account_wrp" bind:this={$AccountsInterface.ui.ref.apps[i]}>
												<div class="g-r flex-wrap ai-c ss c-p account_i">
													{#if $device.desktop}
														<div class="g-c w10 nowrap">
															<Button
																icon={app.favorite ? 'pin-unset' : 'pin-set'}
																kind={app.favorite ? 'success' : 'default'}
																iconSize="xs"
																onClick={() => core.unpin(app)} />
														</div>
													{/if}
													<div class="g-c mor3 flex-2 app_name">
														<div class="acc_n d-flex flex-column">
															<span class="fs80 mfs70 text-muted acc_typename lh-1">
																{#if app && app.app && app.app[0]}
																	{getKeyByValue(exchangeTypes, app.app[0].exchangeID)}
																{/if}
															</span>
															<span class="t-6 fs100 mfs90 lh-sm acc_name ">{app.displayName}</span>
														</div>
													</div>
													<div class="g-c mor3 flex-1 ">
														<span class="apiKey">
															{#if app && app.app && app.app[0]}
																{app.app[0].apiKey}
															{/if}
														</span>
													</div>
													<div class="g-c action">
														<div class="d-flex gap-1 jc-e">
															<Context items={coreDashboard.generateAccountContextItems(app, true)} />
														</div>
													</div>
												</div>
											</div>
										{/each}
									</DataGrid>
								</div>
							{/if}
						{/if}
						{#if filterAccounts == 1 || filterAccounts == 4}
							{#if $AccountsInterface.objects.banks.length > 0}
								<div class="mb-1 d-flex jc-between banks_title" class:mb-4={!$AccountsInterface.states.showBanks} class:dn-i={$AccountsInterface.ui.b_count == 0}>
									<span class="d-flex flex-row c-p ai-c gap-2" on:click={() => core.toggleList('banks')}>
										<span class="bg-default p-1 br-100 lh-1 d-flex ai-c jc-c" style="width:26px; height:26px;">
											<SvgIcon icon="add-plus" size={14} className="transform-animate {$AccountsInterface.states.showBanks ? 'r45' : ''}" />
										</span>
										<span class="t-6 fs120 lh-1">Bank Connectors</span>
										<small class="text-muted">({$AccountsInterface.ui.b_count})</small>
									</span>
								</div>
								<div class="{$AccountsInterface.states.showBanks ? '' : 'd-none'} banks" class:dn-i={$AccountsInterface.ui.b_count == 0}>
									<DataGrid mobileFlex={false} kind="minimal" flex={true} className="mb-3" componentClass="tlf gap-2">
										<Device type="desktop,tablet">
											<div class="g-h">
												<div class="g-c w10 nowrap">Pinned</div>
												<div class="g-c flex-1">Name</div>
												<div class="g-c">API Key</div>
												<div class="g-c action" />
											</div>
										</Device>
										{#each $AccountsInterface.objects.banks as bank, i}
											<div class="account_wrp" bind:this={$AccountsInterface.ui.ref.banks[i]}>
												<div class="g-r flex-wrap ai-c ss">
													{#if $device.desktop}
														<div class="g-c w10 nowrap">
															<Button
																icon={bank.favorite ? 'pin-unset' : 'pin-set'}
																kind={bank.favorite ? 'success' : 'default'}
																iconSize="xs"
																onClick={() => core.unpin(bank)} />
														</div>
													{/if}
													<div class="g-c mor3 flex-1 ">
														<div class="acc_n d-flex flex-column">
															<span class="t-6 fs100 mfs90 lh-sm acc_name">
																{bank.name}
															</span>
														</div>
													</div>
													<div class="g-c mor3 flex-1 banks_item">
														<span class="apiKey">
															{#if bank.app && bank.app[0]}
																{bank.app[0].apiKey}
															{:else}
																-
															{/if}
														</span>
													</div>
													<div class="g-c action">
														<div class="d-flex gap-1 jc-e totals">
															<Context items={coreDashboard.generateAccountContextItems(bank, true)} />
														</div>
													</div>
												</div>
											</div>
										{/each}
									</DataGrid>
								</div>
							{/if}
						{/if}
						{#if filterAccounts == 1 || filterAccounts == 5}
							{#if $AccountsInterface.objects.cards.length > 0}
								<div class="mb-1 d-flex jc-between cards_title" class:mb-4={!$AccountsInterface.states.showCards} class:dn-i={$AccountsInterface.ui.c_count == 0}>
									<span class="d-flex flex-row c-p ai-c gap-2" on:click={() => core.toggleList('cards')}>
										<span class="bg-default p-1 br-100 lh-1 d-flex ai-c jc-c" style="width:26px; height:26px;">
											<SvgIcon icon="add-plus" size={14} className="transform-animate {$AccountsInterface.states.showCards ? 'r45' : ''}" />
										</span>
										<span class="t-6 fs120 lh-1">Debit Cards</span>
										<small class="text-muted">({$AccountsInterface.ui.c_count})</small>
									</span>
								</div>
								<div class="{$AccountsInterface.states.showCards ? '' : 'd-none'} cards" class:dn-i={$AccountsInterface.ui.c_count == 0}>
									<DataGrid mobileFlex={true} mobileColumnsIndex="0,1,2" kind="minimal" flex={true} className="mb-3" componentClass="tlf gap-2">
										<Device type="desktop,tablet">
											<div class="g-h">
												<div class="g-c w10 nowrap">Pinned</div>
												<div class="g-c flex-2">Name</div>
												<div class="g-c">Number</div>
												<div class="g-c action" />
											</div>
										</Device>
										{#each $AccountsInterface.objects.cards as cards, i}
											<div class="account_wrp" bind:this={$AccountsInterface.ui.ref.cards[i]}>
												<div class="g-r flex-wrap ai-c ss c-p account_i" on:click={(el) => accountClick(el, i, 'card')}>
													{#if $device.desktop}
														<div class="g-c w10 nowrap">
															<Button
																icon={cards.favorite ? 'pin-unset' : 'pin-set'}
																className="pinButton"
																kind={cards.favorite ? 'success' : 'default'}
																iconSize="xs"
																onClick={() => core.unpin(cards)} />
														</div>
													{/if}
													<div class="g-c mor3 flex-2">
														<div class="acc_n d-flex flex-column">
															<span class="fs80 mfs70 text-muted acc_typename lh-1">
																{cards.app[0]?.bankName}
															</span>
															<span class="t-6 fs100 mfs90 lh-sm acc_name">{cards.name}</span>
														</div>
													</div>
													<div class="g-c mor3 flex-1 total">
														{cards.app[0].bankID}
													</div>
													<div class="g-c action">
														<div class="d-flex gap-1 jc-e">
															<Context items={coreDashboard.generateAccountContextItems(cards, true)} />
														</div>
													</div>
												</div>
											</div>
										{/each}
									</DataGrid>
								</div>
							{/if}
						{/if}
						{#if $AccountsInterface.states.showEmpty || emptyResults}
							<div class="mb-4 dt w100 grid_regular">
								<div id="MainContent_noDebitMsg" class="missingDataMessage mis_payee">
									<img src="/assets/content/images/modules/missingWallet@2x.png" width="72" alt="Missing Payees" />
									<span class="messageTitle">Add Your First Account.</span>
									<span class="messageText">Please add an account by clicking on the "Add Account" button.</span>
									<Button
										icon="add-plus"
										text="Add Account"
										className="round btn-lg AlignCenter"
										onClick={() => {
											core.showWizard();
										}} />
								</div>
							</div>
						{/if}
					</div>
				</div>
			</div>
		</div>
	</div>
{:else}
	<div class="container">
		<ActivityLoader />
	</div>
{/if}

{#if $AccountsInterface.ui.showWizard}
	<Wizard
		advancedMode
		reinitAccountsOnDestroy={false}
		onMountURLParameter={null}
		onDestroyURLParameter={null}
		bind:open={$AccountsInterface.ui.showWizard}
		on:close={() => {
			handleClose(false);
		}} />
{/if}

{#if $AccountsEditInterface.open}
	<EditAccount bind:open={$AccountsEditInterface.open} />
	<!-- on:close={() => handleClose(false)} on:submit={() => core.updateAccount()} -->
{/if}

<style>
	:global(.brd025) {
		border-radius: 0.25rem !important;
	}

	:global(.w10) {
		max-width: 10% !important;
	}
	/*
    :global(.g-r, .g-r .g-c) {
		 z-index: 1; 
	}*/
	/* :global(.dataGrid.flex .g-r) {
		background: #fff !important;
	} */

	/* multi wallets */
	.mw_wrp {
		margin-top: 0px;
	}
	.w98 {
		width: 98%;
	}
	.mw_wrp {
		/* width: 100%; */
		background: var(--bg-default);
		border-bottom-left-radius: var(--border-radius);
		border-bottom-right-radius: var(--border-radius);
		padding: 1px 15px 1px;
		padding-top: 10px;
		transition: all 0.3s ease;
	}
	.mw_wrp.active {
		padding: 30px 15px 10px;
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
	@media (min-width: 768px) {
		.mw_wrp:not(.active) {
			transition: all 0.2s ease;
		}
		.mw_wrp:not(.active):hover {
			padding-top: 13px;
		}
		.mw_exp:hover {
			color: var(--bba-primary);
		}
	}

	@media (max-width: 767px) {
		.mw_wrp {
			width: 100%;
		}
		.mw_wrp.active {
			padding: 20px 10px 10px;
		}
	}

	.account_i {
		transition: padding 0.3s ease;
	}

	@media (max-width: 768px) {
		.acc_name {
			display: block;
			width: 165px;
			overflow: hidden;
			text-overflow: ellipsis;
			white-space: nowrap;
		}

		.app_name {
			width: 100px;
		}
		.coinIcon {
			max-width: 40px;
		}
		:global(.g-c.action) {
			padding-top: 0 !important;
			padding-bottom: 0 !important;
			border-bottom: none !important;
		}
		.total {
			line-height: 26px;
		}
		.apiKey {
			width: 65px;
			overflow: hidden;
			text-overflow: ellipsis;
			white-space: nowrap;
			line-height: 26px;
			padding-left: 10px;
			width: 56px;
			display: block;
			min-height: 16px;
		}
		:global(.bbDG:not(.isTable) .g-c.action) {
			position: absolute;
			right: 0px;
			top: 10px;
		}
	}
	@media (min-width: 992px) {
		:global(.dataGrid.flex .g-r .g-c:not(.banks_item)) {
			padding: 0 !important;
		}
		.account_i:hover,
		.account_i:hover .g-c {
			background: var(--bg-whitesmoke) !important;
		}
	}
</style>
