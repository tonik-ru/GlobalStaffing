<script lang="ts">
	import { RecurringModals } from '$lib/components/modals/recurringModals';
	import Button from '$lib/components/elements/Button.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { device } from '$lib/services/utilities/general';
	import { permissions } from '$lib/services/utilities/permissions';
	import { deleteParams, gotoAdvanced, reservedURLParameters } from '$lib/services/utilities/urls';
	import { accounts, accountsIncludingSub, route } from '$lib/services/utilities/stores';
	import WalletGroupLoader from '../loaders/components/WalletMenuLoader.svelte';
	import { Accounts, getAccounts, AccountsInterface, TotalBalanceViewInterface, AccountsGasMatrix } from './services';
	import { headerInterface } from '$lib/components/Header/services';
	import { onMount } from 'svelte';
	import AccountDetails from './AccountDetails.svelte';
	import { AccountsManagePageInterface, AppSettingsInterface } from '../Accounts/services';
	import Wizard from '../Accounts/Wizard.svelte';
	import { page } from '$app/stores';
	import { afterNavigate } from '$app/navigation';

	import EditAccount from '../Accounts/EditAccount.svelte';
	import EditApp from '../Accounts/EditApp.svelte';
	import DashboardToolBar from '$lib/components/Dashboard/components/DashboardToolBar.svelte';
	import BalanceViewer from '$lib/components/Dashboard/components/BalanceViewer.svelte';
	import TotalBalance from '$lib/components/Dashboard/TotalBalance.svelte';
	import type Sortable from 'sortablejs';
	import { DashboardFilters, DashboardWallets, DashboardWalletsSearchFiltered, DashboardWalletsHiddenByIndex } from './services';
	import Storage from '$lib/services/utilities/storage';
	import Wallet from './Wallet.svelte';

	let core = new Accounts(),
		_sortable: Sortable,
		accountsGasMatrix = new AccountsGasMatrix(),
		isMounted = false;

	const storage = new Storage();
	const recurringModals = new RecurringModals();

	onMount(async () => {
		if (!$accounts.length) {
			await getAccounts({ cache: true });
		}
		$DashboardWallets = structuredClone($accounts);
		if (!$accountsIncludingSub.length) {
			await getAccounts({
				forceRerender: false,
				loader: false,
				returnIncludingSubAccounts: true,
				cache: true
			});
		}
		await core.getStoredFilters();
		$AccountsInterface.ui.filters = { ...$AccountsInterface.ui.filters, ...((await core.getStoredFilters()) || new DashboardFilters()) };
		await core.sortBy();
		let autoHideZeroAccounts = false;

		if ($accounts.length > 30) {
			autoHideZeroAccounts = true;
		}

		if (autoHideZeroAccounts) {
			setAutoHideZeroAccounts();
		}

		if ($route.params[reservedURLParameters.accounts_wizard_key] == reservedURLParameters.accounts_wizard_value.wallet) {
			$headerInterface.ui.openWizard = true;
		}
		if ($route.params[reservedURLParameters.account_id_key]) {
			let id = Number($route.params[reservedURLParameters.account_id_key]);
			let account = $accountsIncludingSub.find((i: iAccountView3) => i.id == id);
			if (account) {
				core.details(account);
			} else {
				let params = deleteParams({ [reservedURLParameters.account_id_key]: null }, true);
				gotoAdvanced($page.url.pathname, params, { replaceState: true, replaceParams: true });
			}
		}

		await accountsGasMatrix.gasBalancesRequest($accountsIncludingSub);

		isMounted = true;
	});

	let balanceFilterRef: Input, sortResults: (number | iAccountView3)[] | undefined, unmaskTmr: NodeJS.Timeout;

	$: if ($AccountsInterface.ui.filters && $AccountsInterface.ui.filters.rememberFilter) core.storeFilters();
	$: anyFilter = $AccountsInterface.ui.filters.filteringAssets || $AccountsInterface.ui.filters.balanceFilter.isActive;
	$: if ($accounts) {
		$DashboardWallets = structuredClone($accounts);
	}

	let searchTriggerTmr: NodeJS.Timeout;
	let isSearching = false;
	let hasInitialResults = false;
	$: if ($AccountsInterface.ui.searchString) {
		if (!isSearching) {
			isSearching = true;
			clearTimeout(searchTriggerTmr);
			searchTriggerTmr = setTimeout(() => {
				isSearching = false;
			}, 300);
		}
	} else {
		isSearching = false;
		hasInitialResults = false;
	}

	$: if (Array.isArray($DashboardWalletsSearchFiltered) && $DashboardWalletsSearchFiltered.length) {
		hasInitialResults = true;
	}

	const enableSortable = async () => {
		$AccountsInterface.ui.dashSettings = !$AccountsInterface.ui.dashSettings;

		if ($AccountsInterface.ui.dashSettings) {
			import('sortablejs').then((module) => {
				let Sortable = module.default;
				setTimeout(() => {
					var el: HTMLElement | undefined = (document.querySelector('#accountsList') as HTMLElement) || undefined;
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
				_sortable?.option('disabled', true);
			}
			if (sortResults) {
				await getAccounts({ forceRerender: true, cache: true, forceNewCache: true });
			}
			sortResults = undefined;
		}

		await getAccounts({ cache: true, forceNewCache: false });
	};

	const handleBalanceFilter = () => {
		clearTimeout(unmaskTmr);
		unmaskTmr = setTimeout(() => {
			if ($AccountsInterface.ui.filters.balanceFilter.filterAmount) {
				$AccountsInterface.ui.filters.balanceFilter.isActive = true;
			} else {
				$AccountsInterface.ui.filters.balanceFilter.isActive = false;
			}
			core.storeFilters();
		}, 50);
	};

	const setAutoHideZeroAccounts = () => {
		$AccountsInterface.ui.filters.balanceFilter.isActive = true;
		if (balanceFilterRef) {
			balanceFilterRef.value = $AccountsInterface.ui.filters.balanceFilter.filterAmount;
		}
	};

	const handleNewAccount = () => {
		if ($permissions.wallets) {
			$headerInterface.ui.openWizard = true;
		} else {
			recurringModals.noPermissions();
		}
	};

	afterNavigate(() => {
		if (!$headerInterface.ui.openWizard && $route.params[reservedURLParameters.accounts_wizard_key] == reservedURLParameters.accounts_wizard_value.wallet) {
			$headerInterface.ui.openWizard = true;
		}
	});
</script>

{#if $headerInterface.ui.openWizard}
	<Wizard bind:open={$headerInterface.ui.openWizard} />
{/if}

{#if isMounted}
	<!-- WALLETS TOP BAR WITH BALANCE AND FILTERS-->
	<div class="dash_hdr_w d-flex {!$device.desktop ? 'flex-column gap-0 jc-c' : 'flex-row mb-4 gap-3'} ai-c w100" class:dashSettings={$AccountsInterface.ui.dashSettings}>
		{#if $device.desktop}
			<div class="float-start d-flex me-auto ai-s jc-s">
				<div
					class="d-flex flex-row flex-1 gap-1 h-default p-2 b-r c-p"
					on:click={() => ($TotalBalanceViewInterface.open = true)}
					on:keyup={() => ($TotalBalanceViewInterface.open = true)}
					role="button"
					tabindex="0"
				>
					<div class="text-start">
						<span class="db fs130 t-6 lh-1 mb-1">
							{FormatString.Currency($AccountsInterface.ui.dashSettings ? $AccountsInterface.objects.accountsTotalIncludingHidden : $AccountsInterface.objects.accountsTotal)}
						</span>
						<span class="db text-muted fs80 w100 lh-1 nowrap mt-1">Total Balance</span>
					</div>

					<Button icon="graph" iconSize={11} kind="default wire" className="px-2 py-1 ha align-self-start mt--1" />
				</div>
			</div>
		{/if}

		<div class={!$device.desktop ? 'w100 flex-1' : ''}>
			{#if !$device.desktop}
				<div
					class="dash_m_balance d-flex flex-column jc-c ai-c py-4"
					on:click={() => ($TotalBalanceViewInterface.open = true)}
					on:keypress={() => ($TotalBalanceViewInterface.open = true)}
					role="button"
					tabindex="0"
				>
					<span class="db fs120 mfs200 t-bold lh-1 mb-2 bg-panels-text">{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span>
					<span class="db text-muted fs70 mt-1 w100 lh-1 nowrap text-center text-lg-start bg-panels-text">Total Available Balance</span>
				</div>
				<BalanceViewer />
			{/if}
			<div class="dash_toolbar d-flex flex-row gap-2 dash_settings_tb jc-between justify-content-lg-end px-3 px-lg-0 pb-3 pb-lg-0">
				{#if $device.desktop}
					<DashboardToolBar bind:core bind:AccountsInterface={$AccountsInterface} bind:anyFilter bind:balanceFilterRef {handleBalanceFilter} {enableSortable} />
				{/if}
				<span class="d-flex flex-row gap-2 ai-c" on:click={handleNewAccount} on:keypress={handleNewAccount} role="button" tabindex="0">
					<Button
						kind={$device.desktop ? 'primary' : 'none'}
						className="p0 br-100 dash_setBtn cnw_btn ss msn"
						icon="add-plus"
						size="md"
						iconSize={$device.desktop ? 14 : 14}
						data-tip="New Wallet/Connector"
					/>
					{#if !$device.desktop}
						<span class="fs100 lh-1 bg-panels-text t-6" style="opacity: 0.8">New Wallet</span>
					{/if}
				</span>
			</div>
		</div>
	</div>

	<!-- LIST OF ACCOUNTS-->

	{#if $DashboardWallets.length > 0}
		{#if !$device.desktop}
			<div class="d-flex flex-row gap-1 jc-between ai-c mt-2">
				<span class="text-start fs130 t-6 w100 m0 lh-md px-0 py-3">{$AccountsInterface.ui.dashSettings ? 'All' : 'Pinned'} Wallets</span>
				<DashboardToolBar bind:core bind:AccountsInterface={$AccountsInterface} bind:anyFilter bind:balanceFilterRef {handleBalanceFilter} {enableSortable} />
			</div>
		{/if}
		<div
			id="accountsList"
			class="d-flex {!$device.desktop ? 'gap-2 ' : $AccountsInterface.ui.dashSettings ? 'gap-2' : 'gap-3'} flex-column accounts_w mb-4"
			class:gap-0={$AccountsInterface.ui.dashSettings || $AccountsInterface.ui.largeList}
			class:dashSettings={$AccountsInterface.ui.dashSettings}
			class:ns={$AccountsInterface.ui.dashSettings}
		>
			{#if ($AccountsInterface.ui.searchString || isSearching) && hasInitialResults}
				{#if Array.isArray($DashboardWalletsSearchFiltered) && $DashboardWalletsSearchFiltered.length}
					{#each $DashboardWalletsSearchFiltered as a, i}
						<Wallet bind:account={a} />
					{/each}
				{:else}
					<div class="d-flex flex-column w100 ai-c jc-c p-4 mt-2 b-1 b-r gap-3">
						<span class="fs100 lh-1 t-6">No Search Results</span>
						<Button text="Clear Search" size="xs" kind="default" className="btn-w1" onClick={() => ($AccountsInterface.ui.searchString = '')} />
					</div>
				{/if}
			{:else if $DashboardWallets.length}
				{#if $DashboardWalletsHiddenByIndex.length === $DashboardWallets.length}
					<div class="d-flex flex-column w100 ai-c jc-c p-4 mt-2 b-1 b-r gap-3">
						<span class="fs100 lh-1 t-6">No Search Results</span>
						<Button text="Clear Filters" size="xs" kind="default" className="btn-w1" onClick={() => core.clearFilters()} />
					</div>
				{:else}
					{#each $DashboardWallets as a, i}
						{#if core.showAccount(a, $AccountsInterface, i)}
							<Wallet bind:account={a} />
						{/if}
					{/each}
				{/if}
			{:else}
				<div class="d-flex flex-column w100 ai-c jc-c p-4 mt-2 b-1 b-r gap-3">
					<span class="fs100 lh-1 t-6">No Search Results</span>
					<Button text="Clear Search" size="xs" kind="default" className="btn-w1" onClick={() => ($AccountsInterface.ui.searchString = '')} />
				</div>
			{/if}
		</div>
	{:else if !isMounted}
		<WalletGroupLoader />
	{/if}
{:else}
	<WalletGroupLoader />
{/if}

{#if $AccountsInterface.objects.details}
	<AccountDetails open={$AccountsInterface.objects.details} data={$AccountsInterface.objects.detailsData} on:close={core.detailsClose} />
{/if}

{#if $AccountsManagePageInterface.accountEditInterface.open}
	<EditAccount bind:open={$AccountsManagePageInterface.accountEditInterface.open} dashboard />
{/if}

{#if $AppSettingsInterface.ui.open}
	<EditApp bind:open={$AppSettingsInterface.ui.open} />
{/if}

{#if $TotalBalanceViewInterface.open}
	<Modal bind:open={$TotalBalanceViewInterface.open} kind="crystal" message width={900} title="Total Balance Analysis" centerAlign={false}>
		<TotalBalance />
	</Modal>
{/if}

<style>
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
		background: url('/assets/content/icons/icons/checkbox-empty.svg') center center no-repeat;
		background-size: 16px;
		opacity: 0.4;
	}
	:global(.dashScope .gs_cm_item.active:before) {
		background: url('/assets/content/icons/icons/checkbox-full.svg') center center no-repeat;
		opacity: 0.8;
	}

	:global(html[data-theme='dark'] .dashScope .gs_cm_item:before) {
		background: url('/assets/content/icons/icons/checkbox-white-empty.svg') center center no-repeat;
	}
	:global(html[data-theme='dark'] .dashScope .gs_cm_item.active:before) {
		background: url('/assets/content/icons/icons/checkbox-white-full.svg') center center no-repeat;
	}

	:global(.dash_setBtn) {
		width: var(--control-size-md);
		min-width: var(--control-size-md) !important;
	}

	.accounts_w {
		transition: gap 0.2s ease;
	}

	/* ==========================================================================
	MOBILE  AND TABLET ONLY
	========================================================================== */
	@media only screen and (max-width: 991px) {
		.dash_hdr_w {
			min-height: 130px;
			background: var(--bg-panels);
			border-radius: 25px;
		}
		.accounts_w {
			position: relative;
		}
		.dash_toolbar {
			background: var(--bg-panels);
			position: relative;
			border-bottom-left-radius: 25px;
			border-bottom-right-radius: 25px;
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
