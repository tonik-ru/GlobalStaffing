<script lang="ts">
	import { SvgIcon, Status } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	export let item: iAccountNFTAsset;
	export let header: Workers.GetTableColumnsWorkers;
	export let partOfGrid = true;
	export let renderTags = true;

	let formatXPosition = header?.format?.includes('~x~') ? (header.format.split(' ')[0] === '~x~' ? 'left' : 'right') : null;
	let formatExtract = (header?.format?.includes('~x~') ? header.format.split('~x~')[1].split('~')[1].split('~')[0] : '') ?? '';
</script>

<div class="wg-c-item {header.format === '~icon~' || header.bindName === 'name' ? 'd-flex flex-row gap-1 ai-c' : ''}" class:notGrid={!partOfGrid} role="cell" tabindex="0">
	{#if header.bindName === 'activeStatus'}
		{#if item.activeStatus == 0}
			--
		{:else if item.activeStatus == 1}
			<Status kind="success" text="ACTIVE" tip="Machine is running" className="fs80" />
			<!-- <SvgIcon size={16} icon="check-circle-green" data-tip="Machine is running" /> -->
		{:else if item.activeStatus == 2}
			<Status kind="warning" text="PARTIAL" tip="Machine is running partially" className="fs80" />
			<!-- <SvgIcon size={16} icon="warning-black" className="text-warning" data-tip="Machine is running partially" /> -->
		{:else if item.activeStatus == 3}
			<Status kind="warning" text="INTERUPT" tip="Machine is running - interruption detected" className="fs80" />
			<!-- <SvgIcon size={16} icon="warning-black" className="text-warning" data-tip="Machine is running - interruption detected" /> -->
		{:else}
			<Status kind="error" text="DOWN" tip="Machine is down" className="fs80" />
			<!-- <SvgIcon size={16} icon="warning-red" data-tip="Machine is down" /> -->
		{/if}
	{:else}
		<span class="fs95">
			{#if header.format === 'date' && item[header.bindName].startsWith('000')}
				{#if !partOfGrid}
					--
				{/if}
			{:else if header.dataType === 'datetime'}
				{FormatString.DateWithTime(item[header.bindName])}
			{:else if header.format === 'date' && header.dataType === 'datetime'}
				{FormatString.Date(item[header.bindName])}
			{:else if header.format === 'currency'}
				{FormatString.Currency(item[header.bindName])}
			{:else}
				{item[header.bindName]}
			{/if}
			{#if formatExtract}
				<span class=" fs80">
					{#if formatXPosition === 'left'}
						{item[formatExtract]}
					{/if}
				</span>
			{/if}
		</span>
	{/if}
	{#if renderTags && header.bindName === 'name'}
		{#if Array.isArray(item.tags) && item.tags.length}
			<div class="cell-tags d-flex flex-row ms-auto">
				{#each item.tags as tag, index}
					{#if index < 4}
						<span class="cell-tag d-flex ai-c jc-c" data-tip={tag.tag} style="background-color: {tag.color};">{tag.icon}</span>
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
	.wg-c-item {
	}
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
