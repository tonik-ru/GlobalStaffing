<script lang="ts">
	import { eBalanceOperator } from '$lib/services/misc/types';
	import { DashboardGroupNewStore, AccountsInterface, DashboardGroups, DashboardGroupsStore } from '../services';
	import { accounts } from '$lib/services/utilities/stores';
	import Label from '$elements/Label.svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import Input from '$elements/Input.svelte';
	import Checkbox from '$elements/Checkbox.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import { device } from '$lib/services/utilities/general';
	import MultiSelect from '$elements/MultiSelect.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';
	import ToggleSwitch from '$components/elements/ToggleSwitch.svelte';

	export let type: 'quick' | 'full' = 'full';
	const dashboardGroups = new DashboardGroups();

	const handleQuickFilterCoin = (coinCode: string) => {
		if ($DashboardGroupNewStore?.quickFilters?.coins?.includes(coinCode)) {
			$DashboardGroupNewStore.quickFilters.coins = $DashboardGroupNewStore.quickFilters.coins.filter((c) => c !== coinCode);
		} else {
			if (!$DashboardGroupNewStore.quickFilters.coins) {
				$DashboardGroupNewStore.quickFilters.coins = [];
			}
			$DashboardGroupNewStore.quickFilters.coins.push(coinCode);
		}
		$DashboardGroupNewStore.quickFilters.coins = $DashboardGroupNewStore.quickFilters.coins;
	};
</script>

