<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { get } from 'svelte/store';
	import { device } from '$lib/services/utilities/general';
	import { Dates, dateNowNoTimeUTCMinusDaysString, dateNowNoTimeUTCToString } from '$lib/services/utilities/dates';
	import { createEventDispatcher } from 'svelte';
	import ToggleButton from './ToggleButton.svelte';
	import Daterange from './Daterange.svelte';

	export let customButtonText: string | undefined = 'Custom';
	export let range: number[] = [7, 30, 90];
	export let customStartDate: string = '';
	export let customEndDate: string = '';
	export let selectedValue: number | 'custom' = 90;
	export let rangeDays: number = 90;
	export let isCustomSelected: boolean = false;
	export let className: string = '';

	const dispatch = createEventDispatcher();
	let ref: HTMLDivElement;
	let showCustom = false;
	let customButtonText_visible = customButtonText;

	const onSelect = () => {
		const value = selectedValue;
		if (value === 'custom') {
			showCustom = true;
			isCustomSelected = true;
		} else {
			showCustom = false;
			isCustomSelected = false;
			customEndDate = dateNowNoTimeUTCToString();
			customStartDate = dateNowNoTimeUTCMinusDaysString(selectedValue as number);
			rangeDays = selectedValue as number;
			dispatch('select', value);
		}
	};

	const closeCustomDateRange = () => {
		const days = calculateDays(customStartDate, customEndDate);
		rangeDays = days;
		if (days > 0) {
			selectedValue = days;
			isCustomSelected = true;
			if (days > 0 && !range.includes(days)) {
				customButtonText_visible = `${days}D`;
			} else {
				customButtonText_visible = customButtonText;
			}
			dispatch('select', days);
		}
		showCustom = false;
	};

	const calculateDays = (start: string | any, end: string | any): number => {
		if (!start || !end || typeof start !== 'string' || typeof end !== 'string') return 0;
		const startDate = parseDate(start);
		const endDate = parseDate(end);
		const days = Math.ceil((endDate.getTime() - startDate.getTime()) / (1000 * 60 * 60 * 24)) + 1;
		return isNaN(days) ? 0 : days;
	};
	const parseDate = (dateStr: string | any): Date => {
		if (!dateStr || typeof dateStr !== 'string') return new Date();
		if (dateStr.includes('/')) {
			const parts = dateStr.split('/');
			return new Date(Number(parts[2]), Number(parts[0]) - 1, Number(parts[1]));
		}
		return new Date(dateStr);
	};
</script>

<div class="relative flex flex-row items-end gap-2 {className}">
	{#if showCustom}
		<div class="absolute z-3 flex w-full">
			<Daterange
				bind:startDate={customStartDate}
				bind:endDate={customEndDate}
				maxYear={0}
				size="sm"
				on:close={closeCustomDateRange}
				componentClass="bg-darksmoke w-[50%]! bg-darksmoke fs85 t-6"
				componentDefaulClasses=""
				elementClass="b-0 bg-darksmoke"
				bgInputClass="bg-darksmoke"
				borderPill
				autoShow
			/>
		</div>
	{/if}

	<ToggleButton
		nav
		size="sm"
		className=""
		items={[...range.map((days) => ({ text: `${days}D`, value: days })), ...(customButtonText ? [{ text: customButtonText_visible, value: 'custom' }] : [])]}
		bind:selectedValue
		on:select={() => {
			onSelect();
		}}
	/>
</div>
