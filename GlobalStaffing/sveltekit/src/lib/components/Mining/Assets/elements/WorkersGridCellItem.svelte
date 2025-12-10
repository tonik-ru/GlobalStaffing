<script lang="ts">
	import { FormatString } from '$lib/services/utilities/format';
	import ActiveStatus from './ActiveStatus.svelte';
	export let item: iAccountNFTAsset;
	export let header: Workers.GetTableColumnsWorkers;
	export let partOfGrid = true;
	export let renderTags = true;
	export let valueKey: string = 'bindName';
	export let data: any = null;

	let formatXPosition = header?.format?.includes('~x~') ? (header.format.split(' ')[0] === '~x~' ? 'left' : 'right') : null;
	let formatExtract = (header?.format?.includes('~x~') ? header.format.split('~x~')[1].split('~')[1].split('~')[0] : '') ?? '';
</script>

<div
	class="wg-c-item {header.format === '~icon~' || header[valueKey] === 'name' || header[valueKey] === 'internalName' ? 'flex flex-row items-center gap-1' : ''}"
	class:notGrid={!partOfGrid}
	role="cell"
	tabindex="0"
>
	{#if header[valueKey] === 'activeStatus'}
		<ActiveStatus {item} {header} />
	{:else}
		<span class="fs95">
			{#if header.format === 'date' && item[header[valueKey]].startsWith('000')}
				{#if !partOfGrid}
					--
				{/if}
			{:else if header.dataType === 'datetime'}
				{FormatString.DateWithTime(item[header[valueKey]])}
			{:else if header.format === 'date'}
				{FormatString.Date(item[header[valueKey]])}
			{:else if header.format === 'currency'}
				{FormatString.Currency(item[header[valueKey]])}
			{:else}
				{item[header[valueKey]]}
			{/if}
			{#if formatExtract}
				<span class=" fs80">
					{#if formatXPosition === 'left'}
						{item[formatExtract] + (header.suffix ?? '') || (header.suffix ?? '')}
					{/if}
				</span>
			{:else}
				{header.suffix ?? ''}
			{/if}
		</span>
	{/if}
	{#if renderTags && data?.poolMode ? header[valueKey] === 'internalName' : header[valueKey] === 'name'}
		{#if Array.isArray(item.tags) && item.tags.length}
			<div class="cell-tags ms-auto flex flex-row">
				{#each item.tags as tag, index}
					{#if index < 4}
						<span class="cell-tag flex items-center justify-center" data-tip={tag.tag} style="background-color: {tag.color};">{tag.icon}</span>
					{/if}
					{#if index === 4}
						<span class="text-muted-light fs90">...</span>
					{/if}
				{/each}
			</div>
		{/if}
	{/if}
</div>

<style>
	.wg-c-item:not(.notGrid) {
		padding: 2px 4px;
		font-size: 0.78rem;
		overflow: hidden;
		text-overflow: ellipsis;
		position: relative;
		width: 100%;
		white-space: nowrap;
	}
	.wg-c-item:not(.notGrid):hover {
		width: max-content;
		min-width: 100%;
		overflow: visible;
		background-color: var(--primary-light);
		position: relative;
		z-index: 3;
	}
	.wg-c-item:not(.notGrid):hover > span {
		background-color: var(--primary-light);
		padding-right: 5px;
	}

	.cell-tag {
		width: 13px;
		height: 13px;
		border-radius: 50px;
		font-size: 8px;
		text-align: center;
		border: 1px solid #30313c49;
		margin-right: 2px;
	}
</style>
