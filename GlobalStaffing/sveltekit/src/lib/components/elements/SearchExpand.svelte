<!--
    BBA SearchExpand
    Developer: Kawsar Ahmed and Nate Fleimisch Bezlaj
    Example of use:
        <Search element="element id or class" child="child class name inside the parent" />

-->
<script lang="ts">
	import { onMount } from 'svelte';
	import { Search } from '$lib/services/elements';
	import { device, mobilesearch } from '$lib/services/utilities/general';

	export let className = '',
		componentClass = '',
		width = 45,
		side = 'left',
		searchString = '',
		expanded = false,
		maxWidth = 250,
		totalVisible: number | null = null;

	let ref: any,
		open = false;

	$: if ($device.change) {
		open = false;
		$mobilesearch.search = false;
		if ($device.desktop && expanded) {
			open = true;
		}
	}

	let alwaysOpenedMode = false;
	$: if (open && !alwaysOpenedMode) {
		document.addEventListener('click', documentClick, true);
		if (ref && ref.querySelector('input')) {
			ref.querySelector('input').focus();
			if ($device.mobile && $$props.element && $$props.child) {
				// setting mobilesearch true only for mobile
				$mobilesearch.search = true;
				$mobilesearch.searchParent = $$props.element;
				$mobilesearch.searchChild = $$props.child;
			}
		}
	} else {
		document.removeEventListener('click', documentClick, true);
	}

	const documentClick = (event: any) => {
		if (!expanded && event.target && !searchString && !event.target.classList.contains('bbSearchMini') && !event.target.closest('.bbSearchMini')) {
			open = false;
		}
	};

	onMount(() => {
		if ($device.desktop && expanded) {
			open = true;
			alwaysOpenedMode = true;
		}
		if (ref) {
			let searchIcon = ref.querySelector('.searchIcon');
			searchIcon.style.maxWidth = width + 'px';
			searchIcon.style.maxHeight = width + 'px';
		}
	});
</script>

<div style="width: 100%; display:inline-block;">
	<div
		bind:this={ref}
		class="bbSearchMini p-r d-flex jc-c ai-c {className} {side == 'right' ? 'float-end' : ''}"
		class:active={open && !$mobilesearch.search}
		style="width:{width}px; height:{width}px;"
		role="button"
		tabindex="0"
		on:click={() => (open = true)}
		on:keyup={() => (open = true)}
	>
		{#if !$mobilesearch.search}
			<Search
				on:complete
				bind:totalVisible
				isExpanded={open}
				{maxWidth}
				bind:searchString
				className="p-a bg-white ss br-100 {side == 'right' ? 'right' : 'left'} btn-white-default {componentClass}"
				{...$$restProps}
			/>
		{/if}
	</div>
</div>

<style>
	.bbSearchMini {
		cursor: pointer;
	}
	:global(.bbSearchMini .bbSearch) {
		top: 0;
		width: 100%;
		height: 100%;
		transition: all 0.25s cubic-bezier(0, 0.48, 0, 0.99);
	}
	:global(.bbSearchMini.active .bbSearch) {
		width: 300px;
	}
	:global(.bbSearchMini.mobile.active .bbSearch) {
		top: 1px;
		width: 100%;
		height: 7%;
		transition: all 0.2s cubic-bezier(0, 0.48, 0, 0.99);
	}
	:global(.bbSearchMini.mobile.active .bbSearch) {
		position: fixed !important;
		width: 100% !important;
	}
	:global(.bbSearchMini.active .btn-white-default) {
		background: var(--bg-white) !important;
	}
	:global(.bbSearchMini .bbSearch input.form-control) {
		border: none !important;
		background: none !important;
	}
	:global(.bbSearchMini.active .bbSearch input.form-control) {
		padding-right: 37px !important;
	}
	:global(.bbSearchMini .bbSearch .bbInput) {
		position: relative;
		overflow: hidden !important;
		width: 0px;
		background: none !important;
	}
	:global(.bbSearchMini.active .bbSearch .bbInput) {
		width: 100%;
	}
	:global(.bbSearchMini .bbSearch .searchIcon) {
		margin: 0 !important;
		z-index: 3;
		position: absolute !important;
		top: 0 !important;
		left: 0 !important;
		transform: none !important;
		width: 100% !important;
		height: 100% !important;
		display: flex;
		justify-content: center;
		align-items: center;
	}
</style>
