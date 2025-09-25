<!--
    BBA Bottom Sheet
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
	import { createEventDispatcher, onDestroy, tick } from 'svelte';
	import { CupertinoPane } from 'cupertino-pane';
	import { BackdropModule, FitHeightModule, ZStackModule } from 'cupertino-pane/dist/modules';
	import { onMount } from 'svelte';
	import { destroyBrowserHistorySwipeGestures, preventBrowserHistorySwipeGestures } from '$lib/services/utilities/mobileUX';
	import { device } from '$lib/services/utilities/general';
	import Portal from 'svelte-portal';
	import { updateStatusBarColor } from '$lib/services/misc/statusBarColor';
	// import { initViewportHeight } from '$services/misc/window-stores/viewport-height';

	let randomN = Math.floor(Math.random() * 10000);

	export let isHandler = true;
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
	export let search: boolean = false;

	let itemTextKey = 'text',
		itemValueKey = 'value';
	let prevSelectedValue = undefined;
	let destroyed = false;
	let requestVersion = 1;

	let originalBodyBackground: string = '';

	$: swipping = false;

	const dispatch = createEventDispatcher();

	onMount(() => {
		resetAppShellTransform();
	});

	onDestroy(async () => {
		resetAppShellTransform();
		restoreBodyBackground();
		destroyPane(true);
		dispatch('close');
	});

	export let fullHeight: boolean = false;

	let resetTmr: NodeJS.Timeout | null = null;
	const resetAppShellTransform = () => {
		if (!$device.pwa_standalone) return;
		if (resetTmr) clearTimeout(resetTmr);
		resetTmr = setTimeout(() => {
			console.log('resetAppShellTransform');
			try {
				const appShell = document.getElementById('bbAppShell');
				if (appShell) {
					appShell.style.transform = '';
					appShell.style.borderRadius = '';
					appShell.style.filter = '';
					appShell.style.overflow = '';
					appShell.style.transition = '';
					appShell.style.removeProperty('--push-multiplicator');
					// document.getElementById('recSearchA')?.focus();
				}

				// console log clicked element on click document
				// document.addEventListener('click', (event) => {
				// 	const clickedElement = event.target;
				// 	console.log('clickedElement', clickedElement);
				// });
			} catch (err) {
				console.error('Error resetting app shell transform:', err);
			}
		}, 300);
	};

	// Function to set body background to black
	const setBodyBackgroundBlack = () => {
		if (!$device.pwa_standalone) return;
		try {
			// Store original background if not already stored
			if (!originalBodyBackground) {
				originalBodyBackground = document.body.style.background || '';
			}
			// Set background to black
			document.body.style.background = 'black';
		} catch (err) {
			console.error('Error setting body background:', err);
		}
	};

	// Function to restore original body background
	const restoreBodyBackground = () => {
		if (!$device.pwa_standalone) return;
		try {
			document.body.style.background = originalBodyBackground;
		} catch (err) {
			console.error('Error restoring body background:', err);
		}
	};

	// Speed up the animation for backdrop taps (faster closing)
	let backdropTapTriggered = false;
	const FAST_ANIMATION_DURATION = 150;

	const showPane = async () => {
		requestVersion += 1;
		presentedPaneID = `#${idBS}`;
		destroyed = false;
		isInitializing = true;

		document.documentElement.classList.add('sheetOpen');
		const appShellExists = !!document.getElementById('bbAppShell') && $device.pwa_standalone;

		// Calculate max height as 96vh
		const maxPaneHeight = Math.min(window.innerHeight * 0.93, window.innerHeight - 35);

		if (!isHandler) {
			await tick();
		}

		await handleItemsConstructor();
		if (!parentElement) parentElement = `#${id}`;

		// Set body background to black immediately
		setBodyBackgroundBlack();
		updateStatusBarColor();

		document.body.classList.add('bbBottomSheet-active');

		document.documentElement.addEventListener('touchstart', preventTouchEvents, { passive: false });
		document.documentElement.addEventListener('touchmove', preventTouchEvents, { passive: false });
		// Create pane with optimized settings
		pane = new CupertinoPane(presentedPaneID, {
			parentElement: !isHandler ? parentElement : undefined,
			backdrop: $device.pwa_standalone,
			cssClass: `${id}`,
			buttonDestroy: true,
			bottomClose: true,
			modules: [BackdropModule, FitHeightModule, ...(appShellExists ? [ZStackModule] : [])],
			fitHeight: !fullHeight,
			ionContentScroll: true,
			initialBreak: fullHeight ? 'top' : undefined,
			breaks: fullHeight
				? {
						top: { enabled: true, height: maxPaneHeight },
						middle: { enabled: false, height: Math.min(400, maxPaneHeight * 0.8) },
						bottom: { enabled: false, height: 100 }
					}
				: {},
			maxFitHeight: maxPaneHeight, // Limit auto-calculated height
			fastSwipeClose: true,
			touchAngle: 45,
			// animationType: 'ease',
			animationDuration: 200,
			upperThanTop: false, // Prevent pane from going beyond top safe area
			// 3D Push effect - push back bbAppShell element
			...(appShellExists
				? {
						zStack: {
							pushElements: ['#bbAppShell'],
							cardYOffset: 0,
							cardZScale: 0.935, // Scale factor for pushed element
							minPushHeight: 700, // Start pushing effect after pane is 100px high
							cardBorderRadius: 15, // Apply border radius to pushed elements
							cardContrast: 0.9, // Adjust contras5 of pushed elements
							stackZAngle: 160 // Adjust angle of the push effect
						}
					}
				: {})
		});

		backdropTapTriggered = false;

		pane.on('onBackdropTap', () => {
			console.log('Backdrop tapped, closing pane');
			backdropTapTriggered = true;
			resetAppShellTransform();
			restoreBodyBackground();
			//document.documentElement preventdefault on touchstart, touchmove
			// Use the regular destroyPane but with faster animation
			destroyPane(false, true);

			dispatch('close');

			document.documentElement.removeEventListener('touchstart', preventTouchEvents);
			document.documentElement.removeEventListener('touchmove', preventTouchEvents);
			document.documentElement.classList.remove('sheetOpen');
		});

		pane.on('onDidDismiss', () => {
			resetAppShellTransform();
			restoreBodyBackground();
			destroyPane();
			dispatch('close');

			document.documentElement.removeEventListener('touchstart', preventTouchEvents);
			document.documentElement.removeEventListener('touchmove', preventTouchEvents);
			document.documentElement.classList.remove('sheetOpen');
		});

		pane.on('onWillDismiss', () => {
			resetAppShellTransform();
		});

		pane.on('onDragStart', () => {
			document.documentElement.classList.add('bs_swipping');
		});

		pane.on('onDragEnd', () => {
			document.documentElement.classList.remove('bs_swipping');
		});

		preventBrowserHistorySwipeGestures();

		try {
			if (pane) {
				// Perform key calculations as in original code
				pane.getPaneHeight();
				pane.updateScreenHeights();

				if (!fullHeight) {
					await pane.calcFitHeight(true);
				}

				await pane.present({ animate: true });
				isInitializing = false;
				presentedArray.push(presentedPaneID);
				dispatch('open');
			}
		} catch (err) {
			console.error('Error presenting pane:', err);
			isInitializing = false;
		}
	};

	$: if (open && !presentedArray.includes(presentedPaneID)) {
		showPane();
	} else if (!open) {
		document.documentElement.removeEventListener('touchstart', preventTouchEvents);
		document.documentElement.removeEventListener('touchmove', preventTouchEvents);
		document.documentElement.classList.remove('sheetOpen');
		dispatch('close');
		destroyBrowserHistorySwipeGestures();
		if (presentedArray.includes(presentedPaneID)) {
			destroyPane();
		}
	}

	let destroyTimeout: any;
	const destroyPane = async (immediate = false, fastAnimation = false) => {
		clearTimeout(destroyTimeout);

		const destroyAction = async () => {
			if (destroyed) return;
			destroyed = true;
			console.log('destroyPane');

			// const bbAppShellMain = document.getElementById('bbAppShellMain');
			// if (bbAppShellMain) {
			// 	bbAppShellMain.style.height = '100px';
			// 	setTimeout(() => {
			// 		bbAppShellMain.style.height = '';
			// 	}, 100);
			// }
			// Reset transforms first
			resetAppShellTransform();
			// Restore body background
			restoreBodyBackground();
			document.body.classList.remove('bbBottomSheet-active');

			if (pane) {
				try {
					// Use fast animation for backdrop taps, no animation for immediate
					const animationDuration = immediate ? 0 : fastAnimation ? FAST_ANIMATION_DURATION : 300;

					await pane.destroy({
						animate: !immediate,
						destroyButton: true,
						transition: { duration: animationDuration }
					});
				} catch (err) {
					console.error('Error destroying pane:', err);
				}

				if (!isHandler) {
					setTimeout(
						() => {
							let paneEl = document.querySelector(presentedPaneID);
							if (paneEl) {
								const parentEl = paneEl.closest('.bbBottomSheet');
								if (parentEl) parentEl.remove();
								else paneEl.remove();
							}

							const backdropEl = document.querySelector('.backdrop');
							if (backdropEl) backdropEl.remove();

							pane = undefined;
						},
						immediate ? 0 : fastAnimation ? FAST_ANIMATION_DURATION + 50 : 150
					);
				}
			}

			open = false;
			presentedArray = presentedArray.filter(function (item) {
				return item !== presentedPaneID;
			});
		};

		if (immediate) {
			await destroyAction();
		} else {
			destroyTimeout = setTimeout(destroyAction, backdropTapTriggered ? 0 : 50);
		}
	};

	const handleItemSelect = (item: any) => {
		let selValue = item[itemValueKey];
		prevSelectedValue = selectedValue;
		selectedValue = selValue;
		selectedItem = item;
		if (selectedValue && prevSelectedValue !== selectedValue) {
			dispatch('select', { detail: { item, selectedValue } });
		}

		if (item.onClick) {
			item.onClick();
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

	let touchStartY = 0;
	const getScrollableAncestor = (el: HTMLElement | null): HTMLElement | null => {
		let node: HTMLElement | null = el;
		while (node && node !== document.body) {
			const style = window.getComputedStyle(node);
			const canScrollY = /(auto|scroll)/.test(style.overflowY);
			if (canScrollY && node.scrollHeight > node.clientHeight) return node;
			node = node.parentElement as HTMLElement | null;
		}
		return null;
	};

	const preventTouchEvents = (ev: TouchEvent) => {
		if ($device.pwa_standalone) return;
		const t = ev.target as HTMLElement;
		const paneEl = t.closest('.cupertino-pane') as HTMLElement | null;

		if (ev.type === 'touchstart') {
			touchStartY = ev.touches[0]?.clientY ?? 0;
			return;
		}

		if (ev.type === 'touchmove') {
			// If gesture starts outside the pane, always block body scroll
			if (!paneEl) {
				ev.preventDefault();
				ev.stopPropagation();
				return;
			}

			const currentY = ev.touches[0]?.clientY ?? 0;
			const deltaY = currentY - touchStartY;
			const scrollEl = getScrollableAncestor(t) || paneEl;

			const atTop = Math.round(scrollEl.scrollTop) <= 0;
			const atBottom = scrollEl.scrollTop + scrollEl.clientHeight >= scrollEl.scrollHeight - 1;
			const pullingDown = deltaY > 0;
			const pushingUp = deltaY < 0;

			// Prevent scroll chaining to body when pane content cannot scroll further
			if ((atTop && pullingDown) || (atBottom && pushingUp)) {
				ev.preventDefault();
				ev.stopPropagation();
			}
		}
	};
</script>

{#if $device.pwa_standalone || (!$device.pwa_standalone && open)}
	<Portal target={document.body}>
		<div {id} class="bbBottomSheet {className ? className : ''}">
			{#key requestVersion}
				<div id={idBS} class="cupertino-pane {componentClass ? componentClass : ''}" class:search>
					<ion-content scroll-y="true">
						<ion-drawer style="padding: 0 20px;">
							{#if title}
								<h2>{title}</h2>
							{/if}
							<div class="content" hide-on-bottom>
								<slot />
								{#if items.length}
									<div class="bbHM_items d-flex flex-column">
										{#each items as item}
											{#if item && item[itemTextKey]}
												<span
													class="bbHM_item d-flex flex-column ai-s jc-c px-2"
													on:click={() => handleItemSelect(item)}
													on:keyup={(e) => e.key === 'Enter' && handleItemSelect(item)}
													role="button"
													tabindex="0"
												>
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
			{/key}
		</div>
	</Portal>
{/if}

<style>
	.bbBottomSheet {
		z-index: 10;
		width: 100%;
		max-width: 100%;
		z-index: 11;
		overflow: hidden !important;
		overscroll-behavior-y: none !important;
		touch-action: none !important;
	}

	:global(html.non_pwa .bbBottomSheet) {
		position: fixed;
		top: 0;
		height: 100vh; /* fallback */
		height: 100dvh; /* modern browsers */
		height: calc(var(--app-height) * 100); /* js fallback */
		min-height: -webkit-fill-available;
		pointer-events: auto;
	}
	:global(html.non_pwa .bbBottomSheet .cupertino-pane-wrapper) {
		bottom: 0;
	}

	.cupertino-pane {
		margin: 5px;
		padding: 10px;
		padding-bottom: 100px;
		border-radius: 15px;
		will-change: transform;
		transform: translateZ(0);
		-webkit-transform: translateZ(0);
		width: calc(100% - 10px);
		max-width: 600px;
		margin-left: auto;
		margin-right: auto;
		max-height: 96vh; /* Limit maximum height in CSS as well */
		overscroll-behavior-y: none !important;
		touch-action: none !important;
		user-select: none !important;
		overflow: hidden !important;
	}
	:global(.rendered .cupertino-pane) {
		touch-action: auto !important;
		overflow: auto !important;
	}

	.cupertino-pane.search {
		min-height: 96vh !important;
	}

	:global(.cupertino-pane-wrapper) {
		will-change: transform;
		transform: translateZ(0);
		width: 100% !important;
		max-width: 100% !important;
		left: 0 !important;
		z-index: 11;
		overflow: visible !important;
		touch-action: none !important;
	}
	:global(.cupertino-pane-wrapper .pane) {
		background: var(--bg-frame);
		color: var(--text-default);
		will-change: transform;
		transform: translateZ(0);
		-webkit-transform: translateZ(0);
		width: 100% !important;
		max-width: 100% !important;
		overscroll-behavior-y: none !important;
	}
	:global(.cupertino-pane-wrapper .destroy-button) {
		top: 10px !important;
		right: 10px !important;
		background: var(--bg-default);
	}
	.bbHM_item {
		height: 3rem;
	}

	/* Replace the problematic global selector with one that only applies when bottom sheet is open */
	:global(.bbBottomSheet-active #bbAppShell) {
		transition:
			transform 0.3s ease,
			border-radius 0.3s ease;
		transform-origin: center bottom;
		will-change: transform, border-radius;
	}

	:global(.cupertino-pane-wrapper .backdrop) {
		width: 100vw;
		height: 100dvh;
		position: fixed;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		z-index: 10;
	}
</style>
