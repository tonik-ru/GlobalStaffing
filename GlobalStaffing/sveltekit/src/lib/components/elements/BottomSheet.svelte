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
<script context="module" lang="ts">
	let presentedArray: any[] = [];
	let presentedPaneID: string = '';
</script>

<script lang="ts">
	import { modals, bodyScroller } from './Modal.svelte';
	import { createEventDispatcher, onDestroy, tick } from 'svelte';
	import { CupertinoPane } from 'cupertino-pane';
	import { BackdropModule, FitHeightModule } from 'cupertino-pane/dist/modules';
	import { onMount } from 'svelte';
	import Portal from 'svelte-portal';
	import { page } from '$app/stores';

	let randomN = Math.floor(Math.random() * 10000);

	export let isHandler = false;
	export let id = 'bbBS-' + randomN,
		idBS = 'bbBS-' + randomN + 'i',
		parentElement = '',
		open: boolean = false,
		className: string = '',
		title: string = '',
		componentClass: string = '',
		itemsConstructor: string = '',
		pane: CupertinoPane | undefined = undefined;

	export let isInitializing = false;
	export let items: string | any[] = [];
	export let selectedValue: any = undefined;
	export let selectedItem = undefined;

	let itemTextKey = 'text',
		itemValueKey = 'value';
	let prevSelectedValue = undefined;
	let destroyed = false;
	let body = document.body,
		htmlTag = document.documentElement;

	const dispatch = createEventDispatcher();

	onMount(async () => {});

	onDestroy(async () => {
		dispatch('close');
	});

	const showPane = async () => {
		presentedPaneID = `#${idBS}`;
		destroyed = false;
		isInitializing = true;
		if (!isHandler) {
			await tick();
		}
		// if (bodyScroller) {
		// 	body.classList.add('noScroll');
		// 	htmlTag.classList.add('noScroll');
		// 	document.addEventListener('touchmove', preventScrolling, false);
		// }
		await handleItemsConstructor();
		if (!parentElement) parentElement = `#${id}`;

		pane = new CupertinoPane(presentedPaneID, {
			parentElement: !isHandler ? parentElement : undefined,
			backdrop: true,
			cssClass: `${id}`,
			ionContentScroll: true,
			buttonDestroy: true,
			bottomClose: true,
			modules: [BackdropModule, FitHeightModule],
			fitHeight: false,
			zStack: {
				pushElements: ['#bba'],
				cardYOffset: 0,
				cardZScale: 0.985,
				minPushHeight: 500,
				cardBorderRadius: 0
			}
		});
		pane.on('onBackdropTap', () => {
			destroyPane();
			dispatch('close');
		});
		pane.on('onDidDismiss', () => {
			destroyPane();
			dispatch('close');
		});
		pane.getPaneHeight();
		pane.updateScreenHeights();
		await pane.present({ animate: true });
		await pane.calcFitHeight(true);
		isInitializing = false;
		presentedArray.push(presentedPaneID);
		dispatch('open');
	};

	$: if (open && !presentedArray.includes(presentedPaneID)) {
		showPane();
	} else if (!open) {
		dispatch('close');
		if (presentedArray.includes(presentedPaneID)) {
			destroyPane();
		}
	}

	const destroyPane = async () => {
		if (destroyed) return;
		destroyed = true;
		await tick();
		if (pane) {
			await pane.destroy({ animate: true, destroyButton: true, transition: { duration: 100 } });
			if (!isHandler) {
				setTimeout(() => {
					let paneEl = document.querySelector(presentedPaneID);
					if (paneEl) paneEl.remove();
				}, 50);
				pane = undefined;
			}
		}
		open = false;
		presentedArray = presentedArray.filter(function (item) {
			return item !== presentedPaneID;
		});

		// if (!modals || (modals && bodyScroller)) {
		// 	body.classList.remove('noScroll');
		// 	htmlTag.classList.remove('noScroll');
		// }
		// document.removeEventListener('touchmove', preventScrolling, false);
	};

	const handleItemSelect = (item: any) => {
		let selValue = item[itemValueKey];
		prevSelectedValue = selectedValue;
		selectedValue = selValue;
		selectedItem = item;
		if (selectedValue && prevSelectedValue !== selectedValue) {
			dispatch('select', { detail: { item, selectedValue } });
		}
	};

	const handleItemsConstructor = async () => {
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

	const preventScrolling = (event: any) => {
		console.log('ps');
		event.preventDefault();
	};
</script>

<Portal target={document.body}>
	<div {id} class="bbBottomSheet {className ? className : ''}">
		{#if isHandler || (!isHandler && open)}
			<!--isHandler && pane-->
			<div id={idBS} class="cupertino-pane {componentClass ? componentClass : ''}">
				<ion-content scroll-y="true">
					<ion-drawer style="padding: 0 20px;">
						{#if title}
							<h2>{title}</h2>
						{/if}
						<div class="content" hide-on-bottom>
							<slot />
							<!-- {JSON.stringify(items)} -->
							{#if items.length}
								<div class="bbHM_items d-flex flex-column">
									{#each items as item}
										{#if item && item[itemTextKey]}
											<span class="bbHM_item d-flex flex-column ai-s jc-c px-2" on:click={() => handleItemSelect(item)} on:keyup={() => handleItemSelect(item)}>
												{item[itemTextKey]}
											</span>
										{/if}
									{/each}
								</div>
							{/if}
						</div>
					</ion-drawer>
				</ion-content>
			</div>
		{/if}
	</div>
</Portal>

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
	:global(.cupertino-pane-wrapper .pane) {
		background: var(--bg-white);
		color: var(--text-default);
	}
	:global(.cupertino-pane-wrapper .destroy-button) {
		top: 20px !important;
		right: 5px !important;
		background: var(--bg-default);
	}

	.bbHM_item {
		height: 3rem;
	}
</style>
