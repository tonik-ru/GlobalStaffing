<!--
    BBA Tip
    Developer: 
    Example of use:
        	

-->
<script lang="ts">
	import { SvgIcon, Device, Modal } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';

	export let className = '';
	export let size: string | number = 16;

	export let title: string = '',
		text: string = '',
		tooltip: string = '';

	if ($$props.size === undefined) {
		size = !$device.desktop ? 20 : 16;
	}

	if (tooltip && !text) {
		text = tooltip;
	}

	let hasSlots = $$slots.default != undefined ? true : false,
		openModal = false;

	const handleClick = () => {
		openModal = true;
	};
</script>

<div
	class="bbTip d-inline-flex c-p {className}"
	data-tip={$device.desktop && tooltip ? tooltip : undefined}
	on:click|preventDefault|stopPropagation={hasSlots || text || !$device.desktop ? handleClick : undefined}
	role="button"
	tabindex="0"
	on:keyup={(e) => {
		if (e.key === 'Enter' || e.key === ' ') {
			handleClick();
		}
	}}
	style="cursor: help;"
>
	<SvgIcon icon="help-circled" className="tipsvg text-muted-light" {size} />
</div>

{#if openModal}
	<Modal {title} {text} kind="" modalClass="z11" message open={true} on:close={() => (openModal = false)}>
		<slot />
	</Modal>
{/if}

<style>
	@media (min-width: 992px) {
		:global(.tipsvg:hover) {
			fill: var(--text-muted);
		}
	}
</style>
