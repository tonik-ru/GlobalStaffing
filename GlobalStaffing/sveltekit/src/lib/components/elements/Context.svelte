<!--
    BBA Context Menu (left mouse click and tap)
    Developer: Nejc 
    Example of use:
        <Context items={[
            {text: "Edit", value: "1", onClick: () => functionName(optionalArg) },
            {text: "Remove", value: "0", icon: 'cross' },
            {},  // this is replaced with separator (<hr/>)
            {text: "Something", value: "1", onClick: () => location.replace("/something") }
            ]}>
        </Context>
-->
<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { BSCreate } from '../modals/modalHandler';
	import { BottomSheet } from '$lib/services/elements';
	import { onBSClose } from '../modals/BSHandler.svelte';

	class ItemsConstructor {
		text: string = '';
		value: string | number = '';
		onClick?: VoidFunction | Promise<void> | undefined = undefined;
	}

	/* Element options */
	export let items: (iContextItem | null)[] = [];
	export let keepOpen = false; // if true it will keep context menu open when item is clicked
	export let activate = false; // will toggle active class on item when clicked
	export let single = false; // works with activate prop, it will only allow one item to be active at a time
	export let className: string = '';
	export let contextClass: string = '';
	export let icon = 'menu-dots';
	export let iconSize = 'xxs';
	export let kind: '' | 'default' | 'white' = ''; // white
	export let size: '' | 'sm' | 'xs' = ''; //sm
	export let title = '';
	/* End element options */

	export let itemsConstructor = {} as ItemsConstructor;

	export const text: string = '';
	export const value: string | number = '';
	export const onClick = undefined;
	export let replaceCloseIcon = true;

	export let ref: HTMLDivElement | null = null; /** Obtain a reference to the button HTML element */
	export let open = false;

	let body = document.body;
	let isMounted = false;

	onMount(async () => {
		isMounted = true;
	});

	onDestroy(async () => {
		open = false;
		if (!$device.desktop) {
			await handleBSClose();
		}
	});

	/* document event to detect clicks outside element, will close context menu */
	const documentClick = (event: MouseEvent) => {
		if (!event) return;
		let t = event.target as Element;
		if (!$device.desktop) {
			if (t.closest('.cupertino-pane-wrapper') || t.classList.contains('cupertino-pane-wrapper')) {
				if (!keepOpen && (t.classList.contains('gs_cm_item') || t.closest('.gs_cm_item') || t.closest('.bbHM_item') || t.classList.contains('bbHM_item'))) {
					setTimeout(() => {
						handleClose();
					}, 50);
				} else {
					return;
				}
			}
		} else {
			if ((t && ref && ref != t && !t.closest('.bbContext') && ref.classList.contains('active')) || (t.classList.contains('gs_cm_item') && !keepOpen) || (t.closest('.gs_cm_item') && !keepOpen)) {
				setTimeout(() => {
					handleClose();
				}, 50);
			}
			if (ref && ref.classList.contains('active') && t.classList.contains('bbContext') && !t.classList.contains('active')) {
				setTimeout(() => {
					handleClose();
				}, 50);
			}

			if (activate && keepOpen && (t.classList.contains('gs_cm_item') || t.closest('.gs_cm_item'))) {
				if (t.classList.contains('gs_cm_item')) {
					if (t.classList.contains('active')) {
						t.classList.remove('active');
					} else {
						if (single) {
							ref?.querySelectorAll('.gs_cm_item').forEach((el: Element) => {
								el.classList.remove('active');
							});
						}
						t.classList.add('active');
					}
				} else if (t.closest('.gs_cm_item')) {
					if (t.closest('.gs_cm_item')?.classList.contains('active')) {
						t.closest('.gs_cm_item')?.classList.remove('active');
					} else {
						if (single) {
							ref?.querySelectorAll('.gs_cm_item').forEach((el: Element) => {
								el.classList.remove('active');
							});
						}
						t.closest('.gs_cm_item')?.classList.add('active');
					}
				}
			}
		}
	};

	const setMenuTopPosition = (context: HTMLElement, position: number) => {
		position -= 5; // adding 5px for showing shadow
		context.style.top = position + 'px';
	};

	const handleOpen = (target: EventTarget | null) => {
		open = ref?.contains(target as Node) ? !open : false;
		if (!open) return;
		document.addEventListener('click', documentClick, true);
		if (body) {
			body.classList.add('sheetOpen');
		}

		if ($device.desktop) {
			setTimeout(() => {
				let context: HTMLElement | null = (target as Element).querySelector('.gs_cmw');
				let contextPosition = context?.getBoundingClientRect();

				if (contextPosition && context?.offsetHeight && window.innerHeight < contextPosition.top + context.offsetHeight) {
					// let topPosition = (window.innerHeight + window.scrollY) - (contextPosition.top + context.offsetHeight);
					let topPosition = window.innerHeight - (contextPosition.top + context.offsetHeight);
					setMenuTopPosition(context, topPosition);
				}
			}, 50);
		} else {
			handleBSOpen();
		}
	};

	const handleClose = () => {
		document.removeEventListener('click', documentClick, true);
		if (body) {
			body.classList.remove('sheetOpen');
		}
		open = false;
		if (!$device.desktop) {
			handleBSClose();
		}
	};

	let _BSCreate: BSCreate | undefined = undefined;
	const handleBSOpen = async () => {
		if (!$device.desktop && !$$slots.default) {
			_BSCreate = new BSCreate();
			_BSCreate.open = true;
			// _BSCreate.title = 'title';
			_BSCreate.items = items;
			// _BSCreate.itemsConstructor = itemsConstructor;
			_BSCreate.onSelect = (selectedValue: string | number, item: iContextItem) => handleBSItemSelect(selectedValue, item);
			_BSCreate.onClose = () => handleClose;
			_BSCreate.create();
		}
	};

	const handleBSClose = async () => {
		if (!_BSCreate) return;
		await _BSCreate.destroy();
		_BSCreate = undefined;
	};

	const handleBSItemSelect = (selectedValue: string | number, item: iContextItem) => {
		open = false;
		handleBSClose();
		selectedValue = selectedValue;
		if (item && typeof item.onClick == 'function') {
			item.onClick();
		}
	};

	const handleClick = (event: UI.mouseEventH) => {
		handleOpen(event.target);
	};

	onBSClose(() => {
		handleClose();
	});
