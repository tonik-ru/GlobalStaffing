<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import Search from '$lib/components/elements/Search.svelte';
	import Context from '$lib/components/elements/Context.svelte';
	import ColorCircle from '$lib/components/elements/ColorCircle.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';

	import ToggleSwitch from '$lib/components/elements/ToggleSwitch.svelte';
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
	import { protectGenericClickableElements } from '$lib/services/utilities/general';

	const core = new Accounts();

	let ref;

	let coreDashboard = new DashboardAccounts(),
		filterAccounts: eAccountType = eAccountType.IncomeWallet,
		isMounted = false,
		search = '';

	onMount(async () => {
		await core.initManagePage();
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

	const handleKeyUp = (e: UI.keyboardEventH, toggleList: Function, type: string) => {
		runA11yKeyup(e, toggleList, type);
	};

	const handleKeyUp2 = (e: UI.keyboardEventH, wallet: iAccountView3) => {
		runA11yKeyup(e, () => {
			!wallet.showSubAccounts ? (wallet.showSubAccounts = true) : (wallet.showSubAccounts = false);
		});
	};

	const handleClick = (el: UI.mouseEventH, wallet: iAccountView3) => {
		let approvalDate = wallet.approveDate && !String(wallet.approveDate).startsWith('000');
		let walletSigned = !wallet.coldStorageID || (wallet.coldStorageID && wallet.coldStorageApproveBy);
		if (approvalDate && walletSigned) {
			coreDashboard.details(wallet);
		}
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

<!-- {#if $AccountsDashboard.objects.details}
	<AccountDetails open={$AccountsDashboard.objects.details} data={$AccountsDashboard.objects.detailsData} on:close={coreDashboard.detailsClose} />
{/if} -->

{#if isMounted}
	<div class="flex flex-col gap-1">
		<div class="!w-full flex flex-row items-center justify-between">
			<div class="flex">
				<!-- <Dropdown
							bind:selectedValue={filterAccounts}
							items={getCategories()}
							on:select={(e) => {
								core.toggleList(filterAccounts);
							}}
						/> -->
			</div>
			<div class="flex gap-6">
				<Search componentClass="b-r b-1 no-shadow" on:complete={() => core.afterSearch()} bind:searchString={search} element="accounts_w" child="account_wrp" className="flex" />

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
					<div class="fs100 t-6 flex {wallet._type === 'wallet' ? 'mt-0' : 'mt-4'}">
						{displayAccountsCategories[wallet._type]}
					</div>
				{/if}
				<div class="account_wrp col-md-12 col-xxl-12 col-12">
					<div class="db !w-full ss b-r b-1 bg-white p-0">
						<div
							class="flex items-center justify-center gap-2 px-3 py-2"
							on:click={(e) => {
								if (protectGenericClickableElements(e)) {
									handleClick(e, wallet);
									!wallet.showSubAccounts ? (wallet.showSubAccounts = true) : (wallet.showSubAccounts = false);
								}
							}}
							on:keypress={(e) => {
								if (e.key === 'Enter' && protectGenericClickableElements(e)) {
									handleClick(e, wallet);
									!wallet.showSubAccounts ? (wallet.showSubAccounts = true) : (wallet.showSubAccounts = false);
								}
							}}
							role="button"
							tabindex="0"
						>
							<div class="self-center justify-self-center" data-tip={wallet.isDefault || wallet.investType > 0 ? '' : wallet.favorite ? 'Unpin Wallet From Dashboard' : 'Pin Wallet to Dashboard'}>
								{#if !wallet.isDefault && wallet.investType <= 0}
									<ToggleSwitch
										size="xs"
										className="mt-1"
										disabled={wallet.isDefault || wallet.investType > 0}
										disabledGrayscale={false}
										checked={wallet.favorite}
										on:change={() => core.pinChange(wallet)}
									/>
								{/if}
							</div>

							{#if !wallet.multiCoin}
								{#if Array.isArray(wallet.coins) && wallet.coins.length > 0}
									<SvgIcon coinCode={wallet.coins[0].coinCode} showCoinCode={false} size={24} />
								{:else}
									-
								{/if}
							{:else}
								<div class="flex items-center">
									<ColorCircle text="MC" size={26} />
								</div>
							{/if}

							<div class="acc_n flex flex-col">
								<span class="fs80 mfs70 text-muted acc_typename lh-1">
									{wallet.typeName}
									{!wallet.isTransferAllowed && wallet.typeAccount != 'debitcard' && wallet.typeAccount != 'bankconnector' && !wallet.multiCoin && !wallet.nftStore ? ' | View Only' : ''}
									{#if wallet.isBB}
										<BBBadge style="top:-1px;" />
									{/if}
								</span>
								<span class="t-6 fs90 lh-sm acc_name">{wallet.displayName}</span>
							</div>

							<div class="total ms-auto flex flex-col text-right">
								<span class="t-6 fs85 nowrap">
									<Currency amount={wallet?.coins?.[0].balanceCoin} coinCode={wallet?.coins?.[0].coinCode} forceCoinCode />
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
							<!-- <div class="g-c action justify-end">
									<div class="flex justify-end">
									</div>
								</div> -->
						</div>

						{#if wallet.subAccounts && wallet.subAccounts.length > 0}
							<div class="mw_wrp algn-self-center AlignCenter !w-full relative flex flex-col items-center justify-between gap-1 text-left" class:active={wallet.showSubAccounts}>
								{#if wallet.showSubAccounts}
									<div class="!w-full flex flex-col gap-2">
										{#each wallet.subAccounts as sub, i}
											{#if sub.coins && sub.coins.length}
												<!-- transition:fly={{ duration: 160 + (i > 5 ? 250 : i * 50), y: -25 }} -->
												<div
													class="mw_i dt ss br-100 !w-full c-p bg-white p-1 ps-2 pe-3"
													on:keyup={(e) => e.key === 'Enter' && handleClick(e, sub)}
													on:click={(e) => handleClick(e, sub)}
													role="button"
													tabindex="0"
												>
													<div class="jc-start flex items-center gap-6">
														<div class="flex flex-row items-center gap-2">
															<span>
																<SvgIcon coinCode={sub.coins[0].coinCode} showCoinCode={false} size={26} />
															</span>
															<div class="flex flex-col items-start">
																<span class="lh-1 t-6">{sub.displayNameDashboard}</span>
															</div>
															{#if $device.desktop}
																<span class="lh-1 fs90" style="margin-bottom: 2px;">{sub.address}</span>
															{/if}
														</div>
														<div class="ms-auto flex flex-row items-center justify-center">
															<span class="t-6 lh-1" style="margin-bottom: 2px;">{FormatString.Currency(sub.coins[0].balanceFiat)}</span>
															<!-- <span class="lh-1">{sub.coins[0].balanceCoin} {sub.coins[0].coinCodeDisplay}</span> -->
															<Context
																title={sub.id ? `ID: ${sub.id}` : `GroupID: ${sub.GroupID}`}
																className="text-left"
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
									class="mw_exp !w-full db fs75 t-6 text-muted-light ns c-p ac-c flex justify-center gap-2 text-center"
									role="button"
									tabindex="0"
									on:keyup={(e) => e.key === 'Enter' && handleKeyUp2(e, wallet)}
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

	@media (max-width: 992px) {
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
