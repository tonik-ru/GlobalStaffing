<script lang="ts">
	import ContentLoader from '../ContentLoader.svelte';
	export let full = false,
		className = '',
		tabsCount = 3;

	$: if (!tabsCount || tabsCount < 0) {
		tabsCount = 3;
	}
</script>

<div class="bbTabs d-flex flex-row w100 {className}" class:full>
	{#each Array(tabsCount) as _, index (index)}
		<span class="bbTab p-r fs110 lh-1 {!index ? 'active' : ''}">
			<ContentLoader width="100" height="16" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
				<rect x="0" y="0" rx="4" width="100%" height="16" />
			</ContentLoader>
		</span>
	{/each}
</div>

<style>
	.bbTabs:not(.nav) .bbTab {
		color: var(--text-color) !important;
		padding: 15px 20px;
		text-decoration: none !important;
		font-weight: 600;
	}
	.bbTab:not(.nav).active,
	.bbTab:not(.nav):hover {
		color: var(--bg-primary-text) !important;
	}

	.bbTabs.full {
		width: 100%;
	}
	.bbTabs.full:not(.side) .bbTab {
		flex: 1;
	}

	.bbTabs:not(.full) {
		position: relative;
	}

	.bbTabs:not(.side):not(.nav) .bbTab:after,
	.bbTabs.sub:not(.nav) .bbTab:after {
		content: '';
		width: 100%;
		height: 1px;
		background: var(--border-color-light);
		bottom: 0px;
		left: 0;
		z-index: 2;
		display: block;
		position: absolute;
	}

	.bbTabs:not(.side):not(.nav) .bbTab.active:after,
	.bbTabs.sub:not(.nav) .bbTab.active:after {
		height: 3px;
		background: var(--bg-primary);
		bottom: -1px;
		z-index: 3;
		filter: grayscale(1);
	}

	:global([data-theme='dark'] .bg-white) {
		--loader-primary: var(--input-bg);
	}
</style>