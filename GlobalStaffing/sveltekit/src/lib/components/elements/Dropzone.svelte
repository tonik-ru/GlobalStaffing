<!--
    BBA Tabs
    Developer: Nate Fleimisch Bezlaj
    Example of use:
		<Dropzone maxSize="6000000" />
       
-->
<script lang="ts">
	import Dropzone from 'svelte-file-dropzone/Dropzone.svelte';
	import { blobToURL, urlToBlob, fromBlob, fromURL } from 'image-resize-compress';
	import { SvgIcon, Button } from '$lib/services/elements';
	import { onMount } from 'svelte';
	import { createEventDispatcher } from 'svelte';
	import { scale } from 'svelte/transition';

	export let maxSize: any = 6000000, //bytes 6mb
		accept: object = ['image/png', 'image/jpeg', 'image/heic', 'image/heif'],
		containerClasses: string = '',
		optimizeImage: boolean = true,
		imageFormat: string = 'jpeg', // file format: png, jpeg, bmp, gif, webp
		dropParent: string = '', // id or class
		acceptedFiles: any = [],
		multiple: boolean = true,
		existingFiles: any = []; // optionally can check for array of existing images and prevent upload

	let rejectedFiles = [],
		isParentOver = false,
		rejectedDueExisting = 0,
		flashRejectedFiles = false;

	const dispatch = createEventDispatcher();

	const readFileAsync = async (file: any) => {
		return new Promise((resolve, reject) => {
			let reader = new FileReader();
			reader.onload = () => {
				resolve(reader.result);
			};
			reader.onerror = reject;
			reader.readAsDataURL(file);
		});
	};

	const handleBlob = async (blobFile: any) => {
		// quality value for webp and jpeg formats.
		const quality = 80;
		// output width. 0 will keep its original width and 'auto' will calculate its scale from height.
		const width = 2000;
		// output height. 0 will keep its original height and 'auto' will calculate its scale from width.
		const height = 'auto';
		// file format: png, jpeg, bmp, gif, webp. If null, original format will be used.
		const format = imageFormat;

		// note only the blobFile argument is required
		let blob = await fromBlob(blobFile, quality, width, height, format);
		let blobURL = await blobToURL(blob);
		return blobURL;
	};

	const handleRemoveFile = (index: number) => {
		acceptedFiles.splice(index, 1);
		acceptedFiles = [...acceptedFiles];
		return acceptedFiles;
	};

	const handleWindowDrag = (node: any) => {
		if (dropParent) {
			let el_dropParent: any = document.getElementById(dropParent) || document.getElementsByClassName(dropParent)[0];
			if (!el_dropParent) return;
			let t = node.target;
			if (t && (t.closest(`#${dropParent}`) || t.closest(`.${dropParent}`))) {
				el_dropParent.style.position = 'relative';
				isParentOver = true;
			} else {
				el_dropParent.style.position = '';
				isParentOver = false;
			}
		}
	};

	const handleWindowDrop = () => {
		if (dropParent) {
			let el_dropParent: any = document.getElementById(dropParent) || document.getElementsByClassName(dropParent)[0];
			if (!el_dropParent) return;
			el_dropParent.style.position = '';
			isParentOver = false;
		}
	};

	const handleDrop = async (node: any) => {
		if (!node) return;
		acceptedFiles = [];
		rejectedFiles = [];

		let files: File[] = node.detail.acceptedFiles;
		let optimizedFiles: { file: File; blob: string }[] = [];

		for (let file of files) {
			if (existingFiles.length) {
				if (existingFiles.includes(file.name)) {
					rejectedDueExisting += 1;
					continue;
				}
			}
			if (optimizeImage) {
				let oI = await handleBlob(file);
				optimizedFiles.push({ file, blob: oI });
			} else {
				let fileBuffer: any = await readFileAsync(file);
				let cleanfileBuffer = fileBuffer.split(',')[1];
				optimizedFiles.push({ file, blob: encodeURIComponent(cleanfileBuffer) });
			}
		}
		acceptedFiles = optimizedFiles;
		rejectedFiles = node.detail.fileRejections;
		if ((rejectedFiles && rejectedFiles.length) || rejectedDueExisting > 0) {
			dispatch('reject');
			flashRejectedFiles = true;
			setTimeout(() => {
				flashRejectedFiles = false;
				rejectedDueExisting = 0;
			}, 4000);
		}
		return { acceptedFiles, rejectedFiles };
	};
</script>

<Dropzone inputElement containerClasses="b-r-i bg-lightgrey c-p p-1 mb-2 w100 {containerClasses}" {accept} {maxSize} {multiple} on:drop={handleDrop}>
	{#if isParentOver}
		<div class="parentDragOverEl d-flex ai-c jc-c">
			<div class="p-2 d-flex gap-2 ai-c ns flex-column">
				<SvgIcon icon="upload" className="text-default" size={45} />
				<span class="db text-start t-6 text-default">Drag & drop here to upload (JPG/PNG)</span>
			</div>
		</div>
	{/if}
	<div class="p-2 d-flex gap-2 ai-c ns ni">
		<SvgIcon icon="upload" className="text-default" size="sm" />
		<span class="db text-start t-6 text-default">Drag & drop here or <span class="link">click</span> to upload (JPG/PNG)</span>
	</div>
</Dropzone>
{#if acceptedFiles && acceptedFiles.length > 0}
	<ol class="m0 p0">
		{#each acceptedFiles as item, i}
			<li class="d-flex ai-c jc-between gap-2">
				<span>{item.file.name}</span>
				<Button icon="trash-o" kind="danger" size="xs" onClick={() => handleRemoveFile(i)} />
			</li>
		{/each}
	</ol>
{/if}
{#if flashRejectedFiles}
	<span transition:scale|local={{ start: 0.8, duration: 300, opacity: 0 }} class="db bg-danger bg-danger-text br-100 p-2 text-center">
		{rejectedFiles.length + rejectedDueExisting} file{rejectedFiles.length > 1 ? 's' : ''} rejected
	</span>
{/if}

<svelte:window on:dragover={handleWindowDrag} on:drop={handleWindowDrop} />

<style>
	.parentDragOverEl {
		position: absolute;
		top: 0;
		left: 0;
		width: 100%;
		height: 100%;
		background-color: rgba(255, 255, 255, 0.642);
		z-index: 4;
	}
</style>
