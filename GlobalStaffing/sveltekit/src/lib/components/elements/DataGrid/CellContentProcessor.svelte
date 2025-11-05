<script lang="ts">
	type T = $$Generic;
	import { FormatString } from '$lib/services/utilities/format';
	import { Dates } from '$services/utilities/dates';
	import Clipboard from '../Clipboard.svelte';
	export let header: iDataGridDynamicHeader | null = null;
	export let item: T;
	export let rowHover: boolean = false;

	$: value = item?.[header?.id?.toString() ?? ''] ?? '';
	let originalValue = structuredClone(value);
	$: if (header?.maxCharacters) {
		originalValue = structuredClone(value);
		if (header.truncate === 'center') {
			value = value.substring(0, header.maxCharacters / 2) + '...' + value.substring(value.length - header.maxCharacters / 2);
		} else if (header.truncate === 'end') {
			value = value.substring(0, header.maxCharacters) + '...';
		} else {
			value = value.substring(0, header.maxCharacters);
		}
	}
</script>

{#if header && header?.id && value !== undefined}
	{#if header.dataType === 'number'}
		{value}
	{:else if header.dataType === 'numberFormatted'}
		{FormatString.Number(value)}
	{:else if header.dataType === 'datetime'}
		<span class="nowrap">
			{FormatString.DateWithTime(value)}
		</span>
	{:else if header.dataType === 'date'}
		<span class="nowrap">
			{FormatString.Date(value)}
		</span>
	{:else if header.dataType === 'timeAgo'}
		<span class="nowrap">
			{Dates.TimeAgo(value)}
		</span>
	{:else if header.dataType === 'timeSince'}
		<span class="nowrap">
			{Dates.TimeSince(value)}
		</span>
	{:else if header.dataType === 'currency'}
		<span class="nowrap">
			{FormatString.Currency(value)}
		</span>
	{:else if header.dataType === 'percentage'}
		<span class="nowrap">
			{FormatString.Percentage(value)}
		</span>
	{:else if header.dataType === 'currencyShort'}
		<span class="nowrap">
			{FormatString.CurrencyShort(value)}
		</span>
	{:else if header.dataType === 'boolean'}
		<span class="nowrap">
			{value ? 'Yes' : 'No'}
		</span>
	{:else}
		<span class="nowrap" data-tip={originalValue}>
			{value}
			{header.suffix ?? ''}
		</span>
	{/if}
	{#if rowHover && header?.clipboard}
		<Clipboard clipboard={originalValue} tooltip={false} size={12} iconSize={10} className="mt-auto mb-auto" />
	{/if}
{/if}
