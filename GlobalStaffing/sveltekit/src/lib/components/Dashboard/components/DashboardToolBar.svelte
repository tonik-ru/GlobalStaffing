<script lang="ts">
	import { eAccountsSortBy } from '$lib/services/misc/types';
	import { accounts } from '$lib/services/utilities/stores';
	import { Context, SvgIcon, Button, SearchExpand, Input, Label, Dropdown, Device, Checkbox, Search } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { DashboardGroups } from '../services';
	import type { Accounts } from '../services';
	import { AccountsInterface } from '../services';
	export let core: Accounts, enableSortable: () => void;
	import Filters from './Filters.svelte';
	let sortContextOpen = false;
	const dashboardGroups = new DashboardGroups();
</script>

<!-- <SearchExpand bind:searchString={AccountsInterface.ui.searchString} expanded={$device.desktop} element="accounts_w" child="account_wrp" side="right" maxWidth={250} /> -->

<div class="flex flex-col justify-center">
	<div class="flex flex-row items-center justify-between">
		<!-- {#if $device.desktop} -->

		<!-- on:complete={() => core.countVisibleAccounts()} -->
		<!-- <Search bind:searchString={AccountsInterface.ui.searchString} /> -->
		<!-- {/if} -->
		<div class="flex flex-row">
			<Context
				data-tip="Filters"
				kind="transparent"
				round={false}
				className="hasTitle bl-1 bbl0 bbr0 btl0 btr0"
				icon="filter"
				iconSize={12}
				size="sm"
				keepOpen
				activate
				replaceCloseIcon={$device.desktop}
				contextClass="mb-0 pb-0"
			>
				<span class="gs_cm_title w-full! flex items-center">
					Filters
					<Button text="Clear All" size="xxs" kind="white" className="ms-auto" onClick={() => dashboardGroups.resetQuickFilters()} />
				</span>

				<Filters type="quick" />
			</Context>
			<Context
				bind:open={sortContextOpen}
				data-tip="Sorting Mode"
				icon="sort"
				iconSize={13}
				size="sm"
				kind="transparent"
				round={false}
				className="hasTitle bl-1 bbl0 btl0 bbr0 {$AccountsInterface.ui.sortBy == eAccountsSortBy.UserSort ? 'btr0' : ''}"
				contextClass="py-2"
				bind:selectedValue={$AccountsInterface.ui.sortBy}
				on:select={() => core.sortBy()}
			>
				<div class="w-full! fs90 mfs100 flex flex-col gap-1 px-2">
					<div
						class="w-full! h-default md:py-1 b-r flex flex-row items-center justify-between px-3 py-3"
						class:bg-default={$AccountsInterface.ui.sortBy == eAccountsSortBy.UserSort}
						on:click={() => {
							core.sortBy(eAccountsSortBy.UserSort);
							sortContextOpen = false;
						}}
						on:keyup={(e) => {
							if (e.key === 'Enter') {
								core.sortBy(eAccountsSortBy.UserSort);
								sortContextOpen = false;
							}
						}}
						role="button"
						tabindex="0"
					>
						<span>User Sort</span>
						<!-- {#if AccountsInterface.ui.filters.sortBy == eAccountsSortBy.UserSort}
					<SvgIcon icon={AccountsInterface.ui.filters.sortByDirection === 'desc' ? 'sort-amount-desc' : 'sort-amount-asc'} size={12} />
				{/if} -->
					</div>
					<div
						class="w-full! h-default md:py-1 b-r flex flex-row items-center justify-between px-3 py-3"
						class:bg-default={$AccountsInterface.ui.sortBy == eAccountsSortBy.Balance}
						on:click={() => core.sortBy(eAccountsSortBy.Balance)}
						on:keyup={(e) => {
							if (e.key === 'Enter') {
								core.sortBy(eAccountsSortBy.Balance);
								sortContextOpen = false;
							}
						}}
						role="button"
						tabindex="0"
					>
						<span>Balance</span>
						{#if $AccountsInterface.ui.sortBy == eAccountsSortBy.Balance}
							<SvgIcon icon={$AccountsInterface.ui.sortByDirection === 'desc' ? 'sort-amount-desc' : 'sort-amount-asc'} size={12} />
						{/if}
					</div>
					<div
						class="w-full! h-default md:py-1 b-r flex flex-row items-center justify-between px-3 py-3"
						class:bg-default={$AccountsInterface.ui.sortBy == eAccountsSortBy.CreateDate}
						on:click={() => core.sortBy(eAccountsSortBy.CreateDate)}
						on:keyup={(e) => {
							if (e.key === 'Enter') {
								core.sortBy(eAccountsSortBy.CreateDate);
								sortContextOpen = false;
							}
						}}
						role="button"
						tabindex="0"
					>
						<span>Create Date</span>
						{#if $AccountsInterface.ui.sortBy == eAccountsSortBy.CreateDate}
							<SvgIcon icon={$AccountsInterface.ui.sortByDirection === 'desc' ? 'sort-amount-desc' : 'sort-amount-asc'} size={12} />
						{/if}
					</div>
					<div
						class="w-full! h-default md:py-1 b-r flex flex-row items-center justify-between px-3 py-3"
						class:bg-default={$AccountsInterface.ui.sortBy == eAccountsSortBy.FrequentlyUsed}
						on:click={() => core.sortBy(eAccountsSortBy.FrequentlyUsed)}
						on:keyup={(e) => {
							if (e.key === 'Enter') {
								core.sortBy(eAccountsSortBy.FrequentlyUsed);
								sortContextOpen = false;
							}
						}}
						role="button"
						tabindex="0"
					>
						<span>Frequently Used</span>
						{#if $AccountsInterface.ui.sortBy == eAccountsSortBy.FrequentlyUsed}
							<SvgIcon icon={$AccountsInterface.ui.sortByDirection === 'desc' ? 'sort-amount-desc' : 'sort-amount-asc'} size={12} />
						{/if}
					</div>
				</div>
			</Context>

			<Button
				data-tip="Toggle User Sorting"
				kind={$AccountsInterface.ui.dashSettings ? 'default' : 'transparent'}
				className="hasTitle bl-1 bbl0 btl0 bbr0"
				icon="outline/user-sort"
				size="sm"
				iconSize={15}
				onClick={enableSortable}
			/>
		</div>
	</div>
</div>
