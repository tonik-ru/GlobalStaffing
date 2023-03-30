<script lang="ts">
	import ContentLoader from '../ContentLoader.svelte';
	export let full = false,
		className = '',
		tabsCount = 3;

	$: if (!tabsCount || tabsCount < 0) {
		tabsCount = 3;
	}
</script>

<div class="bbTabs d-flex w100 ns p-r {className}" class:full>
	{#each Array(tabsCount) as _, index (index)}
	<div class="bbTab p-r d-flex flex-row ai-c gap-2 {!index ? 'active' : ''}">
		<span class="lh-1">
			<ContentLoader width="100" height="16" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
				<rect x="0" y="0" rx="4" width="100%" height="16" />
			</ContentLoader>
		</span>
	</div>
	{/each}
</div>

<style>
	:global(.bbTab[disabled]) {
		opacity: 0.5;
		pointer-events: none;
		filter: grayscale(1);
	}

	:global(.bbTabs:not(.nav) .bbTab) {
		color: var(--text-color);
		padding: 15px 20px;
		text-decoration: none !important;
		font-weight: 600;
	}

	:global(.bbTabs.full .bbTab) {
		flex: 1;
	}

	:global(.bbTabs) {
		flex-direction: row;
	}
	:global(.bbTabs.side, .bbTabs.side .bbTabsGroup) {
		flex-direction: column;
	}

	:global(.bbTabs:not(.side) .bbTab.active, .bbTabs.sub .bbTab.active) {
		color: var(--text-color);
	}

	:global(.bbTabs:not(.side):not(.nav) .bbTab:after, .bbTabs.sub:not(.nav) .bbTab:after) {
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

	:global(.bbTabs:not(.side):not(.nav) .bbTab.active:after, .bbTabs.sub:not(.nav) .bbTab.active:after) {
		height: 3px;
		background: var(--bba-primary);
		bottom: -1px;
		z-index: 3;
		filter: grayscale(1);
	}

	.bbTab_gn {
		margin-bottom: 10px;
	}
	.bbTab_gn:not(:first-of-type) {
		margin-top: 25px;
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		/* REGULAR TABS */
		:global(.bbTabs:not(.nav) .bbTab:hover, .bbTabs:not(.side) .bbTab:hover, .bbTabs.sub .bbTab:hover) {
			color: var(--text-color);
		}
		.bbTabs:not(.full):not(.side):not(.nav):after {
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
		:global(.bbTabs:not(.side) .bbTab) {
			padding: 20px 28px;
			text-align: center;
			border: none !important;
			position: relative;
		}
		:global(.bbTabs:not(.side) .bbTab:hover:after, .bbTabs.sub .bbTab:hover:after) {
			height: 3px;
			background: var(--bba-primary);
			bottom: -1px;
			z-index: 3;
		}

		/* SIDE TABS */
		:global(.bbTabs.side, .bbTabs.side .bbTabsGroup) {
			gap: 5px;
		}
		:global(.bbTabs.side) {
			padding-right: 20px;
		}
		:global(.bbTabs.side .bbTab) {
			display: block;
			position: relative;
			width: 100%;
			float: none;
			padding: 10px 12px;
			clear: both;
			border: none;
			font-size: 14px;
			border-radius: 5px;
			background: var(--bg-white);
			box-shadow: var(--shadow-ticket);
		}
		:global(.bbTabs.side .bbTab.active, .bbTabs.side .bbTab:hover) {
			color: var(--bba-primary);
		}
	}

	/* ==========================================================================
   MOBILE ONLY
   ========================================================================== */
	@media (max-width: 767px) {
		:global(.bbTabs:not(.pages) .bbTab) {
			flex: 1;
			text-align: center;
			justify-content: center;
			align-items: center;
			padding: 20px 5px;
		}

		/* NAV MODE */
		.bbTabs.nav {
			position: relative;
			background: var(--bg-default);
			padding: 4px;
			border-radius: 100px;
		}
		:global(.bbTabs.nav .bbTab) {
			height: var(--control-size-lg);
			padding: 6px 12px;
			font-size: 13px;
			font-weight: 600;
			overflow: hidden;
			background: transparent !important;
			color: var(--text-muted);
			border-color: transparent;
			z-index: 2;
			white-space: nowrap;
			flex: 1;
			align-items: center;
			justify-content: center;
		}
		:global(.bbTabs.nav .bbTab.active) {
			color: var(--text-color);
		}
		:global(.bbTabs.nav .bbTab svg) {
			transition: all 0.15s ease;
		}
		:global(.bbTabs.nav .bbTab.active svg) {
			fill: var(--bg-primary);
		}
		.nav_active_bg {
			background: var(--bg-white);
			box-shadow: var(--shadow-menu);
			display: block;
			width: 100px;
			height: 0;
			border-radius: 25px;
			position: absolute;
			top: 0;
			left: 0;
			z-index: 1;
			transition: left 0.2s ease, width 0.15s ease;
		}

		/* PAGES AND SIDE->same-as-pages */
		:global(.bbTabs.pages .bbTab) {
			background: var(--bg-white);
			padding: 18px 18px;
			font-size: 16px;
		}
		:global(.bbTabs.pages :not(.bbTabsGroup) .bbTab) {
			border-radius: var(--border-radius);
		}
		:global(.bbTabs.pages .bbTabsGroup .bbTab) {
			border-radius: none;
		}
		:global(.bbTabs.pages .bbTabsGroup .bbTab:first-of-type) {
			border-top-left-radius: var(--border-radius-large);
			border-top-right-radius: var(--border-radius-large);
		}
		:global(.bbTabs.pages .bbTabsGroup .bbTab:last-of-type) {
			border-bottom-left-radius: var(--border-radius-large);
			border-bottom-right-radius: var(--border-radius-large);
		}
	}

	:global([data-theme='dark'] .bg-white) {
		--loader-primary: var(--input-bg);
	}
</style>