</script>

<!-- in:fade={{ duration: 300 }} -->
{#if isMounted}
	<div
		bind:this={ref}
		class="bbContext {className != '' ? ' ' + className : ''} {kind ? 'kind-' + kind : ''} {size}"
		class:active={open}
		class:hasTitle={title || className.includes('hasTitle')}
		on:click|self|stopPropagation|preventDefault={handleClick}
		{...$$restProps}
	>
		<SvgIcon icon={open && replaceCloseIcon ? 'close' : icon} size={open && replaceCloseIcon ? 'xxxxxs' : iconSize} className="ns ni" />
		{#if open && $device.desktop}
			<div class="gs_cmw d-flex flex-column animated animated-fast ai-s {contextClass}">
				{#if title}
					<div class="gs_cm_title">
						{title}
					</div>
				{/if}
				<slot />
				{#if items.length > 0}
					{#each items as item}
						{#if item}
							{#if Object.keys(item).length == 0}
								<hr />
							{:else}
								<span class="gs_cm_item px-3 py-2 lh-sm {item.class}" on:click={item.onClick || undefined} on:keyup>
									<!-- yangqs -->
									{#if item.icon} <SvgIcon icon={item.icon} size="xs" /> {/if}
									{item.text}
								</span>
							{/if}
						{/if}
					{/each}
				{/if}
			</div>
		{/if}
	</div>

	{#if open && !$device.desktop && $$slots.default}
		<BottomSheet bind:open parentElement="body">
			<slot />
			{#if items.length > 0}
				{#each items as item}
					{#if item}
						{#if Object.keys(item).length == 0}
							<hr />
						{:else}
							<span class="gs_cm_item px-3 py-3 lh-sm {item.class}" on:click={item.onClick || undefined} on:keyup>
								<!-- yangqs -->
								{#if item.icon} <SvgIcon icon={item.icon} size="xs" /> {/if}
								{item.text}
							</span>
						{/if}
					{/if}
				{/each}
			{/if}
		</BottomSheet>
	{/if}
{/if}

<style>
	.bbContext {
		display: flex;
		align-items: center;
		justify-content: center;
		min-width: var(--control-size-md);
	}
	.bbContext {
		position: relative;
		width: var(--control-size-md);
		height: var(--control-size-md);
		border-radius: 50%;
		cursor: pointer;
		background: var(--menu-button-bg);
		z-index: 2;
	}
	.bbContext.transparent {
		background: transparent;
	}

	.bbContext.active {
		background-color: var(--menu-button-bg-hover);
		z-index: 3;
	}
	.gs_cmw,
	.gs_sub_cmw {
		display: none;
		position: absolute;
		z-index: 4;
		padding: 14px 0;
		right: 100%;
		top: 0;
		width: 300px;
		border-radius: 5px;
		box-shadow: 0 5px 36px rgba(7, 17, 51, 0.18);
		background: var(--input-bg);
		overflow: visible !important;
	}

	.bbContext.hasTitle .gs_cmw {
		padding-top: 0;
	}
	.bbContext.active .gs_cmw {
		display: block;
	}

	.gs_cm_item.active {
		font-weight: 600;
	}
	.gs_cm_item.disabled {
		opacity: 0.3;
		pointer-events: none;
		touch-action: none;
	}
	.gs_cm_item.focus {
		outline-offset: -2px;
	}
	:global(.gs_cm_item > a) {
		text-decoration: none !important;
	}
	:global(.gs_cm_item > svg, .gs_cm_item > a > svg) {
		max-height: 20px;
		margin-right: 4px;
	}
	:global(.gs_cm_item > svg) {
		width: 17px;
		height: 17px;
		position: relative;
		top: -1px;
	}

	.gs_cm_ni {
		display: block;
		width: 100%;
		padding: 8px 15px;
		font-size: 14px;
		line-height: 14px;
		cursor: default;
	}
	:global(.gs_cm_title) {
		display: block;
		width: 100%;
		padding: 15px 15px;
		margin-bottom: 10px;
		font-size: 14px;
		line-height: 14px;
		font-weight: 600;
		text-decoration: none !important;
		background: var(--bg-default);
		border-top-left-radius: 5px;
		border-top-right-radius: 5px;
		cursor: text;
	}
	.gs_cm_subtitle {
		display: block;
		width: 100%;
		padding: 15px 15px 6px;
		font-size: 11px;
		line-height: 14px;
		font-weight: 600;
		color: var(--text-muted);
		text-decoration: none !important;
		cursor: text;
	}
	.bbContext .gs_cmw hr {
		margin: 6px 0;
	}

	.bbContext.small {
		width: 30px;
		height: 20px;
		border-radius: 5px;
	}

	.bbContext.small .gs_cmw,
	.bbContext.small .gs_sub_cmw {
		width: auto;
		min-width: 130px;
		right: 30px;
	}

	:global(.gs_cm_item, .gs_cm_item > a, .gs_cm_ni, .gs_cm_title) {
		color: var(--text-color) !important;
	}
	.gs_cm_item.active {
		color: var(--bba-primary) !important;
	}
	.gs_cm_item.text-danger {
		color: var(--color-danger) !important;
	}

	:global(.bbContext.btn-primary) {
		background: var(--bg-primary) !important;
	}
	:global(.bbContext.btn-primary *) {
		color: var(--text-color) !important;
	}
	:global(.bbContext.btn-primary > svg) {
		color: var(--bg-primary-text) !important;
		fill: var(--bg-primary-text) !important;
	}

	/* :global(.bbContext.btn-primary.active, .bbContext.btn-primary.selected) {
		background: var(--bg-primary-hover) !important;
	} */
	:global(.bbContext.btn-primary.active > svg, .bbContext.btn-primary.selected > svg) {
		color: var(--bg-primary-hover-text) !important;
		fill: var(--bg-primary-hover-text) !important;
	}

	:global(.bbContext.kind-white) {
		background-color: var(--bg-white) !important;
	}

	:global(.bbContext.kind-default) {
		background-color: var(--bg-default) !important;
	}

	/* desktop only */
	@media only screen and (min-width: 991px) {
		:global(.bbContext.btn-primary:hover) {
			background: var(--bg-primary-hover) !important;
			color: var(--bg-primary-hover-text) !important;
		}
		.bbContext.kind-white:hover {
			background-color: var(--menu-button-bg-hover);
		}

		:global(.bbContext.sm) {
			height: 30px;
			border-radius: var(--border-radius);
		}

		:global(.bbContext.xs) {
			height: 28px !important;
			border-radius: var(--border-radius);
			width: 28px !important;
			min-width: 28px !important;
		}
		.bbContext:hover {
			background-color: var(--menu-button-bg-hover);
		}
		.gs_cm_item:hover,
		.gs_cm_item.hover {
			font-weight: 600;
			letter-spacing: -0.2px;
		}
		.gs_cm_item.active:hover {
			letter-spacing: 0px;
		}
	}

	/* mobile only */
	@media only screen and (max-width: 767px) {
		/* .gs_cmw,
		.bbContext[data-dropdown] .gs_cmw {
			position: fixed !important;
			min-height: 35vh !important;
			max-height: 75vh !important;
			top: auto !important;
			left: 0 !important;
			right: auto !important;
			bottom: 0 !important;
			width: 100vw !important;
			max-width: 85vh !important;
			max-height: auto !important;
			-webkit-overflow-scrolling: touch !important;
			border-bottom-left-radius: 0 !important;
			border-bottom-right-radius: 0 !important;
			overflow: auto !important;
			overflow-x: hidden !important;
		}
		.gs_cmw {
			overflow: visible !important;
			overflow-y: auto !important;
		}
		.gs_cmw,
		.gs_cm_title {
			max-width: 100% !important;
			border-top-left-radius: 20px !important;
			border-top-right-radius: 20px !important;
		}

		.gs_cmw:before {
			display: none;
		}

		.gs_cm_item {
			padding: 15px;
		}
		.gs_cm_ni {
			padding: 15px;
		}
		.gs_cm_title_cmnd {
			position: absolute;
			right: 15px;
		} */
	}
</style>
