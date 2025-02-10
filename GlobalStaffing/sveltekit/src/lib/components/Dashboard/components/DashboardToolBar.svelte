<script lang="ts">
	import { eAccountsSortBy } from '$lib/services/misc/types';
	import { accounts } from '$lib/services/utilities/stores';
	import { Context, SvgIcon, Button, SearchExpand, Input, Label, Dropdown, Device, Checkbox, Search } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import type { AccountsMethods } from '../services';
	import type { Accounts } from '../services';
	import { DashboardWalletsSearchFiltered } from '../services';
	export let core: Accounts, AccountsInterface: AccountsMethods, anyFilter: boolean, balanceFilterRef: Input, handleBalanceFilter: any, enableSortable: VoidFunction;
</script>

<!-- <SearchExpand bind:searchString={AccountsInterface.ui.searchString} expanded={$device.desktop} element="accounts_w" child="account_wrp" side="right" maxWidth={250} /> -->
<Device type="desktop">
	<SearchExpand bind:searchString={AccountsInterface.ui.searchString} bind:filteredItems={$DashboardWalletsSearchFiltered} expanded={$device.desktop && $device.deviceSizeID > 4 ? true : false} items={$accounts} side="right" maxWidth={250} />
	<!-- on:complete={() => core.countVisibleAccounts()} -->
	<!-- <Search bind:searchString={AccountsInterface.ui.searchString} /> -->
</Device>

