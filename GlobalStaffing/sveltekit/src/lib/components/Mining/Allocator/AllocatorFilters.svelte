<script lang="ts">
	import { MiningPrepaymentStore, MiningPrepaymentUIStore, MiningPrepaymentUIData, MiningPrepaymentServices } from './services';
	import { eChoice } from '$services/misc/types';
	import Dropdown from '$elements/Dropdown.svelte';
	import Button from '$elements/Button.svelte';
	import ToggleSwitch from '$elements/ToggleSwitch.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import Daterange from '$components/elements/Daterange.svelte';
	import { device } from '$lib/services/utilities/general';
	import Label from '$elements/Label.svelte';

	export let validateId = 'payWrapContainerS1Filters';

	const miningPrepaymentUIData = new MiningPrepaymentUIData();
	const miningPrepaymentServices = new MiningPrepaymentServices();

	$: approvedChecked = $MiningPrepaymentStore.selectedFilters.approved === eChoice.Yes;
	$: processedChecked = $MiningPrepaymentStore.selectedFilters.processed === eChoice.Yes;
</script>

<div class="allocator-filters bg-frame b-r ss b-1 b-light flex w-full! flex-col gap-2 p-3 lg:flex-row">
	<div id={validateId} class="allocator-filters-fields flex w-full! flex-wrap items-end justify-start gap-2">
		<Dropdown
			label="Type"
			size="sm"
			className="t-5"
			elementClass="fs90"
			items={miningPrepaymentUIData.typeOptions}
			dropdownMinWidth={250}
			width={$device.desktop ? 90 : '100%'}
			itemsConstructor="text:Value, value:ID"
			bind:selectedValue={$MiningPrepaymentStore.selectedFilters.typeID}
		/>
		{#if $MiningPrepaymentUIStore.loadingFilters}
			<ContentLoader width={140} height={30} />
			<ContentLoader width={140} height={30} />
			<ContentLoader width={140} height={30} />
		{:else}
			{#each $MiningPrepaymentStore.filters as filter}
				<Dropdown
					label={filter.Name}
					size="sm"
					className="t-5"
					width={$device.desktop ? 140 : '100%'}
					search
					dropdownMinWidth={250}
					elementClass="fs90"
					placeholder="Select {filter.Name}"
					items={filter.Tags}
					itemsConstructor="text:tag, value:id"
					forceDefault={[{ tag: 'Any', id: 0 }]}
					bind:selectedValue={$MiningPrepaymentStore.selectedFilters[filter.Name]}
				/>
			{/each}
		{/if}
		<Daterange
			label="Date Range"
			size="sm"
			width={$device.desktop ? 180 : '100%'}
			preset="last 30 days"
			componentClass="fs80"
			labelClass="fs80 mb-1"
			bind:startDate={$MiningPrepaymentStore.selectedFilters.fromDt}
			bind:endDate={$MiningPrepaymentStore.selectedFilters.toDt}
		/>
		<div class="me-2 flex flex-col items-start gap-2">
			<Label text="Approved" className="fs80" />
			<ToggleSwitch
				checked={approvedChecked}
				on:check={() => ($MiningPrepaymentStore.selectedFilters.approved = eChoice.Yes)}
				on:uncheck={() => ($MiningPrepaymentStore.selectedFilters.approved = eChoice.No)}
			/>
		</div>
		<div class="flex flex-col items-start gap-2">
			<Label text="Processed" className="fs80" />
			<ToggleSwitch
				checked={processedChecked}
				on:check={() => ($MiningPrepaymentStore.selectedFilters.processed = eChoice.Yes)}
				on:uncheck={() => ($MiningPrepaymentStore.selectedFilters.processed = eChoice.No)}
			/>
		</div>
	</div>

	<div class="allocator-filters-actions mt-3 flex w-full flex-row items-center gap-2 self-end justify-self-end md:gap-1.5 lg:mt-0 lg:w-auto">
		<Button
			text="Rules"
			size={$device.desktop ? 'xs' : 'md'}
			kind="default"
			icon="pencil-square-o"
			iconSize={12}
			className="fs90 px-2 w-full md:w-auto"
			onClick={() => miningPrepaymentServices.showPaymentRules()}
		/>
		<Button text="Search" size={$device.desktop ? 'xs' : 'md'} kind="primary" className="fs90 px-3 w-full md:w-auto" validate={validateId} on:submit={() => miningPrepaymentServices.getInvoices()} />
	</div>
</div>
