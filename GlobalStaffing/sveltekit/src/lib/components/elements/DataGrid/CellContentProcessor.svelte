<script lang="ts">
	type T = $$Generic;
	import { FormatString } from '$lib/services/utilities/format';
	import { Dates } from '$services/utilities/dates';
	export let header: iDataGridDynamicHeader | null = null;
	export let item: T;
</script>

{#if header && header?.id && item?.[header.id] !== undefined}
	{#if header.dataType === 'number'}
		{item[header.id] ?? ''}
	{:else if header.dataType === 'numberFormatted'}
		{FormatString.Number(item[header.id])}
	{:else if header.dataType === 'datetime'}
		<span class="nowrap">
			{FormatString.DateWithTime(item[header.id])}
		</span>
	{:else if header.dataType === 'date'}
		<span class="nowrap">
			{FormatString.Date(item[header.id])}
		</span>
	{:else if header.dataType === 'timeAgo'}
		<span class="nowrap">
			{Dates.TimeAgo(item[header.id])}
		</span>
	{:else if header.dataType === 'timeSince'}
		<span class="nowrap">
			{Dates.TimeSince(item[header.id])}
		</span>
	{:else if header.dataType === 'currency'}
		<span class="nowrap">
			{FormatString.Currency(item[header.id])}
		</span>
	{:else if header.dataType === 'percentage'}
		<span class="nowrap">
			{FormatString.Percentage(item[header.id])}
		</span>
	{:else if header.dataType === 'currencyShort'}
		<span class="nowrap">
			{FormatString.CurrencyShort(item[header.id])}
		</span>
	{:else if header.dataType === 'boolean'}
		<span class="nowrap">
			{item[header.id] ? 'Yes' : 'No'}
		</span>
	{:else}
		<span class="nowrap">
			{item[header.id] ?? ''}
			{header.suffix ?? ''}
		</span>
	{/if}
{/if}
