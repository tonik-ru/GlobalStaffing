<script lang="ts">
	type T = $$Generic;
	import { FormatString } from '$lib/services/utilities/format';
	import { Dates } from '$services/utilities/dates';
	import Clipboard from '../Clipboard.svelte';
	import Link from '../Link.svelte';
	import SvgIcon from '../SvgIcon.svelte';
	export let header: iDataGridDynamicHeader | null = null;
	export let item: T;
	export let rowHover: boolean = false;

	$: value = item?.[header?.id?.toString() ?? ''] ?? '';
	let originalValue = structuredClone(value);
	$: if (header?.maxCharacters) {
		originalValue = structuredClone(value);
		if (header.truncate === 'center') {
			value = value ? value.substring(0, header.maxCharacters / 2) + '...' + value.substring(value.length - header.maxCharacters / 2) : '';
		} else if (header.truncate === 'end') {
			value = value ? value.substring(0, header.maxCharacters) + '...' : '';
		} else {
			value = value ? value.substring(0, header.maxCharacters) : '';
		}
	}
</script>

{#if header && header?.id && value !== undefined}
	{#if header.dataType}
		<span class="nowrap">
			{#if header.prefix && header.dataType}
				{header.prefix}
			{/if}
			{#if header.dataType === 'number'}
				{value}
			{:else if header.dataType === 'numberFormatted'}
				{FormatString.Number(value)}
			{:else if header.dataType === 'datetime'}
				{FormatString.DateWithTime(value)}
			{:else if header.dataType === 'date'}
				{FormatString.Date(value)}
			{:else if header.dataType === 'timeAgo'}
				{Dates.TimeAgo(value)}
			{:else if header.dataType === 'timeSince'}
				{Dates.TimeSince(value)}
			{:else if header.dataType === 'currency'}
				{FormatString.Currency(value)}
			{:else if header.dataType === 'percentage'}
				{FormatString.Percentage(value)}
			{:else if header.dataType === 'currencyShort'}
				{FormatString.CurrencyShort(value)}
			{:else if header.dataType === 'boolean'}
				{value ? 'Yes' : 'No'}
			{:else if header.dataType === 'boolean-graphic'}
				<div class="flex items-center justify-center" style="width:20px;">
					{#if value}
						<SvgIcon icon="check-black" className="text-success" size={14} />
					{:else}
						<SvgIcon icon="close" className="text-danger" size={10} />
					{/if}
				</div>
			{:else if header.dataType === 'link'}
				<Link href={header.linkBindKey ? (item[header.linkBindKey] ?? originalValue ?? value) : (originalValue ?? value)} text={value} target="_blank" />
			{/if}
		</span>
	{:else}
		<span class="nowrap" data-tip={originalValue}>
			{#if header.prefix}
				{header.prefix}
			{/if}
			{value}
			{header.suffix ?? ''}
		</span>
	{/if}
	{#if rowHover && header?.clipboard}
		<Clipboard clipboard={originalValue} tooltip={false} size={12} iconSize={10} className="mt-auto mb-auto" />
	{/if}
{/if}
