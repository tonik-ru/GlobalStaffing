<!--
    BBA Tabs
    Developer: Nate Fleimisch Bezlaj
    Example of use:
		<Dropzone maxSize="6000000" />
       
-->
<script lang="ts">
	import Dropzone from 'svelte-file-dropzone';
	import { blobToURL, urlToBlob, fromBlob, fromURL } from 'image-resize-compress';
	import { SvgIcon, Button } from '../../services/elements';

	export let maxSize: any = 6000000; //bytes 6mb
	export let accept: object = ['image/png', 'image/jpeg', 'image/heic', 'image/heif'];
	export let containerClasses: string = '';
	export let optimizeImage: boolean = true;
	export let imageFormat: string = 'jpeg'; // file format: png, jpeg, bmp, gif, webp
	export let acceptedFiles = [];
	let rejectedFiles = [];

	const readFileAsync = async (file) => {
		return new Promise((resolve, reject) => {
			let reader = new FileReader();
			reader.onload = () => {
				resolve(reader.result);
			};
			reader.onerror = reject;
			reader.readAsDataURL(file);
		});
	};

	const handleFileDrop = async (node) => {
		if (!node) return;
		acceptedFiles = [];
		rejectedFiles = [];
		let files = node.detail.acceptedFiles;
		let optimizedFiles = [];
		for (let file of files) {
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
		rejectedFiles = node.detail.rejectedFiles;
		// console.log(acceptedFiles);
		// console.log(rejectedFiles);
		return { acceptedFiles, rejectedFiles };
	};

	const handleBlob = async (blobFile) => {
		// quality value for webp and jpeg formats.
		const quality = 80;
		// output width. 0 will keep its original width and 'auto' will calculate its scale from height.
		const width = 1500;
		// output height. 0 will keep its original height and 'auto' will calculate its scale from width.
		const height = 'auto';
		// file format: png, jpeg, bmp, gif, webp. If null, original format will be used.
		const format = imageFormat;

		// note only the blobFile argument is required
		let blob = await fromBlob(blobFile, quality, width, height, format);
		let blobURL = await blobToURL(blob);
		return blobURL;
	};

	const handleRemoveFile = (e, index) => {
		acceptedFiles.splice(index, 1);
		acceptedFiles = [...acceptedFiles];
		return acceptedFiles;
	};
</script>

<Dropzone containerClasses="b-r-i bg-lightgrey c-p p-1 mb-2 w100 {containerClasses}" {accept} {maxSize} on:drop={(e) => handleFileDrop(e)}>
	<div class="p-2 d-flex gap-2 align-items-center ns ni">
		<SvgIcon icon="upload" className="text-default" size="sm" />
		<span class="db text-start t-6 text-default">Drag & drop here or <span class="link">click</span> to upload (JPG/PNG)</span>
	</div>
</Dropzone>
{#if acceptedFiles.length > 0}
	<ol class="m0 p0">
		{#each acceptedFiles as item, i}
			<li class="d-flex align-items-center justify-content-between gap-2">
				<span>{item.file.name}</span>
				<Button icon="trash-o" kind="danger" size="xs" onClick={(e) => handleRemoveFile(e, i)} />
			</li>
		{/each}
	</ol>
{/if}

<style>
</style>
