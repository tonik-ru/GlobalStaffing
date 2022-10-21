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
	import { createEventDispatcher, tick } from 'svelte';
	import { CupertinoPane } from 'cupertino-pane';
	import { BackdropModule, FitHeightModule } from 'cupertino-pane/dist/modules';
	import { onMount } from 'svelte';

	let randomN = Math.floor(Math.random() * 10000);

	export let id = 'bbBS-' + randomN,
		parentElement = '',
		open: boolean = false,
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
	let destroyed = false;

	const dispatch = createEventDispatcher();

	let isMounted = false;
	onMount(async () => {
		isMounted = true;
	});

	const showPane = async () => {
		destroyed = false;
		await tick();
		console.log('run');
		document.body.classList.add('noScroll');
		document.documentElement.classList.add('noScroll');
		handleItemsConstructor();
		// if (!pane) return;

		if (!parentElement) parentElement = `#${id}`;

		pane = new CupertinoPane('.cupertino-pane', {
			parentElement: parentElement,
			backdrop: true,
			cssClass: `${id}`,
			buttonDestroy: true,
			bottomClose: true,
			modules: [BackdropModule, FitHeightModule],
			fitHeight: true,
			// zStack: {
			// 	pushElements: parentElement == 'body' ? ['#bba'] : [],
			// 	cardZScale: 0.98,
			// },
		});
		await pane.present({ animate: true });
		pane.on('onBackdropTap', () => destroyPane());
		pane.on('onDidDismiss', () => destroyPane());
		pane.on();
		pane.calcFitHeight();
		pane.updateScreenHeights();
	};

	$: if (open) {
		showPane();
	} else {
		destroyPane();
	}

	const destroyPane = async () => {
		if (destroyed) return;
		destroyed = true;
		if (pane) {
			await pane.destroy({ animate: true, destroyButton: true });
			if (pane) {
				if (pane.el) {
					pane.el.remove();
				}
				if (pane.paneEl) {
					pane.paneEl.remove();
				}
				if (pane.wrapperEl) {
					pane.wrapperEl.remove();
				}
			}
		}
		pane = undefined;
		document.body.classList.remove('noScroll');
		document.documentElement.classList.remove('noScroll');
		open = false;
		dispatch('close');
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

<div {id} class="bbBottomSheet {className ? className : ''}">
	{#if open}
		<div class="cupertino-pane {componentClass ? componentClass : ''}">
			{#if title}
				<h2>{title}</h2>
			{/if}
			<div class="content" hide-on-bottom>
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
	{/if}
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
