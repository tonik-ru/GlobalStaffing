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
	import { createEventDispatcher } from 'svelte';

	const dispatch = createEventDispatcher();

	class ItemsConstructor {
		text: string = '';
		value: string | number = '';
		onClick?: VoidFunction | Promise<void> | undefined = undefined;
	}

	/* Element options */
	export let viewport: Window | HTMLElement = window;
	export let items: (iContextItem | null | undefined)[] = [];
	export let itemsIconSize: number | undefined = undefined;
	export let keepOpen = false; // if true it will keep context menu open when item is clicked
	export let activate = false; // will toggle active class on item when clicked
	export let single = false; // works with activate prop, it will only allow one item to be active at a time
	export let className: string = '';
	export let round = true;
	export let contextClass: string = '';
	export let icon = 'menu-dots';
	export let iconSize: string | number = 'xxs';
	export let kind: '' | 'default' | 'white' | 'transparent' | 'default wire' | 'primary light' | 'primary' = ''; // white
	export let size: '' | 'sm' | 'xs' | 'xxs' | number = ''; //sm
	export let sizeX: number = 0;
	export let sizeY: number = 0;
	export let title = '';
	export let subTitle = '';
	export let maxPinnedItemsWithLabel = 4;
	export let allowItemsIcon = false;
	export let portalToBody = false;
	export let blurBackdrop = true;
	/* End element options */

	export let itemsConstructor = {} as ItemsConstructor;
	export let selectedValue: string | number | undefined = '';

	export const text: string = '';
	export const onClick = undefined;
	export let replaceCloseIcon = true;

	export let ref: HTMLDivElement | null = null; /** Obtain a reference to the button HTML element */
	export let open = false;

	let body = document.body;
	let isMounted = false;
	let contextRef: HTMLDivElement | null = null;

	$: actualItems = items.filter((i) => i && i !== null && i !== undefined && Object.keys(i).length > 0);

	onMount(async () => {
		isMounted = true;
	});

	$: if (open) {
		// if portalToBody true then move bind:this={ref} to document body, only for desktop version
		if ($device.desktop && portalToBody && contextRef) {
			body?.appendChild(contextRef as HTMLDivElement);
			handleContextRefPosition();
		}
		body?.classList.add('sheetOpen');
		document.documentElement.classList.add('sheetOpen');
	} else {
		if ($device.desktop && portalToBody && contextRef) {
			body?.removeChild(contextRef as HTMLDivElement);
			handleContextRefPosition();
		}
		body?.classList.remove('sheetOpen');
		document.documentElement.classList.remove('sheetOpen');
	}

	onDestroy(async () => {
		open = false;
		if (body) {
			body?.classList.remove('sheetOpen');
			document.documentElement.classList.remove('sheetOpen');
		}
		if (!$device.desktop) {
			await handleBSClose();
		}
		if (body && contextRef) {
			body?.removeChild(contextRef as HTMLDivElement);
		}
	});

	const select = (item: iContextItem) => {
		if (item?.value !== undefined) {
			selectedValue = item.value;
			dispatch('select', selectedValue);
		}
		if (item?.onClick) {
			item.onClick();
		}
	};

	/* document event to detect clicks outside element, will close context menu */
	const documentClick = (event: MouseEvent) => {
		if (!event) return;
		let t = event.target as Element;
		if (!$device.desktop) {
			if (t.closest('.cupertino-pane-wrapper') || t.classList.contains('cupertino-pane-wrapper')) {
				if (!keepOpen && (t.classList.contains('gs_cm_item') || t.closest('.gs_cm_item') || t.closest('.gs_cm_pin') || t.classList.contains('gs_cm_pin') || t.classList.contains('bbHM_item'))) {
					setTimeout(() => {
						handleClose();
					}, 50);
				} else {
					return;
				}
			}
		} else {
			if (
				(t && ref && ref != t && !t.closest('.bbContext') && ref.classList.contains('active')) ||
				((t.classList.contains('gs_cm_item') || t.closest('.gs_cm_pin')) && !keepOpen) ||
				(t.closest('.gs_cm_item') && !keepOpen)
			) {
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

	const handleContextRefPosition = () => {
		let left = ref?.getBoundingClientRect().left ?? 0;
		// if context goes over the screen, move it to the right
		if (left + (contextRef?.getBoundingClientRect().width ?? 0) > window.innerWidth) {
			left = window.innerWidth - (contextRef?.getBoundingClientRect().width ?? 0);
		}
		if (contextRef) {
			contextRef.style.position = 'fixed';
			contextRef.style.left = left + 'px';
			contextRef.style.top = ref?.getBoundingClientRect().top + 'px';
		}
	};

	// const setMenuTopPosition = (context: HTMLElement, position: number) => {
	// 	position -= 5; // adding 5px for showing shadow
	// 	context.style.top = position + 'px';
	// };

	// const setMenuRightPosition = (context: HTMLElement, position: number) => {
	// 	context.style.right = position + 'px';
	// };
	// const setMenuLeftPosition = (context: HTMLElement, position: number) => {
	// 	context.style.left = position + 'px';
	// };

	const getRelativePosition = (element: HTMLElement, parent: HTMLElement | Window): { left: number; top: number; bottom: number; right: number } => {
		const elementRect = element.getBoundingClientRect();

		if (parent instanceof Window) {
			return {
				left: window.innerWidth - elementRect.left,
				top: window.innerHeight - elementRect.top,
				bottom: window.innerHeight - elementRect.bottom,
				right: window.innerWidth - elementRect.right
			};
		}
		const parentRect = parent.getBoundingClientRect();

		return {
			left: elementRect.left - parentRect.left,
			top: elementRect.top - parentRect.top,
			bottom: parentRect.bottom - elementRect.bottom,
			right: parentRect.right - elementRect.right
		};
	};

	const handleOpen = (target: EventTarget | null) => {
		open = ref?.contains(target as Node) ? !open : false;
		if (!open) {
			// if (body) {
			// 	body.classList.add('sheetOpen');
			// }

			return;
		}
		document.addEventListener('click', documentClick, true);

		if ($device.desktop) {
			setTimeout(() => {
				let context: HTMLElement | null = (target as Element).querySelector('.gs_cmw');
				if (!context) return;
				let contextPosition = context?.getBoundingClientRect();

				let parent: Window | HTMLElement = viewport;
				const parentElement =
					document.getElementById('bbGridMin') || document.getElementById('gridVirtual') || (Array.from(document.querySelectorAll('[id^="dg-"]')).find((el) => el) as HTMLElement) || viewport;
				if (parentElement) parent = parentElement as HTMLElement;
				const { left, top, bottom, right } = getRelativePosition(context, parent);

				if (bottom < 0) {
					context.style.top = Number(context.style.top) + bottom + 'px';
				}
				if (left < 0) {
					context.style.right = 'auto';
					context.style.left = (ref?.offsetWidth ?? 0) + 'px';
				}

				// const parentHeight: number = Number(parentElement ? parent.offsetHeight : (parent as Window).innerHeight);
				// const parentWidth: number = Number(parentElement ? parent.offsetWidth : (parent as Window).innerWidth);
				// const parentPositionLeft: number = Number(parentElement ? parent.offsetLeft : 0);
				// const parentPositionTop: number = Number(parentElement ? parent.offsetTop : 0);
				// if (contextPosition && context.offsetHeight && parentHeight < contextPosition.top + context.offsetHeight) {
				// 	let topPosition = parentHeight - (contextPosition.top + context.offsetHeight);
				// 	setMenuTopPosition(context, topPosition);
				// }
				// debugger;
				// console.log('%csrclibcomponentselementsContext.svelte:158 context.offsetLeft', 'color: #007acc;', context.offsetLeft);
				// if (contextPosition && context.offsetLeft < 0) {
				// 	// let rightPosition = parentWidth - (contextPosition.left + context.offsetWidth);
				// 	setMenuLeftPosition(context, ref?.offsetWidth ?? 0);
				// }
			}, 2);
		} else {
			handleBSOpen();
		}
	};

	const handleClose = () => {
		document.removeEventListener('click', documentClick, true);
		open = false;
		if (body) {
			body.classList.remove('sheetOpen');
			document.documentElement.classList.remove('sheetOpen');
		}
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
		if (body) {
			body.classList.remove('sheetOpen');
			document.documentElement.classList.remove('sheetOpen');
		}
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
		class="bbContext b-r {className != '' ? ' ' + className : ''} {kind ? 'kind-' + kind : ''} {size} {$$slots.customButton ? 'customButton' : ''}"
		class:active={open}
		class:round
		class:hasTitle={title || className.includes('hasTitle')}
		on:click|self|stopPropagation|preventDefault={handleClick}
		on:keyup={(e) => e.key === 'Enter' && handleClick(e)}
		role="button"
		tabindex="0"
		style="{sizeX ? `width: ${sizeX}px;height: ${sizeY ?? sizeX}px;min-width: ${sizeX}px;min-height: ${sizeY ?? sizeX}px;` : ''} "
		{...$$restProps}
	>
		{#if $$slots.customButton}
			<slot name="customButton" />
		{:else}
			<SvgIcon
				icon={open && replaceCloseIcon ? 'close' : icon}
				size={open && replaceCloseIcon ? (typeof iconSize === 'number' ? iconSize - 5 : 10) : typeof iconSize === 'number' ? iconSize : 18}
				className="ns ni"
			/>
		{/if}

		{#if open && $device.desktop}
			<div bind:this={contextRef} class="gs_cmw animated animated-fast flex flex-col items-start {contextClass}" class:bg-blur={blurBackdrop} class:bg-frame={!blurBackdrop}>
				{#if title}
					<div class="gs_cm_title fs95 lh-1 flex w-full! items-center justify-between text-left">
						<span>
							{title}
						</span>
						{#if subTitle}
							<span class="fs85">
								{subTitle}
							</span>
						{/if}
					</div>
				{/if}
				<slot />
				<!-- {JSON.stringify(actualItems)} -->
				{#if items.length}
					{#if actualItems.length > 6 && actualItems.find((i) => i && i.pin)}
						<div class="gs_cm_pinned_wrap bb-1 b-light btlr btrr flex w-full! gap-1 p-2 {$device.darkMode ? 'bg-frame' : 'bg-whitesmoke'} ">
							{#each actualItems.filter((i) => i && i.pin) as item}
								<div
									class="gs_cm_pin {$device.darkMode ? 'bg-white' : 'bg-frame'} h-default-hover b-r ss b-1 flex flex-1 items-center justify-center gap-1 p-2"
									data-tip={item?.text}
									on:click={() => item && select(item)}
									on:keyup={(e) => e.key === 'Enter' && item && select(item)}
									role="button"
									tabindex="0"
								>
									<SvgIcon icon={item?.icon ?? 'external-link'} className="text-default" size={14} />
									{#if actualItems.filter((i) => i && i.pin).length <= maxPinnedItemsWithLabel}
										<span class="text-default fs80 t-5 truncate">{item?.text}</span>
									{/if}
								</div>
							{/each}
						</div>
					{/if}

					<div class="gs_cm_unpinned_wrap flex w-full! flex-col p-1">
						{#each items as item}
							{#if item && (!item.pin || actualItems.length < 6)}
								{#if Object.keys(item).length == 0}
									<hr />
								{:else}
									<span
										class="gs_cm_item lh-md flex px-3 py-2 {item.class} {item.disabled ? 'disabled' : ''}"
										on:click={() => select(item)}
										on:keyup={(e) => e.key === 'Enter' && select(item)}
										role="button"
										tabindex="0"
									>
										{item.text}
										{#if allowItemsIcon && item.icon}
											<SvgIcon icon={item.icon} size={itemsIconSize ?? 14} className="ms-auto ps-1" />
										{/if}
									</span>
								{/if}
							{/if}
						{/each}
					</div>
				{/if}
			</div>
		{/if}
	</div>

	{#if open && !$device.desktop && $$slots.default}
		<BottomSheet bind:open parentElement="body" on:close={handleClose}>
			<slot />
			{#if items.length > 0}
				{#each items as item}
					{#if item}
						{#if Object.keys(item).length == 0}
							<hr />
						{:else}
							<span
								class="gs_cm_item lh-sm px-3 py-3 {item.class} {item.disabled ? 'disabled' : ''}"
								on:click={() => select(item)}
								on:keyup={(e) => e.key === 'Enter' && select(item)}
								role="button"
								tabindex="0"
							>
								<!-- yangqs -->
								{#if item.icon}
									<SvgIcon icon={item.icon} size={itemsIconSize ?? 'xs'} />
								{/if}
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
		cursor: pointer;
		background: var(--menu-button-bg);
		z-index: 2;
	}
	.bbContext.customButton {
		width: auto !important;
		padding-left: 7px;
		padding-right: 7px;
	}
	:global(.bbContext.customButton div[slot='customButton']) {
		white-space: nowrap;
	}
	:global(.bbContext.customButton div[slot='customButton'], .bbContext.customButton div[slot='customButton'] *) {
		user-select: none;
		pointer-events: none;
	}
	.bbContext.round {
		aspect-ratio: 1/1;
		border-radius: 50%;
	}
	.bbContext.transparent {
		background: transparent;
	}

	.bbContext.active {
		background-color: var(--menu-button-bg-hover);
		z-index: 4;
	}
	.gs_cmw,
	.gs_sub_cmw {
		display: none;
		position: absolute;
		z-index: 4;
		padding: 0;
		right: 100%;
		top: 0;
		width: 300px;
		border-radius: var(--border-radius);
		box-shadow: 0 5px 36px rgba(7, 17, 51, 0.28);
		background: var(--input-bg);
		overflow: visible !important;
	}
	:global(.bg-blur .gs_cmw.bg-blur) {
		background: var(--bg-frame) !important;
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
		padding: 10px 15px;
		margin-bottom: 10px;
		font-size: 14px;
		line-height: 14px;
		font-weight: 600;
		text-decoration: none !important;
		background: var(--bg-whitesmoke);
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
		height: 1px;
		background: var(--border-color);
		border: none;
		width: 100%;
	}
	.bbContext .gs_cmw hr:first-child,
	.bbContext .gs_cmw hr:last-child {
		display: none !important;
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
	:global(.bbContext.kind-primary.light) {
		background: var(--primary-light) !important;
		border: 1px solid var(--primary-light-border) !important;
		color: var(--link-color) !important;
	}
	:global(.bbContext.kind-primary.light.active) {
		background: var(--primary-light-hover) !important;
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
	:global(.bbContext.kind-transparent) {
		background-color: transparent !important;
	}
	:global(.bbContext.kind-default.wire) {
		background: none !important;
		border: 1px solid var(--default-wire-border);
	}
	:global(.bbContext.kind-default.wire.active) {
		background: var(--bg-default-hover) !important;
	}
	:global(.bbContext.sm) {
		height: var(--control-size-sm) !important;
		width: var(--control-size-sm) !important;
		min-width: var(--control-size-sm) !important;
		border-radius: var(--border-radius);
	}

	:global(.bbContext.xs) {
		height: var(--control-size-xs) !important;
		border-radius: var(--border-radius);
		width: var(--control-size-xs) !important;
		min-width: var(--control-size-xs) !important;
	}
	:global(.bbContext.xxs) {
		height: 21px !important;
		border-radius: var(--border-radius);
		width: 23px !important;
		min-width: 20px !important;
	}

	/* desktop only */
	@media only screen and (min-width: 992px) {
		:global(.bbContext.btn-primary:hover) {
			background: var(--bg-primary-hover) !important;
			color: var(--bg-primary-hover-text) !important;
		}
		:global(.bbContext.kind-default.wire:hover) {
			background: var(--bg-default-hover) !important;
		}
		:global(.bbContext.kind-white:hover, .bbContext.kind-transparent:hover) {
			background-color: var(--menu-button-bg-hover) !important;
		}
		:global(.bbContext.kind-primary.light:hover) {
			background: var(--primary-light-hover) !important;
		}

		.bbContext:hover {
			background-color: var(--menu-button-bg-hover);
		}
		.gs_cm_item {
			font-weight: 500 !important;
			font-size: 13px !important;
			border-radius: var(--border-radius);
		}
		.gs_cm_item:hover,
		.gs_cm_item.hover {
			/* font-weight: 600; */
			background-color: var(--bg-default);
			/* letter-spacing: -0.2px; */
		}
		.gs_cm_item:active {
			background-color: var(--bg-default-hover);
		}
	}

	/* mobile only */
	@media only screen and (max-width: 992px) {
	}
</style>
