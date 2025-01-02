<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	export let item: iAccountNFTAsset;
	export let header: Workers.GetTableColumnsWorkers;

	let formatXPosition = header?.format?.includes('~x~') ? (header.format.split(' ')[0] === '~x~' ? 'left' : 'right') : null;
	let formatExtract = (header?.format?.includes('~x~') ? header.format.split('~x~')[1].split('~')[1].split('~')[0] : '') ?? '';
</script>

<div class="wg-c-item" role="cell" tabindex="0">
	{#if header.bindName === 'status'}
		{#if item.activeStatus == 0}
			--
		{:else if item.activeStatus == 1}
			<SvgIcon size={16} icon="check-circle-green" data-tip="Machine is running" />
		{:else if item.activeStatus == 2}
			<SvgIcon size={16} icon="warning-black" className="text-warning" data-tip="Machine is running partially" />
		{:else if item.activeStatus == 3}
			<SvgIcon size={16} icon="warning-black" className="text-warning" data-tip="Machine is running - interruption detected" />
		{:else}
			<SvgIcon size={16} icon="warning-red" data-tip="Machine is down" />
		{/if}
	{:else}
		<span class="fs95">
			{#if header.dataType === 'datetime'}
				{FormatString.DateWithTime(item[header.bindName])}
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
</div>

<style>
	.wg-c-item {
		padding: 2px 4px;
		font-size: 0.78rem;
		overflow: hidden;
		text-overflow: ellipsis;
		position: relative;
		white-space: nowrap;
	}
	.wg-c-item:hover {
		width: max-content;
		overflow: visible;
		background-color: var(--primary-light);
		position: relative;
		z-index: 3;
	}

	.custom-tooltip {
		position: absolute;
		background: rgba(0, 0, 0, 0.8);
		color: white;
		padding: 5px 10px;
		border-radius: 4px;
		font-size: 12px;
		z-index: 1000;
		pointer-events: none;
		top: -100%;
	}
</style>
