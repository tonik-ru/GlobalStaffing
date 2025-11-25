<svelte:options accessors={true} />

<!--
    BBA Modal
    Developer: Nejc 
    Example of use:
        <Modal
            bind:open={openProp}
            on:submit={()=> functionName()}
            on:open={()=>console.log("open from outside")}
            on:close={()=>console.log("close from outside")}
            title="Are you sure?"
            text="Normal Text description"
            actionText="Remove"
            postURL=""
            postData="{}"
        </Modal>
-->
<script context="module" lang="ts">
	export let modals = 0;
	export let fullscreenModals = 0;
	export let modalsArray: any = [];
	export let modalsArrayID: any = [];
	export let bodyScroller = true;
</script>

<script lang="ts">
	import { fade, scale, fly } from 'svelte/transition';
	import { expoOut, quartInOut } from 'svelte/easing';
	import _ from '$lib/services/utilities/languages';
	import { onDestroy, onMount, afterUpdate, tick } from 'svelte';
	import { viewportSize } from '$lib/services/misc/window-stores/viewport';
	import { Button, SvgIcon } from '$lib/services/elements';
	import { createEventDispatcher } from 'svelte';
	import { device, jumpTo, removeItemFromArray, runA11yKeyup, sleep } from '$lib/services/utilities/general';
	import { route } from '$lib/services/utilities/stores';
	import { deleteParams, gotoAdvanced, getAllParams } from '$lib/services/utilities/urls';
	import { page } from '$app/stores';
	import { afterNavigate } from '$app/navigation';
	import { updateStatusBarColor } from '$lib/services/misc/statusBarColor';
	import Portal from 'svelte-portal';
	import { preventBrowserHistorySwipeGestures, destroyBrowserHistorySwipeGestures } from '$lib/services/utilities/mobileUX';

	export let id = '';
	let randomN = Math.floor(Math.random() * 10000);
	if (!id) id = 'bbModal' + randomN;

	export let title: string = '',
		text: string = '',
		html: string = '', // BE CAREFUL HOW THIS IS USED, AVOID XSS
		kind: UI.ModalKind = 'crystal',
		actionKind: any = 'primary',
		look: any = 'default',
		postURL: string = '',
		postJSON: string = '',
		postData: any = undefined,
		width: number = 600,
		widget = false, // Widget option changes a style of modal with centered text and bigger action buttons // Default is a dialog style
		singleAction: boolean | undefined = undefined, // if passed is false logic will change, leave this prop default to underfined!
		disabledAction = false,
		message = false, // message type carries no further action, the only action is to close the modal box // close function will be called as submit
		hidePrimaryButton = false,
		allowFootSlot = false,
		allowTopClose = true,
		actionText: string = '',
		closeButtonText: string = 'Close',
		hideCloseButton: boolean = false,
		differentiateCloseClick: boolean = false, // click close will be handled differently from "close" event, with a separate dispatch of "clickclose" event
		validate: any = '', // ID or Class or parent to validate elements in OR true/false to detect parent automatically
		keepOpen = true,
		modalClass: string = '',
		className: string = '',
		componentClass: string = '',
		contentClass: string = '',
		titleClass: string = '',
		footClass: string = '',
		icon: string | undefined = undefined,
		iconClass = '',
		iconSize: string | number = 'lg',
		topMargin = 0,
		uniqueID = 0,
		ref: any = null /** Obtain a reference to the button HTML element */,
		open: boolean | number = false,
		forceCloseOtherModals = false,
		hideContent = false,
		hideSubTitle = false,
		centerAlign = true,
		caller: string | undefined = undefined,
		onMountURLParameter: tObject2 = undefined, // {key:value}
		onDestroyURLParameter: tObject2 = undefined, // {key:null}
		isWizard = false,
		mobileNavBar = kind == 'full' || kind == 'page' || (kind == 'crystal' && !$device.desktop) ? true : false,
		mobileSubBarTitle = '',
		mobileNavBarTitleSwap = false,
		mobileBarTitle = '',
		mobileBarClose = true,
		mobileBarBack = false,
		mobileBarActionIcon = '',
		mobileBarActionCallback: any = undefined,
		iframeConfig: ModalIframe = {} as ModalIframe;

	type ModalIframe = {
		url: string;
	};

	const dispatch = createEventDispatcher();

	export let modalBox: any = null;

	let refBox: HTMLElement,
		fullSize = false,
		rememberPositionTop: number | undefined = undefined,
		hasSlots = $$slots.default != undefined ? true : false,
		body = document.body,
		htmlTag = document.documentElement,
		mounted = false,
		closeTriggered = false,
		prevShowState = false;

	let touchStartX = 0;
	let touchStartY = 0;
	let touchMoveX = 0;
	let touchMoveY = 0;
	let touchStartTime = 0;
	let currentTranslateX = 0;
	let currentOpacity = 1;
	let isDragging = false;
	let initialTouchDirection: 'horizontal' | 'vertical' | null = null;

	// Scroll-lock state and helpers to prevent body scroll outside modal
	let scrollLockTouchStartY = 0;

	const getScrollableAncestor = (el: HTMLElement | null, stopAt: HTMLElement | null): HTMLElement | null => {
		let node: HTMLElement | null = el;
		while (node && node !== document.body) {
			if (stopAt && node === stopAt) break;
			const style = window.getComputedStyle(node);
			const canScrollY = /(auto|scroll)/.test(style.overflowY);
			if (canScrollY && node.scrollHeight > node.clientHeight) return node;
			node = node.parentElement as HTMLElement | null;
		}
		return null;
	};

	const preventOutsideScroll = (ev: TouchEvent) => {
		if ($device.pwa_standalone) return;
		const t = ev.target as HTMLElement;
		const modalRoot = t.closest('.bbModal') as HTMLElement | null;

		if (ev.type === 'touchstart') {
			scrollLockTouchStartY = ev.touches[0]?.clientY ?? 0;
			return;
		}

		if (ev.type === 'touchmove') {
			// If gesture is outside any modal, block it completely
			if (!modalRoot) {
				ev.preventDefault();
				ev.stopPropagation();
				return;
			}

			// Inside modal: allow internal scrolling but prevent scroll chaining to body
			const currentY = ev.touches[0]?.clientY ?? 0;
			const deltaY = currentY - scrollLockTouchStartY;
			const pullingDown = deltaY > 0;
			const pushingUp = deltaY < 0;

			const scrollEl = getScrollableAncestor(t, modalRoot) || modalRoot;
			const atTop = Math.round(scrollEl.scrollTop) <= 0;
			const atBottom = scrollEl.scrollTop + scrollEl.clientHeight >= scrollEl.scrollHeight - 1;

			if ((atTop && pullingDown) || (atBottom && pushingUp)) {
				ev.preventDefault();
				ev.stopPropagation();
			}
		}
	};

	// Function to process text and handle both real newlines and \n character sequences
	function processTextNewlines(inputText: string): string[] {
		// First replace any literal \n sequences with actual newlines
		const processedText = inputText.replace(/\\n/g, '\n');
		// Then split by actual newlines
		return processedText.split('\n');
	}

	const handleTouchStart = (e: TouchEvent) => {
		touchStartX = e.touches[0].clientX;
		touchStartY = e.touches[0].clientY;
		touchStartTime = Date.now();
		isDragging = false;
		initialTouchDirection = null;
		currentTranslateX = 0;
		currentOpacity = 1;
	};

	const handleTouchMove = (e: TouchEvent) => {
		//prevent certain areas from being swiped
		const target = e.target as HTMLElement;
		if (touchStartX > 20 * 1000 && !mobileBarBack) return; // Only handle edge swipes unless back button is shown
		if (target.closest('.bbCharts')) return;

		touchMoveX = e.touches[0].clientX;
		touchMoveY = e.touches[0].clientY;

		const deltaX = touchMoveX - touchStartX;
		const deltaY = Math.abs(touchMoveY - touchStartY);

		// Determine swipe direction if not yet set
		if (!initialTouchDirection) {
			if (Math.abs(deltaX) > deltaY && Math.abs(deltaX) > 10) {
				initialTouchDirection = 'horizontal';
			} else if (deltaY > Math.abs(deltaX) && deltaY > 10) {
				initialTouchDirection = 'vertical';
			}
		}

		// Only handle horizontal swipes
		if (initialTouchDirection === 'horizontal') {
			isDragging = true;
			currentTranslateX = Math.max(0, deltaX); // Only allow right swipes
			currentOpacity = Math.max(0, 1 - deltaX / (window.innerWidth * 1.5));
			e.preventDefault();
		}
	};

	const handleTouchEnd = (e: TouchEvent) => {
		const touchEndX = e.changedTouches[0].clientX;
		const touchEndY = e.changedTouches[0].clientY;
		const touchEndTime = Date.now();

		const deltaX = touchEndX - touchStartX;
		const deltaY = Math.abs(touchEndY - touchStartY);
		const timeDiff = touchEndTime - touchStartTime;
		const velocity = Math.abs(deltaX) / timeDiff;

		// Reset transform and opacity
		currentTranslateX = 0;
		currentOpacity = 1;
		isDragging = false;
		// Check if it's a horizontal swipe
		if (initialTouchDirection === 'horizontal') {
			// iOS-like behavior:
			// - Fast swipe: >50px with high velocity (>0.65)
			// - Long swipe: >1/3 of screen width
			const shouldDismiss = deltaX > window.innerWidth / 3 || (deltaX > 50 && velocity > 0.65);

			if (shouldDismiss) {
				if (isWizard) {
					dispatch('back');
				} else {
					close(true);
				}
			}
		}
	};

	$: if (actionText || !actionText) {
		if (!actionText) {
			if (message && singleAction) {
				actionText = 'Close';
			} else if (kind?.toString().toLowerCase() == 'warning') {
				actionText = 'Confirm';
			} else if (widget && !singleAction) {
				actionText = 'Submit';
			} else {
				actionText = 'Save';
			}
		}
	}

	$: if (open === true && isMounted && !prevShowState) {
		prevShowState = open;
		onOpen();
	}

	$: scrolling = modalHeight > $viewportSize.height || obContentHeight > $viewportSize.height;

	$: showCloseButton =
		(((closeButtonText !== actionText && !hidePrimaryButton) || hidePrimaryButton) &&
			!hideCloseButton &&
			((!mobileBarClose && !mobileBarBack && !$device.desktop) || $device.desktop || (!$device.desktop && !fullSize)) &&
			(!singleAction || (singleAction && hidePrimaryButton))) ||
		$$props.hideCloseButton === false;

	$: showFooter = (allowFootSlot && $$slots.footSlot) || !hidePrimaryButton || showCloseButton;

	afterUpdate(async () => {
		if (!open) {
			if (fullSize || kind == 'full' || kind == 'crystal' || kind == 'crystal-clear' || (kind == 'page' && !$device.desktop)) {
				fullscreenModals -= 1;
				if (fullscreenModals < 0) fullscreenModals = 0;
			}
			if (!$route.modalComponent.fullscreenModals) {
				body.classList.remove('modal_fs');

				// bodyScroller = true;
				// if (rememberPositionTop != undefined) {
				// 	jumpTo(rememberPositionTop, { smooth: false });
				// }
			}
			await sleep(10);
			$route.modalComponent.modals = modals;
			$route.modalComponent.fullscreenModals = fullscreenModals;
		}
	});

	const onOpen = () => {
		closeTriggered = false;
		modals += 1;
		if (fullSize || kind == 'full' || kind == 'crystal' || kind == 'crystal-clear' || (kind == 'page' && !$device.desktop)) {
			fullscreenModals += 1;
			// if (!onMountURLParameter && !onDestroyURLParameter) {
			// 	gotoAdvanced($page.url.pathname, { view: 'mdv' }, { replaceParams: false });
			// }
		}
		if (modals == 1) {
			rememberPositionTop = window.scrollY;
		}
		$route.modalComponent.modals = modals;
		$route.modalComponent.fullscreenModals = fullscreenModals;

		dispatch('open');
		document.addEventListener('keydown', escKeyClose, true);
		document.addEventListener('externalClose', (event: any) => {
			close();
		});

		// if (ref) {
		// 	body.insertAdjacentElement('beforeend', ref);
		// }
		setSize();
		handleBodyScroller();
		updateStatusBarColor();

		if (!isWizard) {
			preventBrowserHistorySwipeGestures();
		}

		// Attach scroll-lock listeners when the first modal opens
		if (modals === 1 && !isWizard) {
			document.documentElement.addEventListener('touchstart', preventOutsideScroll, { passive: false });
			document.documentElement.addEventListener('touchmove', preventOutsideScroll, { passive: false });
		}
	};

	let isMounted = false;
	onMount(async () => {
		// await tick();
		closeTriggered = false;
		if (forceCloseOtherModals) {
			handleForceCloseOthers();
		}
		if (ref && !modalsArray.includes(ref)) {
			modalsArray.push(ref);
			ref.addEventListener('SD', () => {
				close();
			});
		}
		if (!modalsArrayID.includes(id)) {
			modalsArrayID.push(id);
		}
		if (onMountURLParameter && typeof onMountURLParameter == 'object') {
			await gotoAdvanced(
				$page.url.pathname,
				{
					...$route.params,
					[Object.keys(onMountURLParameter)[0]]: Object.values(onMountURLParameter)[0]
				},
				{ noScroll: true, replaceState: true }
			);
		}
		document.addEventListener('click', documentClick, true);
		isMounted = true;
	});

	afterNavigate(async (path) => {
		await tick();
		if (open && onDestroyURLParameter) {
			let key = Object.keys(onDestroyURLParameter)[0];
			if (!$route.params[key]) {
				close();
			}
		}
	});

	onDestroy(async () => {
		await tick();
		document.removeEventListener('click', documentClick, true);
		document.removeEventListener('keydown', escKeyClose, true);
		document.removeEventListener(
			'externalClose',
			(event: any) => {
				close();
			},
			true
		);
		// Safety cleanup for scroll-lock listeners
		document.documentElement.removeEventListener('touchstart', preventOutsideScroll);
		document.documentElement.removeEventListener('touchmove', preventOutsideScroll);
		if (open) {
			await close();
		}

		if (onDestroyURLParameter && typeof onDestroyURLParameter == 'object') {
			let key = Object.keys(onDestroyURLParameter)[0];
			let params = deleteParams({ [key]: null }, true);
			const currentURL = new URL(location.href);
			if (currentURL.pathname !== $page.url.pathname) {
				return;
			}
			gotoAdvanced($page.url.pathname, { ...params }, { noScroll: true, replaceState: true });
		}
	});

	let hbsTmr;
	const handleBodyScroller = async (close = false) => {
		if (open && !close) {
			if ($route.modalComponent.fullscreenModals) {
				// body.classList.add('modal_fs');
				// body.classList.add('noScroll');
				// htmlTag.classList.add('noScroll');
				bodyScroller = false;
			}
		} else {
			if (!modals) {
				// bodyScroller = true;
				// body.classList.remove('noScroll');
				// htmlTag.classList.remove('noScroll');
			}
			if (!$route.modalComponent.fullscreenModals) body.classList.remove('modal_fs');
		}
	};

	const close = async (click = false) => {
		destroyBrowserHistorySwipeGestures();
		if (closeTriggered) return;
		closeTriggered = true;
		modals -= 1;
		if (modals < 0) modals = 0;
		if (fullSize || kind == 'full' || kind == 'crystal' || kind == 'crystal-clear' || (kind == 'page' && !$device.desktop)) fullscreenModals -= 1;
		if (fullscreenModals < 0) fullscreenModals = 0;
		$route.modalComponent.modals = modals;
		$route.modalComponent.fullscreenModals = fullscreenModals;

		// Remove scroll-lock listeners when the last modal closes
		if (!modals) {
			document.documentElement.removeEventListener('touchstart', preventOutsideScroll);
			document.documentElement.removeEventListener('touchmove', preventOutsideScroll);
		}

		if (!modals) {
			// bodyScroller = true;
			// body.classList.remove('noScroll');
			// htmlTag.classList.remove('noScroll');
			// if (rememberPositionTop != undefined) {
			// 	jumpTo(rememberPositionTop, { smooth: false });
			// }
		}
		open = typeof $$props.open === 'number' ? 0 : false;
		prevShowState = false;
		if (click && differentiateCloseClick) {
			dispatch('clickclose');
		} else {
			dispatch('close');
		}

		await handleBodyScroller(true);
		if (ref && id) {
			modalsArray = removeItemFromArray(modalsArray, ref);
			let rID = ref.id;
			let rIDel = document.getElementById(rID);
			if (rIDel) {
				rIDel.remove();
			}
		}

		if (modalsArrayID.includes(id)) {
			modalsArrayID = removeItemFromArray(modalsArrayID, id);
		}
	};

	const submit = async () => {
		dispatch('submit');
		if (!keepOpen) close();
	};

	const handleForceCloseOthers = () => {
		const event = new CustomEvent('SD', {});
		for (let r of modalsArray) {
			r.dispatchEvent(event);
		}
	};
	if (!kind) {
		if (widget) {
			if (actionKind == 'primary') {
				actionKind = 'primary round';
			}
		}
		if (message) {
			if (singleAction == undefined) {
				singleAction = true;
				//actionText = "Close";
			}
			message = true;
			if (actionKind == 'primary') {
				actionKind = 'primary round';
			}
		}
	} else if (kind === 'success' || kind === 'message') {
		if (singleAction == undefined) {
			singleAction = true;
			//actionText = "Close";
		}
		message = true;
		if (actionKind == 'primary') {
			actionKind = 'primary round'; // resets kind into primary so action button is primary color
		}
		widget = true;
		icon = icon != undefined ? icon : kind == 'success' ? '/nopack/animated-success' : '';
	} else if (kind == 'error') {
		widget = true;
		message = true;
		singleAction = true;
		icon = icon != undefined ? icon : '/nopack/animated-error';
		actionKind = 'danger round'; // resets kind into primary so action button is primary color
		//actionText = "Close";
	} else if (kind == 'warning') {
		widget = true;
		singleAction = false;
		icon = icon != undefined ? icon : '/nopack/animated-warning';
		if (actionKind == 'primary') {
			actionKind = 'primary round';
		}
		//actionText = "Close";
	} else if (kind == 'form') {
		if (actionKind == 'primary') {
			actionKind = 'primary'; // resets kind into primary so action button is primary color
		}
	} else if (kind == 'noaction') {
		if (singleAction != false) {
			// default prop is underfined, false means it was specifically passed as false
			singleAction = true;
		}
		message = true;
		if (actionKind == 'primary') {
			actionKind = 'primary round'; // resets kind into primary so action button is primary color
		}
		//actionText = "Close";
	} else if (kind == 'full') {
		fullSize = true;
		look = 'light';
		if (message && singleAction) {
			actionKind = 'default round';
		} else {
			if (message) {
				hidePrimaryButton = true;
			} else {
				if (actionKind == 'primary') {
					actionKind = 'primary round';
				}
			}
		}
	} else if (kind == 'page') {
		fullSize = true;
		look = 'light';
		actionKind = 'default round';
		hidePrimaryButton = true;
	} else if (kind == 'crystal') {
		fullSize = true;
		look = 'crystal';
		if (message) {
			hidePrimaryButton = true;
		} else {
			actionKind = actionKind + ' round';
		}
	} else if (kind == 'crystal-clear') {
		fullSize = true;
		look = 'crystal-clear';
		if (message) {
			hidePrimaryButton = true;
		} else {
			actionKind = actionKind + ' round';
		}
	} else if (kind == 'iframe') {
		fullSize = true;
		look = 'crystal';
		if (message) {
			hidePrimaryButton = true;
		} else {
			if (actionKind == 'primary') {
				actionKind = 'primary round';
			}
		}
	}

	if (message) {
		closeButtonText = $$props.closeButtonText || 'Close';
		if (actionText == 'Save') {
			actionText = 'Close';
		}
	}

	/* Modal Size Logic */
	let modalWidth,
		modalHeight: number,
		obContentHeight: number,
		modalH_gt_windowH = false;

	$: if (!fullSize && modalBox && $viewportSize.height) {
		if (modalHeight > $viewportSize.height) {
			modalH_gt_windowH = true;
		} else {
			modalH_gt_windowH = false;
		}
		handleBodyScroller();
		setSize();
	}
	$: !fullSize && modalBox ? (modalHeight = modalHeight + parseInt(window.getComputedStyle(modalBox).paddingTop) * 2) : undefined;

	const setSize = async () => {
		if (!modalBox) return;
		modalWidth = modalBox.offsetWidth;
		modalHeight = modalBox.offsetHeight;
		if (!fullSize) {
			if (modalWidth < $viewportSize.width || $viewportSize.width > 767) {
				modalBox.style.left = `calc(50% - ${modalWidth / 2}px)`;
			} else {
				modalBox.style.left = '0';
			}
			if (!modalH_gt_windowH) {
				modalBox.style.top = `calc(50% - ${modalHeight / 2}px)`;
			} else {
				modalBox.style.top = `0`;
			}
		}
	};
	/* End Modal Size Logic */

	/* document event to detect clicks outside element, will close context menu */
	const documentClick = (event: any) => {};

	// esc key exit modal
	const escKeyClose = async (e: any) => {
		let activeElement: any = document.activeElement;
		if (e.key === 'Escape' && activeElement && activeElement.nodeName != 'INPUT' && !activeElement.classList.contains('bbContext')) {
			if (id === modalsArrayID[modalsArrayID.length - 1]) {
				await close(true);
			}
		} else if (e.key === 'Escape' && activeElement) {
			setTimeout(() => {
				activeElement.blur();
			}, 100);
		}
	};

	const animate = (node: any) => {
		if (!$device.desktop) {
			return fullSize
				? scale(node, {
						start: 0.91,
						opacity: 70,
						duration: 300
					})
				: scale(node, { start: 0.9, duration: 300 });
		} else {
			return fullSize
				? fly(node, {
						y: 100,
						duration: 350,
						easing: expoOut,
						opacity: 1
					})
				: scale(node, { start: 0.9, duration: 300, easing: expoOut });
		}
	};

	const animateContent = (node: any) => {
		if (fullSize && $device.desktop) {
			return fly(node, {
				y: 50,
				opacity: 0,
				duration: 500
			});
		} else {
			return {};
		}
	};

	const animateBG = (node: any) => {
		return fade(node, { delay: 0, duration: 150, easing: quartInOut });
	};

	const handleMobileBarBackClose = async () => {
		if (mobileBarBack) {
			dispatch('back');
		} else if (mobileBarClose) {
			close(true);
		}
	};
