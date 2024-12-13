<script lang="ts">
	import { Context, SvgIcon, Button, SearchExpand, Input, Label, Dropdown, Device, Checkbox } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import type { Accounts } from '../services';

	export let core: Accounts, AccountsInterface: iAccountsMethods2, anyFilter: boolean, balanceFilterRef: Input, handleBalanceFilter: any, enableSortable: VoidFunction;
</script>

<Device type="desktop">
	<SearchExpand
		on:complete={() => core.countVisibleAccounts()}
		bind:searchString={AccountsInterface.ui.searchString}
		expanded={$device.desktop}
		element="accounts_w"
		child="account_wrp"
		side="right"
		maxWidth={230}
	/>
</Device>

<div class="d-flex flex-row {$device.desktop ? 'bg-white mbg-none p0 ss br-100' : ''} ">
	<Context
		data-tip="Filters"
		className={$device.desktop ? `hasTitle btn-${anyFilter ? 'primary selected' : 'white-default'} btr0 bbr0` : `${anyFilter ? 'text-primary' : ''} transparent`}
		icon="filter"
		iconSize="xxxs"
		keepOpen
		activate
		replaceCloseIcon={$device.desktop}
		contextClass="mb-0 pb-0"
	>
		<span class="gs_cm_title d-flex ai-c w100">
			Filters
			<Button text="Clear All" size="xs" kind="white" className="ms-auto" onClick={() => core.clearFilters()} />
		</span>

		<div class="dashScope">
			{#each AccountsInterface.objects.availableAssets as asset}
				<span
					class="gs_cm_item px-3 py-2 lh-sm d-flex"
					class:active={AccountsInterface.ui.filterredAssets.length > 0 && AccountsInterface.ui.filterredAssets.includes(asset.coinCode)}
					on:click={() => core.filterAsset(asset.coinCode)}
					on:keyup
					role="button"
					tabindex="0"
				>
					<span class="d-flex flex-row gap-1 ai-c">
						<SvgIcon coinCode={asset.coinCode} showCoinCode={false} />
						<span>{asset.displayName}</span>
					</span>
				</span>
			{/each}
		</div>

		<Label text="Balance" className="px-3 mt-3" />

		<div class="d-flex flex-row gap-2 px-3 mt-2 mb-2">
			<Dropdown
				className="wfc"
				items={[
					{ text: '>', value: '>' },
					{ text: '<', value: '<' },
					{ text: '=', value: '=' }
				]}
				size="md"
				bind:selectedValue={AccountsInterface.ui.balanceFilter.filterMod}
			/>
			<Input
				size="md"
				autoFocus={$device.desktop}
				className="w100"
				format="currency"
				placeholder="Amount..."
				bind:valueUnmasked={AccountsInterface.ui.balanceFilter.filterAmount}
				bind:this={balanceFilterRef}
				onInput={handleBalanceFilter}
			/>
		</div>

		<div class="d-flex w100 ai-c jc-c p-2 bg-default mt-4">
			<Checkbox text="Remember" className="AlignCenter" size="sm" on:checked={() => core.handleFilters()} bind:checked={AccountsInterface.ui.rememberFilter} />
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
