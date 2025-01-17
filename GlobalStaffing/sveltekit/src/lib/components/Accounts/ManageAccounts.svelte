<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Search, Context, ColorCircle, Grid, Ticket, Dropdown, SvgIcon, ToggleSwitch } from '$lib/services/elements';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { onMount } from 'svelte';
	import { AccountsInterface, Accounts, AccountsManagePageInterface, AppSettingsInterface } from './services';
	import { device, runA11yKeyup, assets, isProduction } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';
	import EditAccount from './EditAccount.svelte';
	import { Accounts as DashboardAccounts, AccountsInterface as AccountsDashboard } from '../Dashboard/services';
	import AccountDetails from '../Dashboard/AccountDetails.svelte';
	import Wizard from './Wizard.svelte';
	import { URLParams } from '$lib/services/utilities/urls';
	import { eAccountType, eExchangeTypes } from '$lib/services/misc/types';
	import { MPCKeysExportInterface, MPCKeysImportInterface } from '../MPC/services';
	import ExportKeys from '../MPC/ExportKeys.svelte';
	import ImportKeys from '../MPC/ImportKeys.svelte';
	import EditApp from './EditApp.svelte';
	import BBBadge from '../Dashboard/components/BBBadge.svelte';
	import Currency from '../elements/Currency.svelte';

	const core = new Accounts();

	let ref;

	let coreDashboard = new DashboardAccounts(),
		filterAccounts: eAccountType = eAccountType.IncomeWallet,
		isMounted = false,
		search = '';

	onMount(async () => {
		await core.initManagePage();

		// let _URLParams = new URLParams();
		// let typeParam: eAccountType = Number(_URLParams.getParam('type')) ?? eAccountType.IncomeWallet;
		// if (typeParam !== undefined) {
		// 	// let categories = getCategories();
		// 	let index = categories.findIndex((e) => {
		// 		return Number(e.value) == typeParam;
		// 	});
		// 	if (index > 0) {
		// 		filterAccounts = Number(typeParam);
		// 		await core.toggleList(typeParam);
		// 	}
		// }
		isMounted = true;
	});

	const handleClose = async (reload = true) => {
		if (reload == true) {
			await core.close();
			await core.initManagePage();
		} else {
			await core.closeModal();
		}
	};

	// const accountClick = (node: UI.mouseEventH, account: number, type: string) => {
	// 	let target = node ? (node.target as Element) : '';
	// 	if (
	// 		target &&
	// 		typeof target !== 'string' &&
	// 		(target.classList.contains('bbContext') || target.closest('.bbContext') || target.classList.contains('iconOnly') || target.closest('.bbToggleSwitch'))
	// 	) {
	// 		return;
	// 	} else if ($AccountsManagePageInterface.accounts.wallets[account].typeAccount == 'apiconnector') {
	// 		return;
	// 	}

	// 	if ($AccountsManagePageInterface.accounts.wallets[account].multiCoin) {
	// 		$AccountsManagePageInterface.accounts.wallets[account].showSubAccounts = !$AccountsManagePageInterface.accounts.wallets[account].showSubAccounts;
	// 		// $accounts = $accounts;
	// 	} else {
	// 		let dt = type == 'wallet' ? $AccountsManagePageInterface.accounts.wallets[account] : $AccountsManagePageInterface.accounts.cards[account];
	// 		coreDashboard.details(dt);
	// 	}
	// };

	// const getCategories = () => {
	// 	let categories = [{ text: 'All', value: 1 }];
	// 	if ($AccountsManagePageInterface.accounts.wallets.length > 0) {
	// 		categories.push({ text: 'Wallets', value: 2 });
	// 	}
	// 	if ($AccountsManagePageInterface.accounts.apps.length > 0) {
	// 		categories.push({ text: 'API Connectors', value: 3 });
	// 	}
	// 	if ($AccountsManagePageInterface.accounts.banks.length > 0) {
	// 		categories.push({ text: 'Bank Connectors', value: 4 });
	// 	}
	// 	if ($AccountsManagePageInterface.accounts.cards.length > 0) {
	// 		categories.push({ text: 'Debit Cards', value: 5 });
	// 	}
	// 	return categories;
	// };

	const handleKeyUp = (e: UI.keyboardEventH, toggleList: Function, type: string) => {
		runA11yKeyup(e, toggleList, type);
	};

	const handleKeyUp2 = (e: UI.keyboardEventH, wallet: iAccountView3) => {
		runA11yKeyup(e, () => {
			!wallet.showSubAccounts ? (wallet.showSubAccounts = true) : (wallet.showSubAccounts = false);
		});
	};

	const handleClick = (el: UI.mouseEventH, i: number, type: string) => {
		// accountClick(el, i, type);
	};

	const getExChangeType = (app) => {
		return eExchangeTypes[app.app[0].exchangeID as Payments.exchangeTypes];
	};

	const displayAccountsCategories = {
		wallet: 'Wallets',
		app: 'API Connectors',
		bank: 'Bank Connectors',
		card: 'Debit Cards'
	};
