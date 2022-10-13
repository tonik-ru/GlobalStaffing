<!--
    BBA ImageZoom
    Developer: Nate, Kawsar
    Example of use:
        	<ImageZoom src="/assets/contentTheme/1/altStyle-1.jpg" height="200px" width="400px" alt="image alt"/>

-->
<script lang="ts">
	import { onMount } from 'svelte';
	import { SvgIcon, ModalHandler } from '../../services/elements';
	import { hover, device } from '../../services/utilities/general';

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
		srcSet,
		isMounted = false,
		refOrigin,
		refPopup,
		refImage,
		mobilePopup = false,
		hovering = false,
		scale = 1;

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

	const zoom = (e) => {
		var zoomer = e.currentTarget;
		let offsetX, offsetY, x, y;

		e.offsetX ? (offsetX = e.offsetX) : '';
		e.offsetY ? (offsetY = e.offsetY) : '';
		x = (offsetX / zoomer.offsetWidth) * 100;
		y = (offsetY / zoomer.offsetHeight) * 100;
		zoomer.style.backgroundPosition = x + '% ' + y + '%';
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

	const toggleHover = () => {
		if ($device.desktop && zoomHover) {
			hovering = !hovering;
			!hovering ? reset() : '';
			// hovering = true;
		} else {
			// if its not desktop then its must be by click
			mobilePopup = true;
		}
	};

	let imageState = {
		scale: 1,
		translate: {
			x: 0,
			y: 0,
		},
	};

	const reset = () => {
		imageState = { scale: 1, translate: { x: 0, y: 0 } };
		let steps = `translate(${imageState.translate.x}px,${imageState.translate.y}px) scale(${imageState.scale}) translate3d(0,0,0)`;
		refImage.style.transform = steps;
	};

	const handleWheel = (e) => {
		let rec = refImage.getBoundingClientRect(),
			x = (e.clientX - rec.x) / imageState.scale,
			y = (e.clientY - rec.y) / imageState.scale,
			delta = e.wheelDelta ? e.wheelDelta : -e.deltaY,
			scale = delta > 0 ? imageState.scale + 0.2 : imageState.scale - 0.2;
		scale = Math.min(Math.max(1, scale), 3.5);

		if (scale == 0.8 || scale == 3.7) return;
		imageState.scale = scale;
		let m = delta > 0 ? 0.1 : -0.1;
		imageState.translate.x += -x * m * 2 + refImage.offsetWidth * m;
		imageState.translate.y += -y * m * 2 + refImage.offsetHeight * m;

		let steps = `translate(${imageState.translate.x}px,${imageState.translate.y}px) scale(${imageState.scale}) translate3d(0,0,0)`;
		refImage.style.transform = steps;

		if (scale == 1 && delta < 0) reset();
	};
</script>

{#if isMounted}
	<div
		bind:this={refOrigin}
		class="{!loadDone ? 'bg-lightgrey bg-loading' : ''} p-r d-flex ai-c jc-c c-p {className}"
		class:disabled={loadFailed}
		class:ni={loadFailed}
		style="{maxWidth ? `width:${maxWidth};max-width:${maxWidth};` : ''}{maxHeight ? `height:${maxHeight};max-height:${maxHeight};` : ''}"
		use:hover
		on:in={toggleHover}
		on:out={toggleHover}>
		{#if loadFailed}
			<div class="d-flex w-100 jc-c align-self-center p-a">
				<SvgIcon icon="warning-black" size={18} />
			</div>
		{:else}
			<img src={srcSet} {alt} class={componentClass} class:isLoading width={width ? width : undefined} height={height ? height : undefined} {...$$restProps} />
			{#if zoomHover && hovering}
				<div bind:this={refPopup} on:click={reset} on:mousewheel|preventDefault={handleWheel} class="bg-white b-1 ss b-r bbImg_zoom d-flex ai-c ac-c">
					<img bind:this={refImage} {src} {alt} class="b-r" />
				</div>
			{/if}
		{/if}
	</div>

	<ModalHandler bind:open={mobilePopup} type="modal" message footClass="p-1">
		<div class="bg-white b-1 ss b-r d-flex ai-c ac-c">
			<img {src} {alt} class="b-r" />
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
		z-index: 1000;
		max-width: 70vw;
		max-height: 80vh;
	}
	.bbImg_zoom img {
		max-height: inherit;
		max-width: inherit;
	}
	/* .bbImg_zoom img:hover {
		opacity: 0;
	} */
</style>
