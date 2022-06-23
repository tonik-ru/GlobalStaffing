<script lang="ts">
	import lightGallery from 'lightgallery';
	import lgThumbnail from 'lightgallery/plugins/thumbnail';
	import lgZoom from 'lightgallery/plugins/zoom';

	import { onDestroy, onMount } from 'svelte';
	import { Button, SvgIcon } from '../../services/elements';
	export let className = '';
	export let images = []; // [{src:"", thumb?:"", alt?:""}]
	export let itemsConstructor = '';
	export let pathPrefix = '';
	export let dynamicGallery = false;
	export let buttonText = 'Open Gallery'; // only if dynamic
	export let buttonClass = '';
	export let buttonIcon = '';
	export let buttonIconSize: string | number = '';

	export let allowRemove = false;
	export let removedImages = [];
	export let disallowFirstImageRemoval = false;

	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbIG-' + randomN;

	let itemImageKey = 'image';
	let itemThumbKey = 'thumb';

	const handleConstructor = async () => {
		if (itemsConstructor != '') {
			let icArr = itemsConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'image':
						itemImageKey = cRepl;
						if (images.length > 0 && images[0][itemImageKey] == undefined) {
							itemImageKey = 'image';
						}
						break;
					case 'thumb':
						itemThumbKey = cRepl;
						if (images.length > 0 && images[0][itemThumbKey] == undefined) {
							itemThumbKey = 'thumb';
						}
						break;
				}
			}
		}
	};

	let imgArray = [];
	let dynamicArray = [];
	const processImagesObj = async () => {
		let newImagesObj = [];
		if (!images.length) return;

		for (let img of images) {
			if (!img.src) {
				if (itemsConstructor) {
					newImagesObj.push({ src: pathPrefix + img[itemImageKey], alt: '', thumb: '', name: img[itemImageKey] });
				} else {
					newImagesObj.push({ src: pathPrefix + img, alt: '', thumb: '', name: img });
				}
			}
			if (dynamicGallery) {
				if (itemsConstructor) {
					dynamicArray.push({ src: pathPrefix + img[itemImageKey], thumb: img[itemThumbKey] ? pathPrefix + img[itemThumbKey] : pathPrefix + img[itemImageKey], name: img[itemImageKey] });
				} else {
					dynamicArray.push({ src: pathPrefix + img, thumb: img.thumb ? pathPrefix + img.thumb : pathPrefix + img, name: img });
				}
			}
		}
		imgArray = newImagesObj;
	};

	let gallery;
	onMount(async () => {
		if (itemsConstructor) {
			await handleConstructor();
		}
		await processImagesObj();
	});

	const initGallery = (startPosition = 0) => {
		const lg = document.getElementById(id);
		gallery = lightGallery(lg, {
			dynamic: dynamicGallery,
			dynamicEl: dynamicGallery ? dynamicArray : [],
			plugins: [lgZoom, lgThumbnail],
			speed: 500,
			scale: 3,
			licenseKey: 'B42DF53C-B4564257-80A81D2F-2A74F9DA',
		});
		gallery.openGallery(startPosition);
		lg.addEventListener('lgAfterClose', () => {
			gallery.destroy();
			gallery = undefined;
		});
	};

	onDestroy(() => {
		if (gallery) {
			gallery.destroy();
		}
	});

	const handleDelete = (name, e) => {
		e.preventDefault();
		e.stopPropagation();
		if (!removedImages.includes(name)) {
			removedImages.push(name);
			removedImages = removedImages;
			imgArray = imgArray;
		}
	};
</script>

<svelte:head>
	<!-- temporarily loading from CDN until developer fixes css font icons loading issue with using bundling-->
	<link type="text/css" rel="stylesheet" href="https://cdn.jsdelivr.net/npm/lightgallery@2.4.0/css/lightgallery-bundle.min.css" />
</svelte:head>

<div {id} class="bbIG d-flex flex-row flex-wrap gap-1 {className}">
	{#if dynamicGallery}
		<Button text={buttonText} className={buttonClass} icon={buttonIcon || undefined} iconSize={buttonIconSize || undefined} onClick={() => initGallery()} />
	{:else if imgArray.length > 0 && imgArray[0].src}
		{#each imgArray as image}
			{#if !removedImages.includes(image.name)}
				<a href={image.src} class="p-r db">
					{#if allowRemove && (!disallowFirstImageRemoval || (disallowFirstImageRemoval && imgArray.length - removedImages.length > 1))}
						<span
							class="p-a bg-white br-100 d-flex align-items-center justify-content-center"
							style="width:22px; height:22px; bottom:0; right:0; z-index:5;"
							on:click|preventDefault={(e) => handleDelete(image.name, e)}><SvgIcon icon="trash-o" className="text-danger" size={15} /></span>
					{/if}
					<img src={image.thumb ? image.thumb : image.src} alt={image.alt ? image.alt : 'Gallery Image'} />
				</a>
			{/if}
		{/each}
	{/if}
</div>

<style>
	.bbIG a {
		position: relative;
		overflow: hidden;
		width: 80px;
		height: 80px;
	}
	.bbIG a img {
		width: 100%;
		height: 100%;
		object-fit: cover;
	}
</style>