</script>

{#if $AccountsDashboard.objects.details}
	<AccountDetails open={$AccountsDashboard.objects.details} data={$AccountsDashboard.objects.detailsData} on:close={coreDashboard.detailsClose} />
{/if}

{#if isMounted}
	<div class="d-flex flex-column gap-4">
		<div class="d-flex flex-row jc-between ai-c w100">
			<div class="d-flex">
				<!-- <Dropdown
							bind:selectedValue={filterAccounts}
							items={getCategories()}
							on:select={(e) => {
								core.toggleList(filterAccounts);
							}}
						/> -->
			</div>
			<div class="d-flex gap-3">
				<Search componentClass="b-r b-1 no-shadow" on:complete={() => core.afterSearch()} bind:searchString={search} element="accounts_w" child="account_wrp" className="d-flex" />

				<Context
					items={[
						{ text: 'Export Cold Wallet Keys', value: 1, onClick: () => ($MPCKeysExportInterface.open = true) },
						{ text: 'Import Cold Wallet Keys', value: 1, onClick: () => ($MPCKeysImportInterface.open = true) }
					]}
				/>
			</div>
		</div>

		<div class="accounts_w row g-2 g-xxl-2">
			<!-- {console.log(...Object.values($AccountsManagePageInterface.accounts))} -->
			{#each $AccountsManagePageInterface.accounts as wallet, i}
				{#if $AccountsManagePageInterface.accounts.filter((i) => i._type === wallet._type).length && $AccountsManagePageInterface.accounts.filter((i) => i._type === wallet._type)[0] === wallet}
					<div class="fs100 t-6 d-flex {wallet._type === 'wallet' ? 'mt-0' : 'mt-4'}">
						{displayAccountsCategories[wallet._type]}
					</div>
				{/if}
				<div class="account_wrp col-12 col-md-12 col-xxl-12">
					<div class="db w100 ss p-0 bg-white b-r b-1">
						<div class="d-flex ai-c jc-c gap-2 py-2 px-3">
							<div
								class="align-self-center justify-self-center"
								data-tip={wallet.isDefault || wallet.investType > 0 ? '' : wallet.favorite ? 'Unpin Wallet From Dashboard' : 'Pin Wallet to Dashboard'}
							>
								<ToggleSwitch
									size="xs"
									className="mt-1"
									disabled={wallet.isDefault || wallet.investType > 0}
									disabledGrayscale={false}
									checked={wallet.favorite}
									on:change={() => core.pinChange(wallet)}
								/>
							</div>

							{#if !wallet.multiCoin}
								{#if wallet.coins.length > 0}
									<SvgIcon coinCode={wallet.coins[0].coinCode} showCoinCode={false} size={24} />
								{:else}
									-
								{/if}
							{:else}
								<div class="d-flex ai-c">
									<ColorCircle text="MC" size={26} />
								</div>
							{/if}

							<div class="acc_n d-flex flex-column">
								<span class="fs80 mfs70 text-muted acc_typename lh-1">
									{wallet.typeName}
									{!wallet.isTransferAllowed && wallet.typeAccount != 'debitcard' && wallet.typeAccount != 'bankconnector' && !wallet.multiCoin && !wallet.nftStore ? ' | View Only' : ''}
									{#if wallet.isBB}
										<BBBadge style="top:-1px;" />
									{/if}
								</span>
								<span class="t-6 fs90 lh-sm acc_name">{wallet.displayName}</span>
							</div>

							<div class="d-flex flex-column ms-auto total text-end">
								<span class="t-6 fs85 nowrap">
									<Currency amount={wallet.coins[0].balanceCoin} coinCode={wallet.coins[0].coinCode} forceCoinCode />
									<!-- {FormatString.Currency(wallet.coins[0].balanceCoin, {forceCrypto:true, showCurrency:true, currency:wallet.coins[0].coinCode})} -->
								</span>
								<span class="fs80 nowrap">
									<Currency approximateAmont amount={wallet.balanceFiat} forceCoinCode={false} />
								</span>
								<!-- <SvgIcon className={wallet.checkBalance ? 'text-success' : 'text-warning'} icon={wallet.checkBalance ? 'check' : 'cross'} /> -->
							</div>
							{#if !wallet.nftStore}
								<Context size="xs" kind="white" title={wallet.id ? `ID: ${wallet.id}` : `GroupID: ${wallet.GroupID}`} items={coreDashboard.generateAccountContextItems(wallet, true)} />
							{/if}
							<!-- <div class="g-c action jc-e">
									<div class="d-flex jc-e">
									</div>
								</div> -->
						</div>

						{#if wallet.subAccounts && wallet.subAccounts.length > 0}
							<div class="mw_wrp d-flex flex-column gap-1 algn-self-center jc-between AlignCenter text-start ai-c p-r w100" class:active={wallet.showSubAccounts}>
								{#if wallet.showSubAccounts}
									<div class="d-flex w100 flex-column gap-2">
										{#each wallet.subAccounts as sub, i}
											{#if sub.coins && sub.coins.length}
												<!-- transition:fly={{ duration: 160 + (i > 5 ? 250 : i * 50), y: -25 }} -->
												<div class="mw_i dt bg-white ss br-100 p-1 ps-2 pe-3 w100 c-p" on:keyup on:click={(e) => handleClick(e, i, 'wallet')} role="button" tabindex="0">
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
																title={sub.id ? `ID: ${sub.id}` : `GroupID: ${sub.GroupID}`}
																className="text-start"
																kind="white"
																size="xs"
																items={coreDashboard.generateSubAccountContextItems(sub, true)}
															/>
														</div>
													</div>
												</div>
											{/if}
										{/each}
									</div>
								{/if}

								<span
									class="mw_exp w100 db text-center fs75 t-6 text-muted-light ns c-p d-flex jc-c ac-c gap-2"
									role="button"
									tabindex="0"
									on:keyup={(e) => handleKeyUp2(e, wallet)}
									on:click={() => (!wallet.showSubAccounts ? (wallet.showSubAccounts = true) : (wallet.showSubAccounts = false))}
								>
									<span>{!wallet.showSubAccounts ? 'Expand Wallets' : 'Collapse Wallets'}</span>
								</span>
							</div>
						{/if}
					</div>
				</div>
			{/each}
		</div>
	</div>
{:else}
	<ActivityLoader />
{/if}

{#if $AccountsManagePageInterface.ui.showWizard}
	<Wizard
		advancedMode
		reinitAccountsOnDestroy={false}
		onMountURLParameter={null}
		onDestroyURLParameter={null}
		bind:open={$AccountsManagePageInterface.ui.showWizard}
		on:close={() => {
			handleClose(false);
		}}
	/>
{/if}

{#if $AccountsManagePageInterface.accountEditInterface.open}
	<EditAccount bind:open={$AccountsManagePageInterface.accountEditInterface.open} />
	<!-- on:close={() => handleClose(false)} on:submit={() => core.updateAccount()} -->
{/if}

{#if $AppSettingsInterface.ui.open}
	<EditApp bind:open={$AppSettingsInterface.ui.open} />
{/if}

{#if $MPCKeysExportInterface.open}
	<ExportKeys />
{/if}
{#if $MPCKeysImportInterface.open}
	<ImportKeys />
{/if}

<style>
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
		padding-top: 0px;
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
	@media (min-width: 768px) {
		.mw_wrp:not(.active) {
			transition: all 0.2s ease;
		}
		.mw_wrp:not(.active):hover {
			padding-top: 8px;
		}
		.mw_exp:hover {
			color: var(--bba-primary);
		}
	}

	@media (max-width: 767px), only screen and (max-width: 991px) and (orientation: landscape) {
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
		.account_i:hover,
		.account_i:hover .g-c {
			background: var(--bg-whitesmoke) !important;
		}
	}
</style>
