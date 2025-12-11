<!--
    BBA Tabs
    Developer:  
    Example of use:
		<Dropzone maxSize="6000000" />
       
-->
<script lang="ts">
	import Dropzone from 'svelte-file-dropzone';
	import { blobToURL, fromBlob } from 'image-resize-compress';
	import { SvgIcon, Button } from '$lib/services/elements';
	import { onMount } from 'svelte';
	import { createEventDispatcher } from 'svelte';
	import { scale } from 'svelte/transition';

	// Add detection for iOS
	const isIOS = () => {
		return /iPad|iPhone|iPod/.test(navigator.userAgent) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
	};

	export let maxSize: any = 6000000, //bytes 6mb
		accept: string | string[] | undefined = ['image/png', 'image/jpeg', 'image/heic', 'image/heif'],
		containerClasses: string = '',
		optimizeImage: boolean = true,
		imageFormat: string = 'jpeg', // file format: png, jpeg, bmp, gif, webp
		dropParent: string = '', // id or class
		acceptedFiles: any = [],
		multiple: boolean = true,
		uploadInstructions: string = 'Drag & drop here or click to upload (JPG/PNG)',
		existingFiles: any = [], // optionally can check for array of existing images and prevent upload
		customDropzone: boolean = false,
		showUploadManager: boolean = true;

	// Define rejection type
	type FileRejection = {
		file: File;
		errors: { code: string; message: string }[];
	};

	let rejectedFiles: FileRejection[] = [],
		isParentOver = false,
		rejectedDueExisting = 0,
		flashRejectedFiles = false,
		fileInput: HTMLInputElement;

	const dispatch = createEventDispatcher();

	onMount(() => {
		// Initialize iOS support
		if (isIOS() && fileInput) {
			fileInput.addEventListener('change', handleFileInputChange);
		}
	});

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

	// New handler for iOS file input change
	const handleFileInputChange = async (event: Event) => {
		const input = event.target as HTMLInputElement;
		if (!input.files || input.files.length === 0) return;

		acceptedFiles = [];
		rejectedFiles = [];

		const files = Array.from(input.files);
		let optimizedFiles: { file: File; blob: string }[] = [];

		for (let file of files) {
			// Process all files on iOS - don't filter by type (iOS handles this already)
			// Only check for existing files
			if (existingFiles.length && existingFiles.includes(file.name)) {
				rejectedDueExisting += 1;
				continue;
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

		if (rejectedDueExisting > 0) {
			dispatch('reject');
			flashRejectedFiles = true;
			setTimeout(() => {
				flashRejectedFiles = false;
				rejectedDueExisting = 0;
			}, 4000);
		}

		if (acceptedFiles.length > 0) {
			// Match exactly the format of the handleDrop event dispatch
			dispatch('accept', { acceptedFiles });

			// Also directly call handleDrop to maintain compatibility
			const mockDropEvent = {
				detail: {
					acceptedFiles: files,
					fileRejections: []
				}
			};
			handleDrop(mockDropEvent);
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

		if (acceptedFiles.length > 0) {
			dispatch('accept', { acceptedFiles });
		}
		return { acceptedFiles, rejectedFiles };
	};

	// Method to trigger file input click for iOS
	const triggerFileInput = () => {
		if (fileInput) {
			fileInput.click();
		}
	};

	// Add a wrapper click handler for iOS with customDropzone
	const handleWrapperClick = () => {
		if (isIOS() && customDropzone) {
			triggerFileInput();
		}
	};
</script>

<Dropzone
	containerClasses="{customDropzone ? '' : 'b-r-i bg-lightgrey c-p p-1 mb-2 !w-full '} {containerClasses} {customDropzone ? 'custom' : ''} BBDropZone"
	{accept}
	{maxSize}
	{multiple}
	on:drop={handleDrop}
	on:dropaccepted={handleDrop}
	bind:inputElement={fileInput}
	on:click={handleWrapperClick}
>
	<slot />
	{#if !customDropzone}
		{#if isParentOver}
			<div class="parentDragOverEl flex items-center justify-center">
				<div class="ns flex flex-col items-center gap-2 p-2">
					<SvgIcon icon="upload" className="text-default" size={45} />
					<span class="db t-6 text-default text-left">{uploadInstructions}</span>
				</div>
			</div>
		{/if}
		<!-- Add on:click for iOS -->
		<div class="ns ni flex items-center gap-2 p-2" on:click={triggerFileInput}>
			<SvgIcon icon="upload" className="text-default" size="sm" />
			<span class="db t-6 text-default text-left">{uploadInstructions}</span>
		</div>
	{/if}
</Dropzone>

{#if showUploadManager}
	{#if acceptedFiles && acceptedFiles.length > 0}
		<ol class="m0 p0">
			{#each acceptedFiles as item, i}
				<li class="flex items-center justify-between gap-2">
					<span>{item.file.name}</span>
					<Button icon="trash-o" kind="danger" size="xs" onClick={() => handleRemoveFile(i)} />
				</li>
			{/each}
		</ol>
	{/if}
	{#if flashRejectedFiles}
		<span transition:scale={{ start: 0.8, duration: 300, opacity: 0 }} class="db bg-danger bg-danger-text br-100 p-2 text-center">
			{rejectedFiles.length + rejectedDueExisting} file{rejectedFiles.length > 1 ? 's' : ''} rejected
		</span>
	{/if}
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

	:global(body .BBDropZone.custom) {
		border: none;
		outline: none;
		background: none !important;
		color: inherit !important;
		width: auto !important;
		padding: 0;
	}
</style>
