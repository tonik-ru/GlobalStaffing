<!--
    BBA Bottom Sheet
    Developer: Kawsar Ahmed, Nate
    Example of use:
      {#if open}
        <BottomSheet bind:open title="here title">
          <div>
            Slotted content here
          </div>
        </BottomSheet>
      {/if}
-->
<script lang="ts">
	import { BSHandler, BSReset } from '../modals/modalHandler';
	import { scrollY } from 'svelte-window-stores/viewport';
	import { createEventDispatcher } from 'svelte';
	import { CupertinoPane } from 'cupertino-pane';
	import { BackdropModule, FitHeightModule } from 'cupertino-pane/dist/modules';
	import { onMount } from 'svelte';

	export let open: boolean = false,
		className: string = '',
		title: string = '',
		componentClass: string = '',
		itemsConstructor: string = '';

	export let items = [];
	export let selectedValue = undefined;
	export let selectedItem = undefined;

	let itemTextKey = 'text',
		itemValueKey = 'value';
	let pane;
	let prevSelectedValue = undefined;

	const dispatch = createEventDispatcher();

	onMount(async () => {
		pane = new CupertinoPane('.cupertino-pane', {
			parentElement: '#bba',
			backdrop: true,
			buttonDestroy: true,
			bottomClose: true,
			modules: [BackdropModule, FitHeightModule],
			fitHeight: true,
		});
		await pane.present({ animate: true });
		pane.calcFitHeight();
		pane.updateScreenHeights();
		pane.on('onBackdropTap', () => destroyPane());
		pane.on('onDidDismiss', () => destroyPane());

		if (open) showPane();
	});

	const showPane = () => {
		document.body.classList.add('noScroll');
		document.documentElement.classList.add('noScroll');
		handleItemsConstructor();
		if (!pane) return;
		pane.present({ animate: true });
	};

	$: if (open) {
		showPane();
	} else {
		destroyPane();
	}

	const destroyPane = () => {
		open = false;
		document.body.classList.remove('noScroll');
		document.documentElement.classList.remove('noScroll');
		dispatch('close');
		if (pane) {
			pane.destroy();
		}
	};

	const handleItemSelect = (item) => {
		let selValue = item[itemValueKey];
		prevSelectedValue = selectedValue;
		selectedValue = selValue;
		selectedItem = item;
		if (selectedValue && prevSelectedValue !== selectedValue) {
			dispatch('select', { detail: { item, selectedValue } });
		}
	};

	const handleItemsConstructor = () => {
		if (itemsConstructor != '') {
			let icArr = itemsConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						itemTextKey = cRepl;
						if (items.length > 0 && items[items.length - 1][itemTextKey] == undefined) {
							itemTextKey = 'text';
						}
						break;
					case 'value':
						itemValueKey = cRepl;
						if (items.length > 0 && items[items.length - 1][itemValueKey] == undefined) {
							itemValueKey = 'value';
						}
						break;
				}
			}
		}
	};
</script>

<div class="bbBottomSheet {className ? className : ''}">
	<div class="cupertino-pane {componentClass ? componentClass : ''}">
		{#if title}
			<h2>{title}</h2>
		{/if}
		<div class="content" overflow-y hide-on-bottom>
			<slot />
			{#if items.length}
				<div class="bbHM_items d-flex flex-column">
					{#each items as item}
						{#if item}
							<span class="bbHM_item d-flex flex-column ai-s jc-c px-2" on:click={() => handleItemSelect(item)}>
								{item[itemTextKey]}
							</span>
						{/if}
					{/each}
				</div>
			{/if}
		</div>
	</div>
</div>

<style>
	.bbBottomSheet {
		z-index: 10;
	}
	.cupertino-pane {
		margin: 5px;
		padding: 10px;
		border-radius: 15px;
		/* height: 100%;  */
	}
	:global(.cupertino-pane-wrapper .destroy-button) {
		top: 20px !important;
		right: 5px !important;
	}

	.bbHM_item {
		height: 3rem;
	}
</style>
