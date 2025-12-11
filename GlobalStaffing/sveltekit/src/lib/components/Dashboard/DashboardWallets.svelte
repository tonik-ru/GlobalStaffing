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
	import WalletGroupLoader from '../loaders/components/WalletGroupLoader.svelte';
	import WalletMenuLoader from '../loaders/components/WalletMenuLoader.svelte';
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
	import { ActiveInvestmentsStore } from '$components/Earn/services';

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
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import RainbowLoader from '$components/loaders/RainbowLoader.svelte';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	import Announcements from '$lib/components/Header/Announcements.svelte';

	let core = new Accounts(),
		_sortable: Sortable,
		isMounted = false;

	const dashboardGroups = new DashboardGroups();

	const storage = new Storage();
	const recurringModals = new RecurringModals();

	onMount(async () => {
		await dashboardGroups.initGroups();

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

	let sortResults: (number | iAccountView3)[] | undefined;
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
		const BODY = document?.body ?? undefined;

		if ($AccountsInterface.ui.dashSettings) {
			import('sortablejs').then((module) => {
				let Sortable = module.default;
				setTimeout(() => {
					var el: HTMLElement | undefined = (document.querySelector('#accountsList') as HTMLElement) || undefined;
					if (el) {
						if (typeof _sortable !== 'undefined') {
							_sortable.destroy();
						}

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
							onMove: async () => {
								if (BODY) {
									BODY.classList.add('preventTippy');
								}
							},
							onEnd: async () => {
								if (BODY) {
									BODY.classList.remove('preventTippy');
								}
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
	<div class="dash_hdr_w !w-full mb-3 flex flex-col items-center" class:dashSettings={$AccountsInterface.ui.dashSettings}>
		{#if $device.desktop}
			<div class="!w-full flex flex-row items-center justify-between gap-1 pb-2">
				<div class="nowrap !w-full flex flex-col items-start">
					{#if $ActiveInvestmentsStore.todayBalanceFiat}
						<span class="t-6 text-default fs75 lh-1 hidden flex-row gap-1 md:flex" style="margin-bottom:4px;">Available Balance</span>
					{/if}
					<span
						on:click={() => ($TotalBalanceViewInterface.open = true)}
						on:keyup={(e) => e.key === 'Enter' && ($TotalBalanceViewInterface.open = true)}
						data-tip="View Total Balance"
						role="button"
						tabindex="0"
						class="text-default h-primary-text fs130 lh-1 nowrap t-6 c-p inline-block">{FormatString.Currency($DashboardGroupsStore.groupTotalFiat)}</span
					>

					<div class="wfc flex flex-row items-center justify-start">
						{#if $DashboardGroupsStore?.groups?.length}
							<Dropdown
								items={$DashboardGroupsStore.groups}
								size="xs"
								className="wfc p0 me-1 mt-1 "
								elementClass="bg-transparent ps-1.5  b-0 t-6 py-0  text-default h-primary-light relative fs90"
								elementStyle=" padding-right: 30px !important; height:22px !important; left:-6px !important; min-width: 110px !important;"
								dropdownMinWidth={280}
								itemClass="p0"
								bind:selectedValue={$DashboardGroupsStore.selectedGroup}
								on:select={() => dashboardGroupSelect($DashboardGroupsStore.selectedGroup)}
							>
								<svelte:fragment slot="dropdownItem" let:item>
									{#if item}
										<div class="!w-full flex flex-row items-center justify-between px-2 py-0" style="height: 33px !important;">
											<span class="fs100 lh-1">{item.text}</span>
											{#if item.value && item.value > 2}
												<div class="flex flex-row items-center">
													<Button icon="pencil-square-o" kind="white" iconSize={14} size={22} className="wa px-1 me-1" onClick={() => dashboardGroupEdit(item.value)} />
													<Button icon="trash-o" kind="white" iconSize={14} size={22} className="wa px-1" onClick={() => dashboardGroups.deleteCustomView(item.value)} />
												</div>
											{/if}
										</div>
									{/if}
								</svelte:fragment>
							</Dropdown>
						{/if}
						{#if $DashboardGroupsStore.selectedGroup && $DashboardGroupsStore.selectedGroup !== 0 && $DashboardGroupsStore.selectedGroup !== 1 && $DashboardGroupsStore.selectedGroup !== 2}
							<Button
								icon="pencil-square-o"
								size={22}
								kind="default hover h-primary"
								className="p5 me-1  "
								iconSize={14}
								data-tip="Edit Custom Group"
								onClick={() => dashboardGroupEdit($DashboardGroupsStore.selectedGroup)}
							/>
						{/if}
						<Button icon="add-plus" kind="default hover h-primary" className="p5" size={22} iconSize={11} data-tip="Add Custom Group" onClick={() => dashboardGroupNew()} />
					</div>

					<!-- <span class="text-left fs85 t-6 !w-full m0 lh-sm text-neutral text-capitalize">{$DashboardGroupsStore.selectedGroupName} Wallets</span> -->
				</div>
				<div class="!w-full flex flex-row items-center justify-end">
					<span class="ms-2 flex flex-row items-center gap-2" on:click={handleNewAccount} on:keypress={(e) => e.key === 'Enter' && handleNewAccount()} role="button" tabindex="0">
						<!-- <Button kind="primary" className="p0 br-100 dash_setBtn cnw_btn ss msn" icon="add-plus" size="md" iconSize={14} data-tip="New Wallet/Connector" /> -->
						<Button kind="primary" icon="add-plus" iconSize={10} text="New Wallet" size="sm" className="px-3" />
					</span>
				</div>
			</div>
		{:else}
			<div class="!w-full relative flex-1">
				<div class="!w-full z2 relative flex flex-col items-center justify-start pt-4">
					{#if $device.pwa_standalone}
						<div class="l-r absolute me-3 flex items-center justify-center">
							<Announcements bellIconSize={20} bellIconClass="text-white" />
						</div>
					{/if}
					<div class="wfc flex flex-row items-center justify-start">
						{#if $DashboardGroupsStore?.groups?.length}
							<Dropdown
								items={$DashboardGroupsStore.groups}
								size="sm"
								className="wfc p0"
								elementClass="bg-primary-light-alt text-primary-light-alt b-0 t-6  relative fs90 "
								elementStyle=" padding-right: 30px !important; height:28px !important;  min-width: 110px !important;"
								bind:selectedValue={$DashboardGroupsStore.selectedGroup}
								on:select={() => dashboardGroupSelect($DashboardGroupsStore.selectedGroup)}
							>
								<svelte:fragment slot="dropdownItem" let:item>
									{#if item}
										<div class="!w-full flex flex-row items-center justify-between px-2 py-0" style="height: 33px !important;">
											<span class="fs100 lh-1">{item.text}</span>
											{#if item.value && item.value > 2}
												<div class="flex flex-row">
													<Button icon="pencil-square-o" kind="white" iconSize={14} size="xxs" onClick={() => dashboardGroupEdit(item.value)} />
													<Button icon="trash-o" kind="white" iconSize={14} size="xxs" onClick={() => dashboardGroups.deleteCustomView(item.value)} />
												</div>
											{/if}
										</div>
									{/if}
								</svelte:fragment>
							</Dropdown>
						{/if}
					</div>
					<div
						class="dash_m_balance flex flex-col items-center justify-center pt-3 pb-4"
						on:click={() => ($TotalBalanceViewInterface.open = true)}
						on:keypress={(e) => e.key === 'Enter' && ($TotalBalanceViewInterface.open = true)}
						role="button"
						tabindex="0"
					>
						<span class="db t-bold lh-1 bg-panels-text" style="font-size: 2rem;">{FormatString.Currency($DashboardGroupsStore.groupTotalFiat)}</span>
						<!-- <span class="db text-muted fs70 mt-1 !w-full lh-1 nowrap text-center lg:text-left bg-panels-text">Total Available Balance</span> -->
					</div>
				</div>
				<BalanceViewer className="z2 relative" />

				<div class="z1 absolute top-0 left-0 !h-full !w-full overflow-hidden" style="border-radius: 25px;">
					<CanvasBlobBackground blur={8} className="!w-full !h-full" width="100%" height="100%" opacity={0.7} />
				</div>
				<span
					class="b-0 t-6 fs100 btn btn-primary w95 bg-panels-darker z3 relative mb-2 flex items-center justify-center"
					style="border-radius: 25px; left: 50%; transform: translateX(-50%); opacity: 0.9;"
					on:click={handleNewAccount}
					on:keypress={(e) => e.key === 'Enter' && handleNewAccount()}
					role="button"
					tabindex="0"
				>
					<SvgIcon icon="add-plus" size={12} />
					New Wallet
				</span>
			</div>
		{/if}
	</div>

	<!-- LIST OF ACCOUNTS-->
	{#key $DashboardGroupsStore.groupedAccountsKey}
		{#if $DashboardGroupsStore.groupedAccounts.length > 0}
			<div class="bg-frame b-r ss b-1 b-light flex flex-col">
				<div class="w00 b-r bb-1 bbl0 bbr0 flex flex-row items-center justify-end">
					<Search
						bind:searchString={$AccountsInterface.ui.searchString}
						bind:filteredItems={$DashboardGroupsStore.groupedAccountsSearchFiltered}
						items={$DashboardGroupsStore.groupedAccounts}
						showSearchIcon={false}
						size="sm"
						className="!w-full b-r"
						componentClass="bg-transparent b-0 b-r fs95"
						placeholder="Search Wallets..."
					/>
					<DashboardToolBar bind:core {enableSortable} />
				</div>
				<div id="accountsList" class="accounts_w flex flex-col" class:dashSettings={$AccountsInterface.ui.dashSettings} class:ns={$AccountsInterface.ui.dashSettings}>
					{#if ($AccountsInterface.ui.searchString || isSearching) && hasInitialResults}
						{#if Array.isArray($DashboardGroupsStore.groupedAccountsSearchFiltered) && $DashboardGroupsStore.groupedAccountsSearchFiltered.length}
							{#each $DashboardGroupsStore.groupedAccountsSearchFiltered as a, i}
								{#if dashboardGroups.quickFilter(a, $DashboardGroupNewStore.quickFilters)}
									<Wallet bind:account={a} />
								{/if}
							{/each}
						{:else}
							<div class="!w-full b-r mt-2 flex flex-col items-center justify-center gap-6 p-4">
								<span class="fs100 lh-1 t-6">No Search Results</span>
								<Button text="Clear Search" size="xs" kind="default" className="btn-w1" onClick={() => ($AccountsInterface.ui.searchString = '')} />
							</div>
						{/if}
					{:else if $DashboardGroupsStore.groupedAccounts.length}
						{#if $DashboardGroupsStore.groupedAccountsHiddenByIndex.length === $DashboardGroupsStore.groupedAccounts.length}
							<div class="!w-full b-r mt-2 flex flex-col items-center justify-center gap-6 p-4">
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
						<div class="!w-full b-r mt-2 flex flex-col items-center justify-center gap-6 p-4">
							<span class="fs100 lh-1 t-6">No Search Results</span>
							<Button text="Clear Search" size="xs" kind="default" className="btn-w1" onClick={() => ($AccountsInterface.ui.searchString = '')} />
						</div>
					{/if}
				</div>
			</div>
		{:else if !isMounted}
			<WalletGroupLoader />
		{:else}
			<div class="!w-full b-r bg-frame b-1 b-light mt-2 flex flex-col items-center justify-center gap-6 p-4">
				<span class="fs100 lh-1 t-6">No wallets in this group</span>
				<Button text="Show All Wallets" size="xs" kind="default" className="btn-w1" onClick={() => dashboardGroupSelect(0)} />
			</div>
		{/if}
	{/key}
{:else}
	<WalletMenuLoader />
	<WalletGroupLoader />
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
	<Modal bind:open={$TotalBalanceViewInterface.open} kind="crystal" message width={900} title="Total Balance Analysis" centerAlign={false} contentClass={$device.desktop ? '' : 'mt-0 pt-0'}>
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
		<div class="flex flex-col gap-2">
			<Input bind:value={$DashboardGroupNewStore.groupName} label="Group Name" required maxLength={25} />
			<Filters />
		</div>
		{#if $DashboardGroupNewStore.id !== -1 && $DashboardGroupNewStore.id !== 0 && $DashboardGroupNewStore.id !== 1 && $DashboardGroupNewStore.id !== 2}
			<div class="flex flex-row gap-2">
				<Button
					text="Remove Group"
					size="xs"
					kind="white"
					icon="trash-o"
					className="btn-w1 text-danger self-center AlignCenter mt-3"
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