</script>

<Portal target={document.body}>
	{#if isMounted}
		{#if open}
			<div
				{id}
				class="bbModal {fullSize ? 'full' : ''} kind-{kind} {modalClass}"
				bind:this={ref}
				data-count={modals}
				data-caller={caller || undefined}
				data-uniq={uniqueID}
				data-routify-scroll="lock"
				on:touchstart={isWizard ? undefined : handleTouchStart}
				on:touchmove={isWizard ? undefined : handleTouchMove}
				on:touchend={isWizard ? undefined : handleTouchEnd}
			>
				{#if $device.desktop || (!$device.desktop && !fullSize)}
					<div
						class="OBBG {fullSize ? 'full' : ''} {look == 'crystal' ? 'bg-blur' : ''} {look == 'crystal-clear' ? 'bg-blur-lighter' : ''}"
						in:animateBG|global
						style:opacity={isDragging ? currentOpacity : undefined}
						style:transition={!isDragging ? 'opacity 0.2s ease-out' : undefined}
					/>
				{/if}
				{#if allowTopClose && fullSize && $device.desktop}
					<div class="OBClose c-p" style:top={topMargin ? topMargin + 'px' : undefined} role="button" tabindex="0" on:keyup={(e) => e.key === 'Enter' && close(true)} on:click={() => close(true)}>
						<div>
							<SvgIcon icon="close.svg" size={14} />
						</div>
						<span class="text-center db lh-1 my-2 text-muted t-6">[esc]</span>
					</div>
				{/if}
				<!-- in:fade={{ duration: 100 }} -->
				<div
					bind:this={modalBox}
					class="OBoxWrapper p15 d-flex jc-c {className != '' ? ' ' + className : ''}"
					class:widget
					class:ai-c={$device.desktop && centerAlign && fullSize && !scrolling}
					class:ai-s={!centerAlign || (!$device.desktop && fullSize) || scrolling}
					class:hideOBContent={hideContent}
					class:full={fullSize}
					class:mounted
					class:fixed={!modalH_gt_windowH}
					class:scrolling
					class:hasMB={mobileNavBar}
					class:overflow-x-h={!$device.desktop}
					style={[
						'width:100vw',
						`max-width:${$device.desktop && !fullSize ? width : '100%'}px`,
						!isWizard && isDragging ? `transform:translateX(${currentTranslateX}px)` : '',
						!isWizard && !isDragging ? 'transition:transform 0.2s ease-out' : ''
					]
						.filter(Boolean)
						.join('; ')}
				>
					<div
						in:animate|global
						bind:this={refBox}
						class="OBox d-flex {$device.desktop ? 'flex-row flex-wrap flex-dc' : 'flex-column'} {!fullSize ? 'b-r shadow_l' : ''} {look == 'crystal' || (look == 'crystal-clear' && $device.desktop)
							? 'bg-transparent'
							: ''} w100 {componentClass}"
						class:ai-c={$device.desktop && fullSize && centerAlign}
						class:ai-stretch={!$device.desktop && fullSize}
						style={[
							fullSize && $device.desktop ? (!centerAlign ? `padding-top:8vh; max-width:${width}px` : `max-width:${width}px`) : '',
							topMargin ? `margin-top:${topMargin}px` : '',
							isWizard && isDragging ? `transform:translateX(${currentTranslateX}px)` : '',
							isWizard && !isDragging ? 'transition:transform 0.2s ease-out' : ''
						]
							.filter(Boolean)
							.join('; ')}
						bind:offsetWidth={modalWidth}
						bind:offsetHeight={modalHeight}
					>
						<!-- OB TITLE AND ICON -->
						{#if mobileNavBar && !$device.desktop}
							<div class="mobileNavBar safe-area-top bg-blur d-flex flex-row ai-c jc-c ai-c gap-1 z10 sticky-container w100">
								{#if mobileBarClose || mobileBarBack}
									<div class="m_n_b_bb d-flex ai-c jc-c p-a" on:keyup={(e) => e.key === 'Enter' && handleMobileBarBackClose()} on:click={() => handleMobileBarBackClose()} role="button" tabindex="0">
										{#if mobileBarBack}
											<SvgIcon icon="arrow-full-left" size={16} className="bba-primary" />
										{:else if mobileBarClose}
											<SvgIcon icon="close" size={14} className="bba-primary" />
										{/if}
									</div>
								{/if}
								<div class="m_n_b_title t-6 fs110 w100 d-flex ai-c jc-c">
									{#if mobileBarTitle}
										<span class="lh-1 d-flex flex-column ai-c jc-c text-center d-flex flex-row gap-1 maxW70">
											{#if !mobileNavBarTitleSwap}
												{mobileBarTitle}
												{#if mobileSubBarTitle}
													<span class="fs75 text-muted lh-1 truncate">{mobileSubBarTitle}</span>
												{/if}
											{:else if mobileSubBarTitle}
												<span class="fs75 text-muted truncate">{mobileBarTitle}</span>
												<span class="fs90 truncate lh-1">
													{mobileSubBarTitle}
												</span>
											{/if}
										</span>
									{:else}
										{title}
									{/if}
								</div>

								<div class="m_n_b_rb d-flex ai-c jc-c p-a">
									{#if !$device.desktop && mobileBarTitle && $page.data.action && $page.data.action?.text && kind === 'page'}
										<Button size="sm" kind="link" className="pe-4 ps-4" text={$page.data.action?.text} onClick={$page.data.action?.callback} />
									{:else if !$device.desktop && mobileBarActionIcon && mobileBarActionCallback}
										<Button size="sm" kind="link" className="pe-4 ps-4 ai-c jc-c d-flex" icon={mobileBarActionIcon} iconSize={20} onClick={mobileBarActionCallback} />
									{/if}
								</div>
							</div>
						{/if}

						{#if $$slots.aboveTitle}
							<!-- <div class="bbStepsBar d-flex flex-row gap-1"> -->
							<slot name="aboveTitle" />
							<!-- </div> -->
						{/if}

						<!-- {#if !fullSize} -->
						{#if icon != '' && icon != undefined}
							<div class="OBIcons AlignCenter">
								<SvgIcon {icon} className="AlignCenter {iconClass}" size={iconSize} />
							</div>
						{/if}

						{#if title && !$$slots.subtitle && (($$props.mobileBarTitle !== '' && !mobileNavBar && $device.mobile) || $device.desktop)}
							<div class="OBTitle df w100 {titleClass}" class:pt0={icon} class:pb-0={fullSize} class:flex-jc={widget} class:jc-c={fullSize}>
								{#if widget}
									<h4 class="mSleek_title text-center wrap">
										{title}
									</h4>
								{:else if fullSize}
									<h5>{title}</h5>
								{:else}
									<h2 class="mSleek_title">{title}</h2>
								{/if}
							</div>
						{/if}
						<!-- {/if} -->
						{#if !hideSubTitle}
							<slot name="subtitle" />
						{/if}

						{#if $$slots.aboveContent}
							<!-- <div class="bbStepsBar d-flex flex-row gap-1"> -->
							<slot name="aboveContent" />
							<!-- </div> -->
						{/if}

						<!-- OB CONTENT -->
						{#if text || html || (hasSlots && !hideContent) || kind === 'iframe'}
							<div
								class="OBContent df w100 {contentClass}"
								class:mobilePage={fullSize && !$device.desktop && kind === 'page'}
								class:flex-jc={widget}
								class:pt0={(title || icon) && !fullSize}
								class:mt-4={fullSize && !hideSubTitle && (title || $$slots.subtitle)}
								class:bg-frame={look == 'crystal'}
								class:bg-transparent={look == 'crystal-clear'}
								in:animateContent|global
								bind:offsetHeight={obContentHeight}
							>
								<div class="w100" class:d-flex={!$device.desktop} class:flex-column={!$device.desktop}>
									{#if text || html}
										<div class="fs110 text-break" class:mb-3={hasSlots} class:text-center={widget}>
											{#if text}
												{#each processTextNewlines(text) as line, i}
													{#if i > 0}<br />{/if}{line}
												{/each}
											{/if}
											{#if html}
												{@html html}
											{/if}
										</div>
									{:else if kind === 'iframe'}
										<iframe src={iframeConfig.url} />
									{/if}
									<slot />
								</div>
							</div>
						{/if}
						<!-- OB FOOT -->

						{#if showFooter}
							<div
								in:animateContent|global
								class="OBFoot df w100 jc-c ai-c b-r-b-l b-r-b-r {fullSize ? 'gap-2' : 'gap-1'} {fullSize && !$device.desktop ? 'mt-auto px-2 px-lg-4 py-4 py-lg-3' : ''} {footClass}"
								class:flex-dc={widget || fullSize}
								class:mt-3={fullSize && $device.desktop && !hideContent}
								class:bg-blur={fullSize && !$device.desktop}
							>
								{#if allowFootSlot}
									<slot name="footSlot" />
								{/if}
								{#if !hidePrimaryButton}
									<Button
										kind={actionKind}
										text={actionText}
										size="lg mbtn-xl"
										disabled={disabledAction}
										onClick={!postURL ? (singleAction && message && !validate ? () => close(true) : !validate && !postURL ? submit : undefined) : undefined}
										postURL={postURL || undefined}
										postJSON={postJSON || undefined}
										postData={postData || undefined}
										validate={validate && typeof validate == 'boolean' ? 'bbModal' + randomN : validate || undefined}
										on:submit={submit}
									/>
								{/if}

								{#if showCloseButton}
									<Button kind="default" className={widget || fullSize ? 'round' : ''} size={widget || fullSize ? 'sm' : 'lg'} text={closeButtonText} onClick={() => close(true)} />
								{/if}
							</div>
						{/if}
						{#if $$slots.background}
							<slot name="background" />
						{/if}
					</div>
				</div>
			</div>
		{/if}
	{/if}
</Portal>

<style>
	.bbModal {
		position: fixed; /* must be fixed! */
		z-index: 6;
		width: 100% !important;
		height: 100% !important;
		min-height: 100vh !important;
		top: 0 !important;
		left: 0 !important;
		right: 0 !important;
		bottom: 0 !important;
		overflow-y: auto;
		overflow: overlay;
		backface-visibility: hidden;
		perspective: 1000;
	}

	.bbModal[data-count='2'] {
		z-index: 7;
	}
	.bbModal[data-count='3'] {
		z-index: 8;
	}
	.bbModal[data-count='4'] {
		z-index: 9;
	}
	.bbModal[data-count='5'] {
		z-index: 10;
	}

	:global(.bbModal.kind-error) {
		z-index: 99 !important;
	}

	.bbModal.full + .bbModal[data-count='2'] .OBBG,
	.bbModal.full + .bbModal[data-count='3'] + .bbModal[data-count='3'] .OBBG,
	.bbModal.full + .bbModal[data-count='4'] + .bbModal[data-count='4'] .OBBG {
		-webkit-backdrop-filter: blur(3px);
		backdrop-filter: blur(3px);
		background: hsl(0deg 0% 96% / 83%);
	}
	[data-theme='dark'] .bbModal.full + .bbModal[data-count='2'] .OBBG,
	[data-theme='dark'] .bbModal.full + .bbModal[data-count='3'] + .bbModal[data-count='3'] .OBBG,
	[data-theme='dark'] .bbModal.full + .bbModal[data-count='4'] + .bbModal[data-count='4'] .OBBG {
		background: #050a1396;
	}

	.bbModal.full + .bbModal[data-count='2'] .OBox,
	.bbModal.full + .bbModal[data-count='2'] + .bbModal[data-count='3'] .OBox,
	.bbModal.full + .bbModal[data-count='3'] + .bbModal[data-count='4'] .OBox {
		box-shadow: var(--shadow-xl);
	}

	.OBBG {
		position: fixed;
		position: sticky;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0px;
		width: 100%;
		height: 100%;
		z-index: 1;
	}
	.bbModal:not(.full) .OBBG {
		background: #18181db7;
	}
	.OBoxWrapper {
		z-index: 2;
		position: absolute;
		top: 0;
	}
	.OBoxWrapper.mounted {
		transition: top 0.2s ease;
	}
	.OBoxWrapper.fixed {
		position: fixed;
	}
	.OBox {
		background-color: var(--bg-frame);
	}
	.OBoxWrapper.full .OBox {
		width: 100%;
		/* height: 100%; */
	}
	.OBIcons {
		padding: 25px;
	}
	.OBTitle {
		padding: 25px;
	}
	.OBTitle h2,
	.OBTitle h3 {
		margin: 0 !important;
	}
	.OBContent {
		padding: 25px;
		z-index: 2;
	}
	.OBoxWrapper:not(.full) .OBFoot {
		padding: 25px;
		background-color: var(--bg-framesmoke);
	}
	.widget .OBFoot {
		background-color: none;
	}
	:global(.OBFoot button) {
		font-size: 14px;
		font-weight: 600;
		margin: 0 3px;
		border-width: 2px;
		min-width: 100px;
	}
	:global(.widget .OBFoot button) {
		margin-bottom: 5px;
	}
	:global(.widget .OBFoot button:last-child) {
		margin-bottom: 0;
	}

	:global(.OBox > div) {
		z-index: 1;
	}
	:global(.OBox > div[slot='background']) {
		z-index: 0;
	}

	/* full page modal version */
	.OBBG.full {
		background: var(--bg-frame);
	}

	.OBoxWrapper.full {
		overflow-y: auto !important;
		z-index: 2;
		position: fixed;
		top: 0;
		width: 100% !important;
		height: calc(var(--app-height) * 100);
		max-height: 100vh;
		max-height: 100dvh;
		max-height: calc(var(--app-height) * 100);
		padding: 0 !important;
		margin: 0 !important;
	}
	/* .OBoxWrapper.full .OBox {
		max-height: 100vh !important;
		height: auto !important;
	} */
	.OBoxWrapper.full .OBIcons {
		padding-top: 0;
	}

	.OBoxWrapper.full .OBFoot {
		padding-bottom: 50px;
	}

	:global(.OBoxWrapper.full .OBFoot button.btn-primary, .OBoxWrapper.full .OBFoot button.btn-danger, .OBoxWrapper.full .OBFoot button.btn-success) {
		width: 100%;
	}

	.OBClose {
		position: absolute;
		right: 30px;
		top: 0px;
		z-index: 9;
		padding: 10px;
	}
	.OBClose > div {
		background: var(--text-color);
		color: var(--bg-frame);
		padding: 10px;
		border-radius: 50%;
		width: 30px;
		height: 30px;
		display: flex;
		align-items: center;
		justify-content: center;
	}
	.bbModal.full .OBClose {
		top: 10px;
	}

	.full .OBClose {
		position: fixed;
	}

	/* steps */
	/* .bbmodal_steps {
		line-height: 1.4;
		font-size: 12px;
		letter-spacing: 0.1px;
		font-weight: 600;
		color: var(--text-muted-light);
	}
	:global(.bbmodal_steps span) {
		padding-left: 25px;
		position: relative;
	}
	:global(.bbmodal_steps span:before) {
		background: none;
		border: 2px solid var(--border-color);
		border-radius: 25px;
		width: 21px;
		height: 21px;
		position: absolute;
		top: calc(50% - 11px);
		left: 0;
		content: '';
	}
	:global(.bbmodal_steps .active) {
		color: var(--color-primary);
	}
	:global(.bbmodal_steps span.active:before) {
		border-color: var(--color-primary);
	}
	:global(.bbmodal_steps span.done:before) {
		border-color: var(--color-success);
		background-color: var(--color-success);
		background-image: url(/assets/content/icons/icons/check-white.svg);
		background-repeat: no-repeat;
		background-position: center center;
		background-size: 11px;
	} */
	/* end steps */

	/* DESKTOP */
	@media (min-width: 992px) {
		.OBClose:hover {
			opacity: 0.6;
		}
		.bbModal:not(.kind-crystal-clear) .OBoxWrapper.full .OBContent {
			box-shadow: var(--shadow-l);
			border-radius: var(--border-radius);
		}
		:global(.OBoxWrapper.full .OBFoot button.btn-primary, .OBoxWrapper.full .OBFoot button.btn-danger, .OBoxWrapper.full .OBFoot button.btn-success) {
			max-width: 250px;
		}
		.OBoxWrapper.full {
			overflow-y: scroll;
		}
	}

	/* NOT DESKTOP */
	@media (max-width: 992px) {
		.bbModal,
		.OBox {
			overflow: hidden !important;
		}
		.OBoxWrapper.full {
			overflow: hidden !important;
		}
		.OBoxWrapper.full .OBContent {
			overflow: scroll !important;
		}
		.mobileNavBar {
			height: calc(4rem + var(--sat));
			min-height: calc(4rem + var(--sat));
			max-height: calc(4rem + var(--sat));
			z-index: 3;
		}
		.m_n_b_bb {
			width: 4rem;
			left: 0;
		}
		.m_n_b_bb,
		.m_n_b_rb {
			height: 4rem;
		}
		.m_n_b_rb {
			right: 0;
		}

		.OBContent {
			padding: 20px;
			position: relative;
			flex: 1;
		}
		.OBContent.mobilePage {
			padding: 0;
			flex: 1;
			padding-bottom: 0px !important;
		}

		.OBoxWrapper.full,
		.OBoxWrapper.full .OBox {
			height: calc(var(--app-height) * 100);
			max-height: 100vh;
			max-height: 100dvh;
			max-height: calc(var(--app-height) * 100);
		}
		/* NEED THIS FOR MOBILE FULL SCREEN MODAL, DON'T REMOVE! */
		.OBoxWrapper.full .OBContent,
		.OBoxWrapper.hideOBContent {
			padding-bottom: 100px;
		}

		.OBoxWrapper.full .OBFoot {
			position: sticky;
			z-index: 1000;
			bottom: 0;
		}
	}

	/* MOBILE */
	@media (max-width: 992px) {
		.OBoxWrapper.full {
			background: var(--bg-frame);
		}
	}
</style>
