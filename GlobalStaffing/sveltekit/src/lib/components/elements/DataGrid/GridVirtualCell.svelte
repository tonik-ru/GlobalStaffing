<script lang="ts">
	import { FormatString } from '$lib/services/utilities/format';
	import { SvgIcon } from '$lib/services/elements';
	import CellContentProcessor from './CellContentProcessor.svelte';

	// Define header structure as needed
	// interface HeaderType {
	// 	id?: string | number;
	// 	format?: string;
	// 	dataType?: string;
	// 	[key: string]: any; // Allow any additional properties
	// }

	export let item: any;
	export let header: iDataGridDynamicHeader;
	export let className = '';
	export let rowHover: boolean = false;

	// Extract formatting information
	let formatXPosition = header?.format?.includes('~x~') ? (header.format.split(' ')[0] === '~x~' ? 'left' : 'right') : null;
	let formatExtract = (header?.format?.includes('~x~') ? header.format.split('~x~')[1]?.split('~')[1]?.split('~')[0] : '') ?? '';

	// Get the value from the item based on header id
	function getCellValue(item: any, header: iDataGridDynamicHeader) {
		if (!item) return '';
		const id = header.id?.toString() || '';
		return id.split('.').reduce((obj, key) => (obj && obj[key] !== undefined ? obj[key] : null), item);
	}

	// Get the formatted value
	$: value = getCellValue(item, header);
</script>

<div class="grid-virtual-cell {className}" role="cell" tabindex="0">
	{#if header.format === '~icon~'}
		<SvgIcon icon={value} size={14} />
	{:else if header.format === '~boolean~'}
		<span class={value ? 'text-success' : 'text-danger'}>
			<SvgIcon icon={value ? 'check' : 'times'} size={14} />
		</span>
	{:else}
		<span class="cell-text">
			{#if header.format === 'datetime' || header.dataType === 'datetime'}
				{#if value && !String(value).startsWith('000')}
					{FormatString.DateWithTime(value)}
				{:else}
					--
				{/if}
			{:else if header.format === 'date'}
				{#if value && !String(value).startsWith('000')}
					{FormatString.Date(value)}
				{:else}
					--
				{/if}
			{:else if header.format === 'currency'}
				{FormatString.Currency(value)}
			{:else}
				<!-- {value !== null && value !== undefined ? value : ''} -->
				<CellContentProcessor {rowHover} {header} {item} />
			{/if}

			{#if formatExtract}
				<span class="format-extract fs80">
					{#if formatXPosition === 'left'}
						{getCellValue(item, { id: formatExtract }) + (header.suffix ?? '') || ''}
					{:else if formatXPosition === 'right'}
						{getCellValue(item, { id: formatExtract }) + (header.suffix ?? '') || ''}
					{/if}
				</span>
			{:else}
				{header.suffix ?? ''}
			{/if}
		</span>
	{/if}
</div>

<style>
	.grid-virtual-cell {
		display: flex;
		align-items: center;
		width: 100%;
		height: 100%;
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
	}

	.cell-text {
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
		/* font-size: 0.85rem; */
	}

	.format-extract {
		margin-left: 4px;
		opacity: 0.8;
	}
</style>
