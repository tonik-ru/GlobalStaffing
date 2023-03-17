<script lang="ts">
	import { SvgIcon } from '../../services/elements';
	import { device, runA11yKeyup } from '../../services/utilities/general';
	export let tab: iTabs, _activeInternal: string | undefined, handleActiveTab: (tab: iTabs) => void;
	export let side = false;
	export let mobileKind = 'normal';

	const keyup = (e: tKeyboardEventH) => {
		runA11yKeyup(e, handleActiveTab, tab);
	}
</script>

<div
	class="bbTab p-r d-flex flex-row ai-c gap-2 {!tab.url && _activeInternal && (_activeInternal == tab.route || _activeInternal == tab.name) ? 'active' : ''}"
	role="button"
	tabindex="0"
	on:click|preventDefault={() => handleActiveTab(tab)}
	on:keyup={(e) => keyup(e)}
>
	{#if tab.icon}
		<span class="bg-default br-100 p-2 d-flex ai-c jc-c" style="width:33px; height:33px">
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
