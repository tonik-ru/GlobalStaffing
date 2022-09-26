<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, SearchExpand, Context, ColorCircle, DataGrid, Label, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown, SvgIcon, ToggleSwitch } from './../../services/elements';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { onMount, onDestroy, getContext } from 'svelte';
	import { AccountsInterface, Accounts } from './services';
	import { device } from '../../services/utilities/general';
	import PageTitle from '../PageTitle.svelte';
	import { FormatString } from '../../services/utilities/format';
	import { goto, afterUrlChange, params } from '@roxi/routify';
	import EditAccount from './Tabs/EditAccount.svelte';
	import { Accounts as DashboardAccounts, accountActivity, AccountsInterface as AccountsDashboard } from '../Dashboard/services';
	import AccountDetails from '../Dashboard/AccountDetails.svelte';
	import { exchangeTypesArray, exchangeTypes, getKeyByValue, findById, appTypes } from '../../services/misc/types';
	import Wizard from '../../components/Accounts/Wizard.svelte';
	const core = new Accounts();
	let coreDashboard = new DashboardAccounts();
	let filterAccounts = 1;
	let isMounted = false;
	let emptyResults = false;
	let search = '';

	export let showWizard = false;

	onMount(async () => {
		await core.initPage();
		console.log($AccountsInterface.states.showWallets);
		isMounted = true;

		if (
			$AccountsInterface.objects.banks.length == 0 &&
			$AccountsInterface.objects.wallets.length == 0 &&
			$AccountsInterface.objects.apps.length == 0 &&
			$AccountsInterface.objects.cards.length == 0
		) {
			emptyResults = true;
		}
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
		console.log(target);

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

	const getContextMenu = (a, type) => {
		let array = [
			a.typeAccount == 'debitcard' ? { text: 'Fund Card', value: '1', onClick: () => $goto('/transfer') } : null,
			(a.isTransferAllowed || a.typeAccount == 'debitcard' || a.typeAccount == 'aconnector') && !a.multiCoin && !a.nftStore && a.typeAccount != 'apiconnector'
				? { text: 'Account Activity', value: '0', onClick: () => accountActivity(a) }
				: null,
			a.isDefault ? { text: 'Pay Bills', value: '1', onClick: () => $goto('/pay') } : null,
			a.isDepositAllowed ? { text: 'Deposit Funds', value: '2', onClick: () => coreDashboard.details(a) } : null,
			a.isTransferAllowed ? { text: 'Transfer Funds', value: '4', onClick: () => transferFromAccount(a.id) } : null,

			a.typeAccount != 'aconnector' && a.typeAccount != 'apiconnector' && a.blockchainInternalURL && a.isBB && !a.isCreditAccount
				? {
						text: 'Internal Blockchain',
						value: '5',
						onClick: () => window.open(a.blockchainInternalURL, '_blank'),
				  }
				: null,
			a.typeAccount != 'aconnector' && a.typeAccount != 'apiconnector' && a.blockchainExternalURL && !a.isCreditAccount && a.type != 6
				? {
						text: a.isBB ? 'External Blockchain' : 'View Blockchain',
						value: '6',
						onClick: () => window.open(a.blockchainExternalURL, '_blank'),
				  }
				: null,
			{},
			!a.isCreditAccount ? { text: 'Edit Account', value: a.id, onClick: () => core.edit(a, type) } : null,
			!a.isDefault && a.typeAccount != 'rewardsa' && !a.isCreditAccount
				? // ? { text: 'Delete Account', value: a.id, onClick: () => core.deleteAccount(a), class: 'text-danger' }
				  { text: 'Delete Account', value: a.id, onClick: () => coreDashboard.deleteApp(a, true), class: 'text-danger' }
				: null,
		];
		return array;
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
					<div class="d-flex flex-row justify-content-between align-items-center w100">
						<div class="d-flex">
							{#if !emptyResults}
								<Dropdown
									bind:selectedValue={filterAccounts}
									items={getCategories()}
									on:select={() => {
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
								<div class="mb-1 d-flex justify-content-between align-items-center wallets_title" class:mb-4={$AccountsInterface.states.showWallets == false}>
									<h5 class="flex-2 mb-0">
										<Button
											kind="default round"
											className="p0 br-100 newAccountWizard_btn dash_setBtn me-1"
											size="14px"
											icon={$AccountsInterface.states.showWallets == true ? 'minus' : 'add-plus'}
											iconSize="8px"
											onClick={() => core.toggleList('wallets')} /> Wallets <small class="text-muted">({$AccountsInterface.ui.w_count})</small>
									</h5>
								</div>
								<div class="{$AccountsInterface.states.showWallets == true ? '' : 'd-none'} wallets">
									<DataGrid mobileFlex={false} mobileColumnsIndex="0,6" kind="minimal" flex={true} className="mb-3" componentClass="tlf gap-2">
										<Device type="desktop,tablet">
											<div class="g-h">
												<div class="g-c w10 nowrap">Pinned</div>
												<div class="g-c flex-2">Name</div>
												<div class="g-c">Coin</div>
												<div class="g-c justify-content-center">Transfers</div>
												<div class="g-c justify-content-end">Balance</div>
												<div class="g-c action" />
											</div>
										</Device>
										{#each $AccountsInterface.objects.wallets as wallet, i}
											<div class="account_wrp">
												<div class="accounts_w">
													<div class="g-r flex-wrap account_i align-items-center ss c-p" class:mb-0={wallet.multiCoin} on:click={(el) => accountClick(el, i, 'wallet')}>
														<div class="g-c w10 nowrap">
															<Button
																className="pinButton"
																icon={wallet.favorite ? 'pin-unset' : 'pin-set'}
																kind={wallet.favorite ? 'success' : 'default'}
																iconSize="xs"
																onClick={() => core.unpin(wallet)} />
														</div>
														<div class="g-c mor3 flex-2">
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

														<div class="g-c mor3 flex-1">
															{#if !wallet.multiCoin}
																{#if wallet.coins.length > 0}
																	<SvgIcon coinCode={wallet.coins[0].coinCode} showCoinCode={true} size={26} />
																{:else}
																	-
																{/if}
															{:else}
																<div class="d-flex align-items-center">
																	<ColorCircle text={'Multi Coin'} size={26} />
																	<span class="ms-1 nowrap lh-1 fs90 mfs80">MultiCoin</span>
																</div>
															{/if}
														</div>
														<div class="g-c mor3 flex-1 justify-content-center">
															<SvgIcon className={wallet.isTransferAllowed ? 'text-success' : 'text-warning'} icon={wallet.isTransferAllowed ? 'check' : 'cross'} />
														</div>
														<div class="g-c mor3 flex-1 justify-content-end">
															<span class="t-6">
																{FormatString.Currency(wallet.balanceFiat)}
															</span>
															<!-- <SvgIcon className={wallet.checkBalance ? 'text-success' : 'text-warning'} icon={wallet.checkBalance ? 'check' : 'cross'} /> -->
														</div>
														<div class="g-c action">
															<div class="d-flex gap-1 justify-content-end ">
																{#if wallet.multiCoin}
																	<div class="d-flex align-items-center justify-content-center" style="width:40px;margin-left: 5px;">
																		<SvgIcon icon={wallet.showSubAccounts ? 'arrow-up' : 'arrow-down'} size={16} />
																	</div>
																{/if}
																{#if !wallet.nftStore && !wallet.multiCoin}
																	<Context items={getContextMenu(wallet, 'wallet')} />
																{/if}
															</div>
														</div>
													</div>
													<!-- SUB ACCOUNTS MULTI WALLETS -->
													{#if wallet.subAccounts && wallet.subAccounts.length > 0}
														<div
															class="mw_wrp d-flex flex-column gap-2 algn-self-center justify-content-between AlignCenter text-start align-items-center p-r {wallet.showSubAccounts
																? 'w100'
																: 'w98'}"
															class:active={wallet.showSubAccounts}>
															{#if wallet.showSubAccounts}
																<div class="d-flex w100 flex-column gap-2">
																	{#each wallet.subAccounts as sub, i}
																		{#if sub.coins && sub.coins.length}
																			<!-- transition:fly|local={{ duration: 160 + (i > 5 ? 250 : i * 50), y: -25 }} -->
																			<div class="mw_i dt bg-white ss br-100 p-1 ps-2 pe-3 w100 c-p" on:click={(el) => console.log(el, sub)}>
																				<div class="d-flex justify-content-around align-items-center gap-3">
																					<div class="d-flex flex-row align-items-center gap-2 w25">
																						<span on:click={() => console.log(sub)}>
																							<SvgIcon coinCode={sub.coins[0].coinCode} showCoinCode={false} size={26} />
																						</span>
																						<div class="d-flex flex-column align-items-start">
																							<span class="lh-1 t-6">{sub.displayNameDashboard}</span>
																						</div>
																					</div>
																					<div class="flex-1">
																						<span class="lh-1" style="margin-bottom: 2px;">{sub.address}</span>
																					</div>
																					<div class="d-flex flex-row align-items-center justify-content-center">
																						<span class="t-6 lh-1" style="margin-bottom: 2px;">{FormatString.Currency(sub.coins[0].balanceFiat)}</span>
																						<!-- <span class="lh-1">{sub.coins[0].balanceCoin} {sub.coins[0].coinCodeDisplay}</span> -->
																						<Context
																							className="text-start"
																							kind="white"
																							size="xs"
																							items={[
																								// sub.typeAccount != "apiconnector" ? {text: "Account Overview", value: "0", onClick: () => core.details(sub)} : null,
																								sub.typeAccount != 'apiconnector'
																									? { text: 'Account Activity', value: '0', onClick: () => accountActivity(sub) }
																									: null,
																								sub.isDefault ? { text: 'Pay Bills', value: '1', onClick: () => $goto('/pay') } : null,
																								sub.isDepositAllowed
																									? { text: 'Deposit Funds', value: '2', onClick: () => coreDashboard.details(sub) }
																									: null,
																								sub.isTransferAllowed
																									? { text: 'Transfer Funds', value: '4', onClick: () => transferFromAccount(sub.id) }
																									: null,
																								{},
																								sub.typeAccount != 'bankconnector' &&
																								sub.typeAccount != 'apiconnector' &&
																								sub.blockchainInternalURL &&
																								sub.isBB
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
																								{ text: 'Edit Account', value: sub.id, onClick: () => core.edit(wallet, 'wallet') },
																							]} />
																					</div>
																				</div>
																			</div>
																		{/if}
																	{/each}
																</div>
															{/if}

															<span
																class="mw_exp w100 db text-center fs75 t-6 text-muted-light ns c-p d-flex justify-content-center align-content-center gap-2"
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
								<div class="mb-1 d-flex justify-content-between apps_title" class:mb-4={!$AccountsInterface.states.showApps}>
									<h5 class="flex-2 mb-0">
										<Button
											kind="default round"
											className="p0 br-100 newAccountWizard_btn dash_setBtn me-1"
											size="14px"
											icon={$AccountsInterface.states.showApps ? 'minus' : 'add-plus'}
											iconSize="8px"
											onClick={() => core.toggleList('apps')} />
										API Connectors <small class="text-muted">({$AccountsInterface.ui.a_count})</small>
									</h5>
								</div>
								<div class="{$AccountsInterface.states.showApps ? '' : 'd-none'} apps">
									<DataGrid mobileFlex={false} mobileColumnsIndex="0,6" kind="minimal" flex={true} className="mb-3" componentClass="tlf gap-2">
										<Device type="desktop,tablet">
											<div class="g-h">
												<div class="g-c w10 nowrap">Pinned</div>
												<div class="g-c flex-2">Name</div>
												<div class="g-c">API Key</div>
												<div class="g-c action" />
											</div>
										</Device>
										{#each $AccountsInterface.objects.apps as app}
											<div class="account_wrp">
												<div class="g-r flex-wrap align-items-center ss c-p account_i">
													<div class="g-c w10 nowrap">
														<Button
															icon={app.favorite ? 'pin-unset' : 'pin-set'}
															kind={app.favorite ? 'success' : 'default'}
															iconSize="xs"
															onClick={() => core.unpin(app)} />
													</div>
													<div class="g-c mor3 flex-2">
														<div class="acc_n d-flex flex-column">
															<span class="fs80 mfs70 text-muted acc_typename lh-1">
																{getKeyByValue(exchangeTypes, app.app[0].exchangeID)}
															</span>
															<span class="t-6 fs100 mfs90 lh-sm acc_name">{app.displayName}</span>
														</div>
													</div>
													<div class="g-c mor3 flex-1">
														{app.app[0].apiKey}
													</div>
													<div class="g-c action">
														<div class="d-flex gap-1 justify-content-end">
															<Context items={getContextMenu(app, 'apps')} />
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
								<div class="mb-1 d-flex justify-content-between banks_title" class:mb-4={!$AccountsInterface.states.showBanks}>
									<h5 class="flex-2 mb-0">
										<Button
											kind="default round"
											className="p0 br-100 newAccountWizard_btn dash_setBtn me-1"
											size="14px"
											icon={$AccountsInterface.states.showBanks ? 'minus' : 'add-plus'}
											iconSize="8px"
											onClick={() => core.toggleList('banks')} />
										Bank Connectors <small class="text-muted">({$AccountsInterface.ui.b_count})</small>
									</h5>
								</div>
								<div class="{$AccountsInterface.states.showBanks ? '' : 'd-none'} banks">
									<DataGrid mobileFlex={false} mobileColumnsIndex="0,6" kind="minimal" flex={true} className="mb-3" componentClass="tlf gap-2">
										<Device type="desktop,tablet">
											<div class="g-h">
												<div class="g-c flex-1">Name</div>
												<div class="g-c">API Key</div>
												<div class="g-c action" />
											</div>
										</Device>
										{#each $AccountsInterface.objects.banks as bank}
											<div class="account_wrp">
												<div class="g-r flex-wrap align-items-center ss">
													<div class="g-c mor3 flex-1 banks_item">
														<div class="acc_n d-flex flex-column ps-3">
															<span class="t-6 fs100 mfs90 lh-sm acc_name">{bank.name}</span>
														</div>
													</div>
													<div class="g-c mor3 flex-1 banks_item">
														{bank.institutionName}
													</div>
													<div class="g-c action">
														<div class="d-flex gap-1 justify-content-end">
															<!-- <Context items={getContextMenu(bank, 'banks')} /> -->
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
								<div class="mb-1 d-flex justify-content-between cards_title" class:mb-4={!$AccountsInterface.states.showCards}>
									<h5 class="flex-2 mb-0">
										<Button
											kind="default round"
											className="p0 br-100 newAccountWizard_btn dash_setBtn me-1"
											size="14px"
											icon={$AccountsInterface.states.showCards ? 'minus' : 'add-plus'}
											iconSize="8px"
											onClick={() => core.toggleList('cards')} />
										Debit Cards <small class="text-muted">({$AccountsInterface.ui.c_count})</small>
									</h5>
								</div>
								<div class="{$AccountsInterface.states.showCards ? '' : 'd-none'} cards">
									<DataGrid mobileFlex={false} mobileColumnsIndex="0,6" kind="minimal" flex={true} className="mb-3" componentClass="tlf gap-2">
										<Device type="desktop,tablet">
											<div class="g-h">
												<div class="g-c w10 nowrap">Pinned</div>
												<div class="g-c flex-2">Name</div>
												<div class="g-c">Number</div>
												<div class="g-c action" />
											</div>
										</Device>
										{#each $AccountsInterface.objects.cards as bank, i}
											<div class="account_wrp">
												<div class="g-r flex-wrap align-items-center ss c-p account_i" on:click={(el) => accountClick(el, i, 'card')}>
													<div class="g-c w10 nowrap">
														<Button
															icon={bank.favorite ? 'pin-unset' : 'pin-set'}
															className="pinButton"
															kind={bank.favorite ? 'success' : 'default'}
															iconSize="xs"
															onClick={() => core.unpin(bank)} />
													</div>
													<div class="g-c mor3 flex-2">
														<div class="acc_n d-flex flex-column">
															<span class="fs80 mfs70 text-muted acc_typename lh-1">
																{bank.app[0].bankName}
															</span>
															<span class="t-6 fs100 mfs90 lh-sm acc_name">{bank.name}</span>
														</div>
													</div>
													<div class="g-c mor3 flex-1">
														{bank.app[0].bankID}
													</div>
													<div class="g-c action">
														<div class="d-flex gap-1 justify-content-end">
															<Context items={getContextMenu(bank, 'cards')} />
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
											showWizard = true;
										}} />
								</div>
							</div>
						{/if}
					</div>
				</div>
			</div>
		</div>
	</div>
	{#if showWizard}
		<Wizard
			reinitAccountsOnDestroy={false}
			onMountURLParameter={null}
			onDestroyURLParameter={null}
			bind:open={showWizard}
			on:close={() => {
				handleClose(false);
			}}
			showTabs={true} />
	{/if}
{:else}
	<div class="container">
		<ActivityLoader />
	</div>
{/if}

{#if $AccountsInterface.states.showEdit}
	<EditAccount editType={$AccountsInterface.objects.editType} data={$AccountsInterface.objects.editItem} handleClose={() => handleClose(false)} saveAccount={() => core.updateAccount()} />
{/if}

<style>
	:global(.brd025) {
		border-radius: 0.25rem !important;
	}
	:global(.dataGrid.flex .g-r .g-c:not(.banks_item)) {
		padding: 0 !important;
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

	@media (min-width: 992px) {
		.account_i:hover,
		.account_i:hover .g-c {
			background: var(--bg-whitesmoke) !important;
		}
	}
</style>
