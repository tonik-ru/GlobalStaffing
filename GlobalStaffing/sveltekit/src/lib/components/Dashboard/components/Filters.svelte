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
		<div class="flex flex-row !w-full my-2 items-center justify-center ns">
			<hr class="!w-full" />
			<span class="fs75 t-6 text-neutral bg-default px-3 py-2 lh-1 br-100 nowrap">Dynamic Group Filters</span>
			<hr class="!w-full" />
		</div>
	{/if} -->
{/if}

{#if $DashboardGroupNewStore.filters.dynamicGrouping}
	<div class="!w-full mt-2 flex flex-col gap-2">
		{#if type === 'full'}
			<!-- <Label text="Wallet Types" className="m0 p0" /> -->
			<div class="!w-full flex flex-col gap-2">
				<ToggleButton
					label="Exposure"
					nav
					light
					size="sm"
					className="!w-full mb-1"
					buttonClass="mfs75"
					elementClass=""
					items={$AccountsInterface.ui.filters.walletTypesFilter.security.items}
					bind:selectedValue={$DashboardGroupNewStore.filters.exposure}
				/>
				<ToggleButton
					label="Ownership"
					nav
					light
					size="sm"
					className="!w-full mb-1"
					buttonClass="mfs75"
					items={$AccountsInterface.ui.filters.walletTypesFilter.type.items}
					bind:selectedValue={$DashboardGroupNewStore.filters.ownership}
				/>
				<ToggleButton
					label="Pinned"
					nav
					light
					size="sm"
					className="!w-full mb-1"
					buttonClass="mfs75"
					items={$AccountsInterface.ui.filters.walletTypesFilter.pinned.items}
					bind:selectedValue={$DashboardGroupNewStore.filters.pinned}
				/>
			</div>
			<Label text="Coins" subText="If left unselected, all coins will be included" className=" p0 mt-2 mb-0" />
			<div class="dashScope !w-full grid" style="grid-template-columns: 2fr 2fr 2fr; gap: 0;">
				{#each $AccountsInterface.objects.availableAssets as asset}
					<span
						class="gs_cm_item lh-md !w-full fs85 t-5 flex px-2 py-1"
						style="min-width: 100%; max-width: 100%; word-break: break-word;"
						class:active={$DashboardGroupNewStore?.filters?.coins && $DashboardGroupNewStore?.filters?.coins?.length > 0 && $DashboardGroupNewStore.filters.coins?.includes(asset.coinCode)}
						on:click={() => dashboardGroups.handleCoinsFilter(asset.coinCode)}
						on:keyup={(e) => {
							if (e.key === 'Enter') {
								dashboardGroups.handleCoinsFilter(asset.coinCode);
							}
						}}
						role="button"
						tabindex="0"
					>
						<span class="flex flex-row items-center gap-1 truncate">
							<SvgIcon coinCode={asset.coinCode} showCoinCode={false} size={20} />
							<span class="truncate">{asset.displayName}</span>
						</span>
					</span>
				{/each}
			</div>

			<Label text="Balance" className="p0 mt-2 mb-0" />

			<div class="!w-full flex flex-row">
				<Dropdown
					className="w30 mw50"
					elementClass="fs90 btr0 bbr0 br-0 mfs75 ps-2 md:ps-4"
					items={[
						{ text: 'Greater Than', value: eBalanceOperator['>'] },
						{ text: 'Less Than', value: eBalanceOperator['<'] },
						{ text: 'Equal To', value: eBalanceOperator['='] }
					]}
					size="md"
					bind:selectedValue={$DashboardGroupNewStore.filters.balanceOperator}
				/>

				<Input size="md" className="!w-full btl0 bbl0" componentClass="btl0 bbl0" format="currency" placeholder="Amount..." bind:valueUnmasked={$DashboardGroupNewStore.filters.balanceAmount} />
			</div>
		{:else}
			<div class="px-3 pb-3">
				<div class="dashScope !w-full grid" style="grid-template-columns: 2fr 2fr; gap: 0;">
					{#each $DashboardGroupsStore.availableAssets as asset}
						<span
							class="gs_cm_item lh-md !w-full fs85 t-5 flex px-2 py-1"
							style="min-width: 100%; max-width: 100%; word-break: break-word;"
							class:active={$DashboardGroupNewStore?.quickFilters?.coins &&
								$DashboardGroupNewStore?.quickFilters?.coins?.length > 0 &&
								$DashboardGroupNewStore.quickFilters.coins?.includes(asset.coinCode)}
							on:click={() => handleQuickFilterCoin(asset.coinCode)}
							on:keyup={(e) => {
								if (e.key === 'Enter') {
									handleQuickFilterCoin(asset.coinCode);
								}
							}}
							role="button"
							tabindex="0"
						>
							<span class="flex flex-row items-center gap-1 truncate">
								<SvgIcon coinCode={asset.coinCode} showCoinCode={false} size={20} />
								<span class="truncate">{asset.displayName}</span>
							</span>
						</span>
					{/each}
				</div>

				<Label text="Balance" className="p0 mt-2 mb-0" />

				<div class="!w-full flex flex-row">
					<Dropdown
						className="w30"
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
						className="!w-full btl0 bbl0"
						componentClass="btl0 bbl0"
						format="currency"
						placeholder="Amount..."
						bind:valueUnmasked={$DashboardGroupNewStore.quickFilters.balanceAmount}
					/>
				</div>
			</div>
		{/if}
	</div>
{/if}

<!-- <div class="flex !w-full items-center justify-center p-2 bg-default mt-2">
    <Checkbox text="Remember Filters" className="AlignCenter t-6" size="sm" on:checked={() => core.storeFilters()} bind:checked={$AccountsInterface.ui.filters.rememberFilter} />
</div> -->

<style>
	:global(body .dashScope .gs_cm_item.active) {
		background: none !important;
	}
	:global(.dashScope .gs_cm_item) {
		position: relative;
		padding-left: 25px !important;
	}
	:global(.dashScope .gs_cm_item:before) {
		content: '';
		display: block;
		width: 16px;
		height: 16px;
		position: absolute;
		top: calc(50% - 8px);
		left: 0px;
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
</style>
