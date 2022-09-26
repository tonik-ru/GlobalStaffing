<script lang="ts">
	import { BSHandler, BSReset } from '../modals/modalHandler';
	import { createEventDispatcher } from 'svelte';
	import { CupertinoPane } from 'cupertino-pane';
	import { onMount } from 'svelte';

	export let open: boolean = false,
		className: string = '',
		title: string = '',
		componentClass: string = '',
		itemsConstructor: string = '';

	export let items = [];
	export let selectedValue = undefined;

	let itemTextKey = 'text',
		itemValueKey = 'value';
	let pane;
	let prevSelectedValue = undefined;

	const dispatch = createEventDispatcher();

	onMount(() => {
		pane = new CupertinoPane('.cupertino-pane', {
			backdrop: true,
			buttonDestroy: true,
			bottomClose: true,
			// onBackdropTap: () => destroyPane(),
			// onDidDismiss: () => destroyPane(),
		});
		pane.on('onBackdropTap', () => destroyPane());
		pane.on('onDidDismiss', () => destroyPane());

		if (open) showPane();
	});

	const showPane = () => {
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
		if (pane) {
			pane.destroy();
		}
	};

	const handleItemSelect = (item) => {
		let selValue = item[itemValueKey];
		prevSelectedValue = selectedValue;
		selectedValue = selValue;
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

<!--
    BBA Bottom Sheet
    Developer: Kawsar Ahmed
    Example of use:
      {#if open}
        <BottomSheet bind:open title="here title">
          <div>
            Slotted content here
          </div>
        </BottomSheet>
      {/if}
-->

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
						<span class="bbHM_item d-flex flex-column align-items-start justify-content-center px-2" on:click={() => handleItemSelect(item)}>
							{item[itemTextKey]}
						</span>
					{/each}
				</div>
			{/if}
		</div>
	</div>
</div>

<style>
	.bbBottomSheet {
		z-index: 999;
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
