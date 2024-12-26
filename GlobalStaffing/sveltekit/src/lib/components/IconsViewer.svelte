<script lang="ts">
	import { onMount } from 'svelte';
	import VirtualList from './elements/VirtualList2.svelte';

	const LOCALHOST = 'http://localhost:5555';
	const iconFiles: any = process.env.ICON_FILES;
	const ITEM_WIDTH = 75; // Width of each icon cell
	const ROW_HEIGHT = 130; // Fixed row height including padding

	let containerHeight: number;
	let containerWidth: number;
	let searchQuery = '';
	let filteredIcons: string[] = [];
	let searchTimeout: NodeJS.Timeout;
	let rows: string[][] = [];

	// Calculate rows based on container width
	$: {
		if (containerWidth) {
			const itemsPerRow = Math.max(1, Math.floor((containerWidth - 40) / ITEM_WIDTH)); // -40 for padding
			rows = [];
			for (let i = 0; i < filteredIcons.length; i += itemsPerRow) {
				rows.push(filteredIcons.slice(i, i + itemsPerRow));
			}
		}
	}

	function searchIcons(query: string, icons: string[]): string[] {
		if (!query.trim()) return icons;

		// Split the search query into individual terms
		const terms = query.toLowerCase().trim().split(/\s+/);

		return icons.filter((file: string) => {
			const iconPath = file.toLowerCase();
			// Check if all search terms are present in the icon path
			return terms.every((term) => iconPath.includes(term));
		});
	}

	$: {
		// Debounced search
		if (searchTimeout) clearTimeout(searchTimeout);
		searchTimeout = setTimeout(() => {
			filteredIcons = searchIcons(searchQuery, iconFiles);
		}, 300);
	}

	onMount(() => {
		filteredIcons = iconFiles;
		return () => {
			if (searchTimeout) clearTimeout(searchTimeout);
		};
	});

	function handleMouseOver(event: any) {
		event.currentTarget.classList.remove('mouseOff');
		event.currentTarget.classList.add('mouseOver');
	}

	function handleMouseLeave(event: any) {
		event.currentTarget.classList.remove('mouseOver');
		event.currentTarget.classList.add('mouseOff');
	}

	function handleClick(iconFile: string) {
		const iconName = iconFile.replace('src/assets/content/icons/', '').replace('.svg', '');
		if (navigator.clipboard) {
			let note: HTMLElement | null = document.getElementById('note');
			if (!note) return;
			navigator.clipboard.writeText(iconName).then(
				() => {
					if (note) note.style.display = '';
				},
				() => {
					if (note) note.style.display = '';
				}
			);
			setTimeout(() => {
				if (note) note.style.display = 'none';
			}, 3000);
		} else {
			alert("Browser doesn't support clipboard");
		}
	}

	function getIconName(iconFile: string) {
		return iconFile.replace('src/assets/content/icons/', '');
	}
</script>

<div id="note" style="display:none; position:fixed; top:0; left:0; width:100%; background:green; color:white; text-align:center; padding:10px; font-size:15px; font-weight:bold;">
	<span> Copied to clipboard successfully. </span>
</div>

<div class="content">
	<div class="desc">
		<h1>BBA Icons Package</h1>
		<p class="lead">Click on icons to copy path and name for use in BBA's "SvgIcon" components.</p>
		<div class="search-container">
			<input type="text" bind:value={searchQuery} placeholder="Search icons..." class="search-input" aria-label="Search icons" />
			{#if filteredIcons.length === 0}
				<p class="no-results">No icons found matching "{searchQuery}"</p>
			{:else}
				<p class="results-count">{filteredIcons.length} icons found</p>
			{/if}
		</div>
	</div>
	<div class="icon-list" bind:clientHeight={containerHeight} bind:clientWidth={containerWidth}>
		<VirtualList items={rows} itemHeight={ROW_HEIGHT}>
			<div slot="item" let:item={row} class="icon-row" style="height: {ROW_HEIGHT}px">
				{#each row as iconFile (iconFile)}
					<div class="icon-results__cell" on:click={() => handleClick(iconFile)} on:mouseover={handleMouseOver} on:mouseleave={handleMouseLeave}>
						<img class="icon-image" src={`${LOCALHOST}/${iconFile}`} alt={getIconName(iconFile)} loading="lazy" />
						<span class="wb-all">
							{getIconName(iconFile)}
						</span>
					</div>
				{/each}
			</div>
		</VirtualList>
	</div>
</div>

<style>
	:global(body) {
		background: rgba(0, 0, 0, 0.1);
	}
	.content {
		max-width: 1366px;
		margin: 100px auto;
		text-align: center;
	}
	.search-container {
		margin: 20px auto;
		max-width: 500px;
	}
	.search-input {
		width: 100%;
		padding: 12px 20px;
		font-size: 16px;
		border: 2px solid #ddd;
		border-radius: 8px;
		outline: none;
		transition: border-color 0.3s;
	}
	.search-input:focus {
		border-color: #4a90e2;
	}
	.no-results {
		color: #666;
		margin-top: 10px;
		font-style: italic;
	}
	.results-count {
		color: #666;
		margin-top: 10px;
		font-size: 14px;
	}
	.icon-list {
		box-sizing: border-box;
		margin: 50px auto;
		padding-left: 20px;
		padding-right: 20px;
		height: 70vh;
		overflow-y: auto;
		position: relative;
	}
	.icon-row {
		display: flex;
		flex-direction: row;
		justify-content: flex-start;
		align-items: flex-start;
		gap: 8px;
		width: 100%;
		box-sizing: border-box;
		padding: 10px 0;
	}
	.icon-results__cell {
		display: inline-flex;
		flex-direction: column;
		align-items: center;
		justify-content: center;
		transition: background-color 0.4s;
		cursor: pointer;
		border-radius: 8px;
		border: 2px solid transparent;
		box-sizing: border-box;
		width: 75px;
		height: 110px;
		padding: 8px 4px;
	}
	.icon-results__cell:hover {
		background-color: rgba(0, 0, 0, 0.05);
		border-color: #4a90e2;
	}
	.icon-image {
		width: 50px;
		height: 50px;
		background: #eee;
		border-radius: 4px;
		object-fit: contain;
	}
	.wb-all {
		word-break: break-all;
		font-size: 12px;
		margin-top: 8px;
	}
</style>
