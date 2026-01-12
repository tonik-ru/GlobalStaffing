<script lang="ts">
	import { eChoice } from '$lib/services/misc/types';
	import { MiningInvoiceStore, MiningInvoiceUIStore, MiningInvoiceServices } from './services';
	import Dropdown from '$elements/Dropdown.svelte';
	import Button from '$elements/Button.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import Daterange from '$components/elements/Daterange.svelte';
	import Label from '$elements/Label.svelte';
	import ToggleSwitch from '$elements/ToggleSwitch.svelte';
	import { device } from '$lib/services/utilities/general';

	export let validateId = 'invoiceFiltersWrap';

	const miningInvoiceServices = new MiningInvoiceServices();

	const handleFilterSelect = async (filter: iAccountNFTAssetTagCategory) => {
		if (filter.Name === 'Client') {
			await miningInvoiceServices.clientSelection();
		}
	};

	$: approvedChecked = $MiningInvoiceStore.selectedFilters.approved === eChoice.Yes;
	$: processedChecked = $MiningInvoiceStore.selectedFilters.processed === eChoice.Yes;
</script>

<div class="invoice-filters bg-frame b-r ss b-1 b-light flex w-full! flex-col gap-2 p-3 lg:flex-row">
	<div id={validateId} class="invoice-filters-fields flex w-full! flex-wrap items-end justify-start gap-2">
		{#if $MiningInvoiceUIStore.loadingFilters}
			<ContentLoader width={140} height={30} />
			<ContentLoader width={140} height={30} />
			<ContentLoader width={140} height={30} />
		{:else}
			{#each $MiningInvoiceStore.filters ?? [] as filter}
				<Dropdown
					label={filter.Name}
					size="sm"
					className="t-5"
					width={$device.desktop ? 140 : '100%'}
					dropdownMinWidth={250}
					elementClass="fs90"
					placeholder="Select {filter.Name}"
					items={filter.Tags}
					itemsConstructor="text:tag, value:id"
					required={filter.Name === 'Client'}
					bind:selectedValue={$MiningInvoiceStore.selectedFilters[filter.Name]}
					on:select={() => handleFilterSelect(filter)}
				/>
			{/each}
		{/if}
		<Daterange
			label="Date Range"
			size="sm"
			width={$device.desktop ? 180 : '100%'}
			componentClass="fs80"
			labelClass="fs80 mb-1"
			bind:startDate={$MiningInvoiceStore.selectedFilters.fromDt}
			bind:endDate={$MiningInvoiceStore.selectedFilters.toDt}
		/>
		<div class="me-2 flex flex-col items-start gap-2">
			<Label text="Approved" className="fs80 " />
			<ToggleSwitch
				checked={processedChecked}
				on:check={() => ($MiningInvoiceStore.selectedFilters.processed = eChoice.Yes)}
				on:uncheck={() => ($MiningInvoiceStore.selectedFilters.processed = eChoice.No)}
			/>
		</div>
		<div class="me-2 flex flex-col items-start gap-2">
			<Label text="Settled" className="fs80" />
			<ToggleSwitch
				checked={approvedChecked}
				on:check={() => ($MiningInvoiceStore.selectedFilters.approved = eChoice.Yes)}
				on:uncheck={() => ($MiningInvoiceStore.selectedFilters.approved = eChoice.No)}
			/>
		</div>
	</div>

	<div class="invoice-filters-actions mt-2 flex w-full flex-row items-center gap-2 self-end justify-self-end md:gap-1.5 lg:mt-0 lg:w-auto">
		<Button text="Search" size={$device.desktop ? 'xs' : 'md'} kind="primary" className="fs90 px-3 w-full md:w-auto" validate={validateId} on:submit={() => miningInvoiceServices.getInvoices()} />
	</div>
</div>
