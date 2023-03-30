<!--
    BBA Tip
    Developer: Nate
    Example of use:
        	

-->
<script lang="ts">
	import { SvgIcon, ModalHandler, Device } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';

	export const className = '';
	export const size: string | number = $device.mobile ? 20 : 16;
	export let title: string = '',
		text: string = '',
		tooltip: string = '';

	if (tooltip && !text) {
		text = tooltip;
	}

	let hasSlots = $$slots.default != undefined ? true : false,
		openModal = false;

	const handleClick = () => {
		openModal = true;
	};
</script>

<!-- data-tip="{!$device.mobile ? text: undefined}" data-btip={hasSlots && !$device.mobile ? true : undefined}-->
<div
	class="bbTip dib c-p {className}"
	data-tip={$device.desktop && tooltip ? tooltip : undefined}
	on:click|preventDefault|stopPropagation={hasSlots || text || $device.mobile ? handleClick : undefined}
>
	<SvgIcon icon="help-circled" className="tipsvg text-muted-light" {size} />
</div>

{#if openModal}
	<ModalHandler {title} {text} open={true} on:close={() => (openModal = false)}>
		<slot />
	</ModalHandler>
{/if}

<style>
	@media (min-width: 992px) {
		:global(.tipsvg:hover) {
			fill: var(--text-muted);
		}
	}
</style>
