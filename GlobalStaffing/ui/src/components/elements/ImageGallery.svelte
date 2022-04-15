<script lang="ts">
	import lightGallery from 'lightgallery';
	import lgThumbnail from 'lightgallery/plugins/thumbnail';
	import lgZoom from 'lightgallery/plugins/zoom';

	import { onDestroy, onMount } from 'svelte';
	import { Button } from '../../services/elements';
	export let className = '';
	export let images = []; // [{src:"", thumb?:"", alt?:""}]
	export let pathPrefix = '';
	export let dynamicGallery = false;
	export let buttonText = 'Open Gallery'; // only if dynamic
	export let buttonClass = '';
	export let buttonIcon = '';
	export let buttonIconSize: string | number = '';
	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbIG-' + randomN;

	let imgArray = [];
	let dynamicArray = [];
	const processImagesObj = async () => {
		let newImagesObj = [];
		for (let img of images) {
			if (!img.src) {
				newImagesObj.push({ src: pathPrefix + img, alt: '', thumb: '' });
			}
			if (dynamicGallery) {
				dynamicArray.push({ src: pathPrefix + img, thumb: img.thumb ? pathPrefix + img.thumb : pathPrefix + img });
			}
		}
		imgArray = newImagesObj;
	};

	let gallery;
	onMount(async () => {
		await processImagesObj();
		gallery = lightGallery(document.getElementById(id), {
			dynamic: dynamicGallery,
			dynamicEl: dynamicGallery ? dynamicArray : [],
			plugins: [lgZoom, lgThumbnail],
			speed: 500,
			// get license https://www.lightgalleryjs.com/license/
		});
	});

	onDestroy(() => {
		gallery.destroy();
	});
</script>

<svelte:head>
	<!-- temporarily loading from CDN until developer fixes css font icons loading issue with using bundling-->
	<link type="text/css" rel="stylesheet" href="https://cdn.jsdelivr.net/npm/lightgallery@2.4.0/css/lightgallery-bundle.min.css" />
</svelte:head>

<div {id} class="bbIG d-flex flex-row flex-wrap gap-1 {className}">
	{#if dynamicGallery}
		<Button text={buttonText} className={buttonClass} icon={buttonIcon || undefined} iconSize={buttonIconSize || undefined} onClick={() => gallery.openGallery(0)} />
	{:else if imgArray.length > 0 && imgArray[0].src}
		{#each imgArray as image}
			<a href={image.src}>
				<img src={image.thumb ? image.thumb : image.src} alt={image.alt ? image.alt : 'Gallery Image'} />
			</a>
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