<div class="d-flex flex-row {$device.desktop ? 'bg-white mbg-none p0 ss br-100' : ''} ">
	<Context
		data-tip="Filters"
		className={$device.desktop ? `hasTitle btn-${anyFilter ? 'primary selected' : 'white-default'} btr0 bbr0` : `${anyFilter ? 'text-primary' : ''} transparent`}
		icon="filter"
		iconSize={14}
		keepOpen
		activate
		replaceCloseIcon={$device.desktop}
		contextClass="mb-0 pb-0"
	>
		<span class="gs_cm_title d-flex ai-c w100">
			Filters
			<Button text="Clear All" size="xxs" kind="white" className="ms-auto" onClick={() => core.clearFilters()} />
		</span>

		<div class="d-flex flex-column gap-2 px-3 mt-1 w100 mb-2">
			<Label text="Wallet Types" className="mb-1" />
			<Dropdown
				size="sm"
				className="w100"
				items={AccountsInterface.ui.filters.walletTypesFilter.security.items}
				bind:selectedValue={AccountsInterface.ui.filters.walletTypesFilter.security.selectedValue}
			/>
			<Dropdown size="sm" className="w100" items={AccountsInterface.ui.filters.walletTypesFilter.type.items} bind:selectedValue={AccountsInterface.ui.filters.walletTypesFilter.type.selectedValue} />
		</div>

		<div class="dashScope d-grid w100" style="grid-template-columns: 1fr 1fr; gap: 0;">
			{#each AccountsInterface.objects.availableAssets as asset}
				<span
					class="gs_cm_item px-3 py-2 lh-sm d-flex w100"
					style="min-width: 100%; max-width: 100%; word-break: break-word;"
					class:active={AccountsInterface.ui.filters.filterredAssets.length > 0 && AccountsInterface.ui.filters.filterredAssets.includes(asset.coinCode)}
					on:click={() => core.filterAsset(asset.coinCode)}
					on:keyup
					role="button"
					tabindex="0"
				>
					<span class="d-flex flex-row gap-1 ai-c text-truncate">
						<SvgIcon coinCode={asset.coinCode} showCoinCode={false} />
						<span class="text-truncate">{asset.displayName}</span>
					</span>
				</span>
			{/each}
		</div>

		<Label text="Balance" className="px-3 mt-2 mb-1" />

		<div class="d-flex flex-row gap-2 px-3 pb-1 mt-2 w100">
			<Dropdown
				className="w30"
				items={[
					{ text: '>', value: '>' },
					{ text: '<', value: '<' },
					{ text: '=', value: '=' }
				]}
				size="sm"
				bind:selectedValue={AccountsInterface.ui.filters.balanceFilter.filterMod}
			/>
			<Input
				size="sm"
				autoFocus={$device.desktop}
				className="w100"
				format="currency"
				placeholder="Amount..."
				bind:valueUnmasked={AccountsInterface.ui.filters.balanceFilter.filterAmount}
				bind:this={balanceFilterRef}
				onInput={handleBalanceFilter}
			/>
		</div>

		<div class="d-flex w100 ai-c jc-c p-2 bg-default mt-2">
			<Checkbox text="Remember Filters" className="AlignCenter t-6" size="sm" on:checked={() => core.storeFilters()} bind:checked={AccountsInterface.ui.filters.rememberFilter} />
		</div>
	</Context>
	<Context data-tip="Sort" icon="sort" kind="transparent" iconSize={14} className="btr0 bbr0 btl0 bbl0" bind:selectedValue={AccountsInterface.ui.sortBy} on:select={() => core.sortBy()}>
		<div class="d-flex flex-column gap-1 w100 fs90 mfs100 px-2">
			<div
				class="d-flex flex-row w100 ai-c jc-between h-default px-3 py-3 py-md-1 b-r"
				class:bg-default={AccountsInterface.ui.sortBy == eAccountsSortBy.UserSort}
				on:click={() => core.sortBy(eAccountsSortBy.UserSort)}
				on:keyup
				role="button"
				tabindex="0"
			>
				<span>User Sort</span>
				<!-- {#if AccountsInterface.ui.filters.sortBy == eAccountsSortBy.UserSort}
					<SvgIcon icon={AccountsInterface.ui.filters.sortByDirection === 'desc' ? 'sort-amount-desc' : 'sort-amount-asc'} size={12} />
				{/if} -->
			</div>
			<div
				class="d-flex flex-row w100 ai-c jc-between h-default px-3 py-3 py-md-1 b-r"
				class:bg-default={AccountsInterface.ui.sortBy == eAccountsSortBy.Balance}
				on:click={() => core.sortBy(eAccountsSortBy.Balance)}
				on:keyup
				role="button"
				tabindex="0"
			>
				<span>Balance</span>
				{#if AccountsInterface.ui.sortBy == eAccountsSortBy.Balance}
					<SvgIcon icon={AccountsInterface.ui.sortByDirection === 'desc' ? 'sort-amount-desc' : 'sort-amount-asc'} size={12} />
				{/if}
			</div>
			<div
				class="d-flex flex-row w100 ai-c jc-between h-default px-3 py-3 py-md-1 b-r"
				class:bg-default={AccountsInterface.ui.sortBy == eAccountsSortBy.CreateDate}
				on:click={() => core.sortBy(eAccountsSortBy.CreateDate)}
				on:keyup
				role="button"
				tabindex="0"
			>
				<span>Create Date</span>
				{#if AccountsInterface.ui.sortBy == eAccountsSortBy.CreateDate}
					<SvgIcon icon={AccountsInterface.ui.sortByDirection === 'desc' ? 'sort-amount-desc' : 'sort-amount-asc'} size={12} />
				{/if}
			</div>
			<div
				class="d-flex flex-row w100 ai-c jc-between h-default px-3 py-3 py-md-1 b-r"
				class:bg-default={AccountsInterface.ui.sortBy == eAccountsSortBy.FrequentlyUsed}
				on:click={() => core.sortBy(eAccountsSortBy.FrequentlyUsed)}
				on:keyup
				role="button"
				tabindex="0"
			>
				<span>Frequently Used</span>
				{#if AccountsInterface.ui.sortBy == eAccountsSortBy.FrequentlyUsed}
					<SvgIcon icon={AccountsInterface.ui.sortByDirection === 'desc' ? 'sort-amount-desc' : 'sort-amount-asc'} size={12} />
				{/if}
			</div>
		</div>
	</Context>
	<Button
		data-tip="Dashboard Options"
		kind={$device.desktop ? 'white-default' : 'transparent'}
		className="{$device.desktop ? `p0 br-100 btl0 bbl0 dash_setBtn` : 'round'} {AccountsInterface.ui.dashSettings ? 'active' : ''}"
		icon="settings"
		size="md"
		iconSize="xxs"
		onClick={enableSortable}
	/>
</div>
