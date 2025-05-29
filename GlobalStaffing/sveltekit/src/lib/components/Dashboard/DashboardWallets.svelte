<script lang="ts">
	import { eAccountsSortBy } from '$lib/services/misc/types';
	import { RecurringModals } from '$lib/components/modals/recurringModals';
	import Button from '$lib/components/elements/Button.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { device } from '$lib/services/utilities/general';
	import { permissions } from '$lib/services/utilities/permissions';
	import { deleteParams, gotoAdvanced, reservedURLParameters } from '$lib/services/utilities/urls';
	import { accounts, accountsIncludingSub, route, accountsWithBalance } from '$lib/services/utilities/stores';
	import WalletGroupLoader from '../loaders/components/WalletMenuLoader.svelte';
	import {
		Accounts,
		getAccounts,
		AccountsInterface,
		TotalBalanceViewInterface,
		DashboardGroups,
		DashboardGroupsStore,
		dashboardGroupSelect,
		DashboardGroupNewStore,
		dashboardGroupEdit,
		dashboardGroupNew
	} from './services';
	import { headerInterface } from '$lib/components/Header/services';
	import { onMount } from 'svelte';
	import { AccountsManagePageInterface, AppSettingsInterface } from '../Accounts/services';
	import Wizard from '../Accounts/Wizard.svelte';
	import { page } from '$app/stores';
	import { afterNavigate } from '$app/navigation';

	import Search from '$lib/components/elements/Search.svelte';
	import EditAccount from '../Accounts/EditAccount.svelte';
	import EditApp from '../Accounts/EditApp.svelte';
	import DashboardToolBar from '$lib/components/Dashboard/components/DashboardToolBar.svelte';
	import BalanceViewer from '$lib/components/Dashboard/components/BalanceViewer.svelte';
	import TotalBalance from '$lib/components/Dashboard/TotalBalance.svelte';
	import type Sortable from 'sortablejs';
	import { DashboardFilters } from './services';
	import Storage from '$lib/services/utilities/storage';
	import Wallet from './Wallet.svelte';
	import Filters from './components/Filters.svelte';

	let core = new Accounts(),
		_sortable: Sortable,
		isMounted = false;

	const dashboardGroups = new DashboardGroups();

	const storage = new Storage();
	const recurringModals = new RecurringModals();

	onMount(async () => {
		await dashboardGroups.initGroups();
		// if (!$accounts.length) {
		// 	await getAccounts({ cache: true });
		// }
		// if (!$accountsIncludingSub.length) {
		// 	await getAccounts({
		// 		forceRerender: false,
		// 		loader: false,
		// 		returnIncludingSubAccounts: true,
		// 		cache: true
		// 	});
		// }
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

		isMounted = true;
	});

	let balanceFilterRef: Input, sortResults: (number | iAccountView3)[] | undefined, unmaskTmr: NodeJS.Timeout;

	$: if ($AccountsInterface.ui.filters && $AccountsInterface.ui.filters.rememberFilter) core.storeFilters();
	$: anyFilter = $AccountsInterface.ui.filters.filteringAssets || $AccountsInterface.ui.filters.balanceFilter.isActive;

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

	$: if (Array.isArray($DashboardGroupsStore.groupedAccountsSearchFiltered) && $DashboardGroupsStore.groupedAccountsSearchFiltered.length) {
		hasInitialResults = true;
	}

	const enableSortable = async () => {
		$AccountsInterface.ui.dashSettings = !$AccountsInterface.ui.dashSettings;
		$AccountsInterface.ui.sortBy = eAccountsSortBy.UserSort;
		await core.sortBy();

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
				await dashboardGroups.handleGroupSelect();
			}
			sortResults = undefined;
		}

		// await getAccounts({ cache: true, forceNewCache: false });
		// dashboardGroups.initGroups();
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
	<div class="dash_hdr_w d-flex ai-c w100 mb-3" class:dashSettings={$AccountsInterface.ui.dashSettings}>
		<!-- {#if $device.desktop}
			<div class="float-start d-flex me-auto ai-s jc-s">
				<div
					class="d-flex flex-row flex-1 gap-1 h-default p-2 b-r c-p"
					on:click={() => ($TotalBalanceViewInterface.open = true)}
					on:keyup={() => ($TotalBalanceViewInterface.open = true)}
					role="button"
					tabindex="0"
				>
					<div class="text-start">
						<span class="db fs110 t-6 lh-1 mb-1">
							{FormatString.Currency($AccountsInterface.ui.dashSettings ? $AccountsInterface.objects.accountsTotalIncludingHidden : $AccountsInterface.objects.accountsTotal)}
						</span>
						<span class="db text-neutral fs75 w100 lh-1 nowrap mt-1 t-5">Total Balance</span>
					</div>

				</div>
			</div>
		{/if} -->

		{#if $device.desktop}
			<div class="d-flex flex-row gap-1 ai-c jc-between pb-2 w100">
				<div class="d-flex flex-column ai-s nowrap w100">
					<span class="text-default fs140 w100 lh-sm nowrap mt-1 t-6">{FormatString.Currency($DashboardGroupsStore.groupTotalFiat)}</span>
					<div class="d-flex flex-row ai-c jc-s wfc">
						{#if $DashboardGroupsStore?.groups?.length}
							<Dropdown
								items={$DashboardGroupsStore.groups}
								size="xs"
								search
								className="wfc p0 me-1 "
								elementClass="bg-transparent b-0 t-6 py-0  text-neutral h-default p-r fs90"
								elementStyle=" padding-right: 30px !important; height:22px !important; left:-7px !important; min-width: 110px !important;"
								dropdownMinWidth={280}
								bind:selectedValue={$DashboardGroupsStore.selectedGroup}
								on:select={() => dashboardGroupSelect($DashboardGroupsStore.selectedGroup)}
							/>
						{/if}
						{#if $DashboardGroupsStore.selectedGroup && $DashboardGroupsStore.selectedGroup !== 0 && $DashboardGroupsStore.selectedGroup !== 1 && $DashboardGroupsStore.selectedGroup !== 2}
							<Button
								icon="pencil-square-o"
								size={22}
								kind="default hover"
								className="p5 me-1  "
								iconSize={14}
								data-tip="Edit Custom Group"
								onClick={() => dashboardGroupEdit($DashboardGroupsStore.selectedGroup)}
							/>
						{/if}
						<Button icon="add-plus" kind="default hover" className="p5" size={22} iconSize={11} data-tip="Add Custom Group" onClick={() => dashboardGroupNew()} />
					</div>

					<!-- <span class="text-start fs85 t-6 w100 m0 lh-sm text-neutral text-capitalize">{$DashboardGroupsStore.selectedGroupName} Wallets</span> -->
				</div>
				<div class="d-flex flex-row ai-c w100 justify-content-end">
					<span class="d-flex flex-row gap-2 ai-c ms-2" on:click={handleNewAccount} on:keypress={handleNewAccount} role="button" tabindex="0">
						<!-- <Button kind="primary" className="p0 br-100 dash_setBtn cnw_btn ss msn" icon="add-plus" size="md" iconSize={14} data-tip="New Wallet/Connector" /> -->
						<Button kind="primary" text="New Wallet" size="sm" className="px-2" />
					</span>
				</div>
			</div>
		{:else}
			<div class="d-flex flex-row gap-1 jc-between ai-c">
				<span class="text-start fs130 t-6 w100 m0 lh-md px-0 py-3">{$AccountsInterface.ui.dashSettings ? 'All' : 'Pinned'} Wallets</span>
				<DashboardToolBar bind:core bind:anyFilter bind:balanceFilterRef {handleBalanceFilter} {enableSortable} />
			</div>
		{/if}

		{#if $device.desktop}
			<!-- <div class="w100">
				<div class="dash_toolbar d-flex flex-row gap-2 jc-between">
					<DashboardToolBar bind:core bind:AccountsInterface={$AccountsInterface} bind:anyFilter bind:balanceFilterRef {handleBalanceFilter} {enableSortable} />
				</div>
			</div> -->
		{:else}
			<div class="w100 flex-1">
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
			</div>
		{/if}
	</div>

	<!-- LIST OF ACCOUNTS-->
	{#if $DashboardGroupsStore.groupedAccounts.length > 0}
		{#key $DashboardGroupsStore.groupedAccountsKey}
			<div class="d-flex flex-column bg-frame b-r ss b-1 b-light">
				<div class="d-flex flex-row ai-c jc-e w00 b-r bb-1 bbl0 bbr0">
					<Search
						bind:searchString={$AccountsInterface.ui.searchString}
						bind:filteredItems={$DashboardGroupsStore.groupedAccountsSearchFiltered}
						items={$DashboardGroupsStore.groupedAccounts}
						showSearchIcon={false}
						size="sm"
						className="w100 b-r"
						componentClass="bg-transparent b-0 b-r fs95"
					/>
					<DashboardToolBar bind:core bind:anyFilter bind:balanceFilterRef {handleBalanceFilter} {enableSortable} />
				</div>
				<div id="accountsList" class="d-flex flex-column accounts_w" class:dashSettings={$AccountsInterface.ui.dashSettings} class:ns={$AccountsInterface.ui.dashSettings}>
					{#if ($AccountsInterface.ui.searchString || isSearching) && hasInitialResults}
						{#if Array.isArray($DashboardGroupsStore.groupedAccountsSearchFiltered) && $DashboardGroupsStore.groupedAccountsSearchFiltered.length}
							{#each $DashboardGroupsStore.groupedAccountsSearchFiltered as a, i}
								{#if dashboardGroups.quickFilter(a, $DashboardGroupNewStore.quickFilters)}
									<Wallet bind:account={a} />
								{/if}
							{/each}
						{:else}
							<div class="d-flex flex-column w100 ai-c jc-c p-4 mt-2 b-r gap-3">
								<span class="fs100 lh-1 t-6">No Search Results</span>
								<Button text="Clear Search" size="xs" kind="default" className="btn-w1" onClick={() => ($AccountsInterface.ui.searchString = '')} />
							</div>
						{/if}
					{:else if $DashboardGroupsStore.groupedAccounts.length}
						{#if $DashboardGroupsStore.groupedAccountsHiddenByIndex.length === $DashboardGroupsStore.groupedAccounts.length}
							<div class="d-flex flex-column w100 ai-c jc-c p-4 mt-2 b-r gap-3">
								<span class="fs100 lh-1 t-6">No Search Results</span>
								<Button text="Clear Filters" size="xs" kind="default" className="btn-w1" onClick={() => core.clearFilters()} />
							</div>
						{:else}
							{#each $DashboardGroupsStore.groupedAccounts as a, i}
								<!-- {#if core.showAccount(a, $AccountsInterface, i)} -->
								{#if dashboardGroups.quickFilter(a, $DashboardGroupNewStore.quickFilters)}
									<Wallet bind:account={a} />
								{/if}
							{/each}
						{/if}
					{:else}
						<div class="d-flex flex-column w100 ai-c jc-c p-4 mt-2 b-r gap-3">
							<span class="fs100 lh-1 t-6">No Search Results</span>
							<Button text="Clear Search" size="xs" kind="default" className="btn-w1" onClick={() => ($AccountsInterface.ui.searchString = '')} />
						</div>
					{/if}
				</div>
			</div>
		{/key}
	{:else if !isMounted}
		<WalletGroupLoader />
	{:else}
		<div class="d-flex flex-column w100 ai-c jc-c p-4 mt-2 b-r gap-3 bg-frame b-1 b-light">
			<span class="fs100 lh-1 t-6">No wallets in this group</span>
			<Button text="Show All Wallets" size="xs" kind="default" className="btn-w1" onClick={() => dashboardGroupSelect(0)} />
		</div>
	{/if}
{:else}
	<WalletGroupLoader />
{/if}

<!-- {#if $AccountsInterface.objects.details}
	<AccountDetails open={$AccountsInterface.objects.details} data={$AccountsInterface.objects.detailsData} on:close={core.detailsClose} />
{/if} -->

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

{#if $DashboardGroupNewStore.open}
	<Modal
		bind:open={$DashboardGroupNewStore.open}
		kind="crystal"
		width={600}
		title="Custom Group"
		centerAlign={false}
		actionText="Save Group"
		validate
		on:submit={() => dashboardGroups.saveCustomGroup($DashboardGroupNewStore.id)}
	>
		<div class="d-flex flex-column gap-2">
			<Input bind:value={$DashboardGroupNewStore.groupName} label="Group Name" required maxLength={25} />
			<Filters />
		</div>
		{#if $DashboardGroupNewStore.id !== -1 && $DashboardGroupNewStore.id !== 0 && $DashboardGroupNewStore.id !== 1 && $DashboardGroupNewStore.id !== 2}
			<div class="d-flex flex-row gap-2">
				<Button
					text="Remove Group"
					size="xs"
					kind="white"
					icon="trash-o"
					className="btn-w1 text-danger align-self-center AlignCenter mt-3"
					onClick={() => dashboardGroups.deleteCustomView($DashboardGroupNewStore.id)}
				/>
			</div>
		{/if}
	</Modal>
{/if}

<style>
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
	@media only screen and (max-width: 992px) {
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
