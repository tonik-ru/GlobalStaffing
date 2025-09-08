<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';
	import { device, runA11yKeyup } from '$lib/services/utilities/general';
	export let tab: UI.tabs, _activeInternal: string | undefined, handleActiveTab: (tab: UI.tabs) => void;
	export let side = false;
	export let minimal = false;
	export let mobileKind = 'normal';

	const keyup = (e: UI.keyboardEventH) => {
		runA11yKeyup(e, handleActiveTab, tab);
	};
</script>

<div
	class="bbTab p-r d-flex flex-row ai-c gap-2 {!tab.url && _activeInternal && (_activeInternal == tab.route || _activeInternal == tab.name) ? 'active' : ''}"
	class:minimal
	class:side
	role="button"
	tabindex="0"
	on:click|preventDefault={() => handleActiveTab(tab)}
	on:keyup={(e) => e.key === 'Enter' && keyup(e)}
>
	{#if tab.icon}
		<span class="d-flex ai-c jc-c {minimal ? 'ps-1' : 'bg-default br-100 p-2 '}" style={!minimal ? 'width:33px; height:33px' : 'height:25px'}>
			<SvgIcon icon={tab.icon} size={tab.iconSize ? tab.iconSize : 14} />
		</span>
	{/if}
	<span class="lh-1">
		{tab.title}
	</span>
	{#if !$device.desktop && mobileKind == 'pages'}
		<div class="p-a l-r l-t50 me-3 ni">
			<SvgIcon icon="arrow-right" size={16} />
		</div>
	{/if}
</div>

<style>
	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		.bbTab.side.minimal {
			color: var(--text-muted-dark) !important;
		}
		.bbTab.side.minimal.active {
			background: var(--bg-primary);
			color: var(--bg-primary-text) !important;
			border-radius: var(--border-radius);
			box-shadow: var(--shadow-ss);
		}
	}
</style>
