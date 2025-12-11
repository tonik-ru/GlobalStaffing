<!--
    BBA ImageZoom
    Developer: , Kawsar
    Example of use:
        	<ImageZoom src="/assets/contentTheme/1/altStyle-1.jpg" height="200px" width="400px" alt="image alt"/>

-->
<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { SvgIcon, ModalHandler } from '$lib/services/elements';
	import { hover, device } from '$lib/services/utilities/general';
	import Zoom from 'vanilla-js-wheel-zoom';

	export let src: string = '',
		alt: string = '',
		className: string = '',
		componentClass: string = '',
		width: string | number = '',
		height: string | number = '',
		maxWidth: string | number = '',
		maxHeight: string = '', // 100%, 100px, 100vw,..
		zoomHover: boolean = false;

	let isLoading = false,
		loadFailed = false,
		loadDone = false,
		srcSet: string,
		isMounted = false,
		refOrigin: any,
		refPopup: any,
		refImage: any,
		refMobPopup: any,
		mobilePopup = false,
		hovering = false,
		zoomObj: any,
		imageGrabbed = false;

	$: if (hovering && refPopup) {
		setPopupPosition();
	}

	onMount(async () => {
		isMounted = true;
		setTimeout(async () => {
			const img = new Image();
			img.src = src;
			isLoading = true;

			img.onload = async () => {
				setTimeout(async () => {
					isLoading = false;
					loadDone = true;
					srcSet = src;
				}, 0);
			};
			img.onerror = () => {
				isLoading = false;
				loadFailed = true;
			};
		}, 0);
	});

	onDestroy(() => {
		if (zoomObj) zoomObj.destroy();
	});

	const initZoom = () => {
		let content = refPopup && refPopup.querySelector('#image-content');
		if ($device.mobile) content = refMobPopup;

		zoomObj = Zoom.create(content, {
			type: 'html',
			minScale: 1,
			maxScale: 3,
			speed: 10,
			zoomOnClick: false,
			dragScrollable: true,
			dragScrollableOptions: {
				smoothExtinction: 0.2,
				onGrab: function () {
					imageGrabbed = true;
					content.style.cursor = 'grabbing';
				},
				onDrop: function () {
					imageGrabbed = false;
					content.style.cursor = 'zoom-in';
				}
			}
		});
	};

	const setPopupPosition = () => {
		let _refOrigin = refOrigin.getBoundingClientRect(),
			_refPopup = refPopup.getBoundingClientRect();
		const setWidth = () => {
			if (_refPopup.left < 0) {
				let width = parseInt(refPopup.offsetWidth) + _refPopup.left - 10 + 'px';
				refPopup.style.width = width;
				refImage.style.width = width;
			}
		};

		// get and set which side has more space (left/right)
		if (_refOrigin.left < window.innerWidth / 2) {
			refPopup.style.left = _refOrigin.width + 5 + 'px';
			setWidth();
		} else {
			refPopup.style.right = _refOrigin.width + 5 + 'px';
			_refPopup = refPopup.getBoundingClientRect(); // refPopup must be recall here for update
			setWidth();
		}

		// opening popup in middle of origin by default
		refPopup.style.top = -(refPopup.offsetHeight / 2 - refOrigin.offsetHeight / 2) + 'px';

		_refPopup = refPopup.getBoundingClientRect(); // recall for update position
		// handling bottom, get and set vartically between viewport
		if (_refPopup.bottom > window.innerHeight) {
			let topPosition = _refPopup.bottom - window.innerHeight;
			refPopup.style.top = parseInt(refPopup.style.top) - topPosition + 'px';
		}

		// handling top
		if (_refPopup.top < 0) {
			refPopup.style.top = parseInt(refPopup.style.top) - _refPopup.top + 'px';
		}
	};

	const toggleHover = (direction: string) => {
		if ($device.desktop && zoomHover) {
			if (imageGrabbed && direction == 'out') return;
			if (direction == 'in') {
				hovering = true;
				return;
			}
			hovering = !hovering;
			// hovering = true;
		} else if ($device.mobile) {
			// if its not desktop then its must be by click
			mobilePopup = true;
		}
	};
</script>

{#if isMounted}
	<div
		bind:this={refOrigin}
		class="{!loadDone ? 'bg-lightgrey bg-loading' : ''} c-p relative flex items-center justify-center {className}"
		class:disabled={loadFailed}
		class:ni={loadFailed}
		style="{maxWidth ? `width:${maxWidth};max-width:${maxWidth};` : ''}{maxHeight ? `height:${maxHeight};max-height:${maxHeight};` : ''}"
		use:hover
		on:in={() => toggleHover('in')}
		on:out={() => toggleHover('out')}
	>
		{#if loadFailed}
			<div class="absolute flex !w-full justify-center self-center">
				<SvgIcon icon="warning-black" size={18} />
			</div>
		{:else}
			<img src={srcSet} {alt} class={componentClass} class:isLoading width={width ? width : undefined} height={height ? height : undefined} {...$$restProps} />
			{#if zoomHover && hovering}
				<div bind:this={refPopup} class="b-1 ss b-r bbImg_zoom ac-c items-center bg-white">
					<div id="image-content" class="bbImg_zoom relative flex items-center">
						<img bind:this={refImage} on:load={initZoom} {src} {alt} class="b-r" />
					</div>
				</div>
			{/if}
		{/if}
	</div>

	<ModalHandler bind:open={mobilePopup} kind="crystal" message widget footClass="p-1">
		<div class="b-1 ss b-r ac-c flex items-center bg-white" bind:this={refMobPopup}>
			<!-- <div id="image-content-mob" class="flex relative items-center"> -->
			<img {src} {alt} on:load={initZoom} class="b-r" />
			<!-- </div> -->
		</div>
	</ModalHandler>
{/if}

<style>
	.isLoading {
		opacity: 0;
	}
	img {
		max-width: 100%;
		max-height: 100%;
	}

	.bbImg_zoom {
		position: absolute;
		overflow: hidden;
		cursor: zoom-in;
		z-index: 5;
		max-width: 70vw;
		max-height: 80vh;
		transition: none !important;
	}
	.bbImg_zoom img {
		max-height: inherit;
		max-width: inherit;
		transition: none !important;
	}
</style>