{#if type === 'full'}
	<ToggleSwitch label="Dynamic Grouping" size="sm" className="mt-2 fs110 t-5" bind:checked={$DashboardGroupNewStore.filters.dynamicGrouping} />
	{#if !$DashboardGroupNewStore.filters.dynamicGrouping}
		<MultiSelect
			label="Include Wallets"
			className="mt-2"
			placeholder="Select Wallets"
			search
			required
			items={$accounts}
			config={{ itemTextKey: 'displayNameShort', itemValueKey: 'id' }}
			bind:selectedArray={$DashboardGroupNewStore.filters.accountIDs}
		/>
	{/if}
	<!-- {#if $DashboardGroupNewStore.dynamicGrouping}
		<div class="flex flex-row w-full! my-2 items-center justify-center ns">
			<hr class="w-full!" />
			<span class="fs75 t-6 text-neutral bg-default px-3 py-2 lh-1 br-100 nowrap">Dynamic Group Filters</span>
			<hr class="w-full!" />
		</div>
	{/if} -->
{/if}

{#if $DashboardGroupNewStore.filters.dynamicGrouping}
	<div class="filter_container w-full! mt-3 flex flex-col gap-3">
		{#if type === 'full'}
			<div class="filter_section w-full! flex flex-col gap-2">
				<span class="fs80 t-6 text-muted lh-1 tracking-[0.02em] uppercase">Filter by Type</span>
				<div class="w-full! flex flex-col gap-2">
					<ToggleButton
						label="Exposure"
						nav
						light
						size="sm"
						className="w-full!"
						buttonClass="mfs80"
						items={$AccountsInterface.ui.filters.walletTypesFilter.security.items}
						bind:selectedValue={$DashboardGroupNewStore.filters.exposure}
					/>
					<ToggleButton
						label="Ownership"
						nav
						light
						size="sm"
						className="w-full!"
						buttonClass="mfs80"
						items={$AccountsInterface.ui.filters.walletTypesFilter.type.items}
						bind:selectedValue={$DashboardGroupNewStore.filters.ownership}
					/>
					<ToggleButton
						label="Pinned"
						nav
						light
						size="sm"
						className="w-full!"
						buttonClass="mfs80"
						items={$AccountsInterface.ui.filters.walletTypesFilter.pinned.items}
						bind:selectedValue={$DashboardGroupNewStore.filters.pinned}
					/>
				</div>
			</div>

			<div class="filter_section w-full! flex flex-col gap-2">
				<div class="flex flex-row items-center justify-between">
					<span class="fs80 t-6 text-muted lh-1 tracking-[0.02em] uppercase">Filter by Asset</span>
					<span class="fs70 t-4 text-muted lh-1">Leave empty to include all</span>
				</div>
				<div class="w-full! grid grid-cols-3 max-[992px]:grid-cols-2 gap-[6px]">
					{#each $AccountsInterface.objects.availableAssets as asset}
						<button
							class="coin_item b-r flex items-center gap-2 px-2 py-2 bg-default border border-transparent transition-all duration-150 ease-in-out cursor-pointer min-h-[36px]"
							class:active={($DashboardGroupNewStore?.filters?.coins?.length ?? 0) > 0 && $DashboardGroupNewStore?.filters?.coins?.includes(asset.coinCode)}
							on:click={() => dashboardGroups.handleCoinsFilter(asset.coinCode)}
						>
							<SvgIcon coinCode={asset.coinCode} showCoinCode={false} size={18} />
							<span class="fs85 t-5 lh-1 truncate">{asset.displayName}</span>
						</button>
					{/each}
				</div>
			</div>

			<div class="filter_section w-full! flex flex-col gap-2">
				<span class="fs80 t-6 text-muted lh-1 tracking-[0.02em] uppercase">Filter by Balance</span>
				<div class="balance_filter w-full! flex flex-row">
					<Dropdown
						className="w-[140px]! min-w-[140px]!"
						elementClass="fs85 btr0 bbr0 br-0 ps-3"
						items={[
							{ text: 'Greater Than', value: eBalanceOperator['>'] },
							{ text: 'Less Than', value: eBalanceOperator['<'] },
							{ text: 'Equal To', value: eBalanceOperator['='] }
						]}
						size="md"
						bind:selectedValue={$DashboardGroupNewStore.filters.balanceOperator}
					/>
					<Input size="md" className="w-full! btl0 bbl0" componentClass="btl0 bbl0" format="currency" placeholder="Enter amount..." bind:valueUnmasked={$DashboardGroupNewStore.filters.balanceAmount} />
				</div>
			</div>
		{:else}
			<div class="px-2 pb-2 flex flex-col gap-3">
				<div class="filter_section w-full! flex flex-col gap-2">
					<span class="fs80 t-6 text-muted lh-1 px-1 tracking-[0.02em] uppercase">Filter by Asset</span>
					<div class="w-full! grid grid-cols-2 gap-[6px]">
						{#each $DashboardGroupsStore.availableAssets as asset}
							<button
								class="coin_item b-r flex items-center gap-2 px-2 py-2 bg-default border border-transparent transition-all duration-150 ease-in-out cursor-pointer min-h-[36px]"
								class:active={($DashboardGroupNewStore?.quickFilters?.coins?.length ?? 0) > 0 && $DashboardGroupNewStore?.quickFilters?.coins?.includes(asset.coinCode)}
								on:click={() => handleQuickFilterCoin(asset.coinCode)}
							>
								<SvgIcon coinCode={asset.coinCode} showCoinCode={false} size={18} />
								<span class="fs85 t-5 lh-1 truncate">{asset.displayName}</span>
							</button>
						{/each}
					</div>
				</div>

				<div class="filter_section w-full! flex flex-col gap-2">
					<span class="fs80 t-6 text-muted lh-1 px-1 tracking-[0.02em] uppercase">Filter by Balance</span>
					<div class="balance_filter w-full! flex flex-row">
						<Dropdown
							className="w-[100px]!"
							elementClass="fs90 btr0 bbr0 br-0"
							items={[
								{ text: '>', value: eBalanceOperator['>'] },
								{ text: '<', value: eBalanceOperator['<'] },
								{ text: '=', value: eBalanceOperator['='] }
							]}
							size="md"
							bind:selectedValue={$DashboardGroupNewStore.quickFilters.balanceOperator}
						/>
						<Input
							size="md"
							autoFocus={$device.desktop}
							className="w-full! btl0 bbl0"
							componentClass="btl0 bbl0"
							format="currency"
							placeholder="Amount..."
							bind:valueUnmasked={$DashboardGroupNewStore.quickFilters.balanceAmount}
						/>
					</div>
				</div>
			</div>
		{/if}
	</div>
{/if}

<!-- <div class="flex w-full! items-center justify-center p-2 bg-default mt-2">
    <Checkbox text="Remember Filters" className="AlignCenter t-6" size="sm" on:checked={() => core.storeFilters()} bind:checked={$AccountsInterface.ui.filters.rememberFilter} />
</div> -->

<style>
	.coin_item.active {
		background: var(--bg-primary-light);
		border-color: var(--bba-primary);
	}

	.coin_item.active span {
		color: var(--bba-primary);
	}

	@media (min-width: 992px) {
		.coin_item:hover:not(.active) {
			background: var(--bg-whitesmoke);
			border-color: var(--border-color);
		}
	}
</style>
