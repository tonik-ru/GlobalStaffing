<script lang="ts">
	import type { PageData } from './$types';
	// import { MpcWallet } from '$lib/services/mpcWallet/services';
	import { Button, QR, Swiper } from '$lib/services/elements';
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';

	import { AesEncryptor } from '$lib/services/mpcWallet/services/aesEncryptor';
	import * as bigintConversion from 'bigint-conversion';
	import { FeldmanVssService } from '$lib/services/mpcWallet/services/feldmanVssService';

	export let data: PageData;

	const FS = new FeldmanVssService();
	const vss: MpcWallet.Model.VerifiableSS = {
		Commitments: [],
		Parameters: {
			Threshold: 1,
			ShareCount: 3
		}
	};
	// let testAES = new AesEncryptor();
	// let plaintext = new Uint8Array([188, 242, 149, 218, 134, 174, 241, 9, 212, 225, 131, 147, 97, 74, 12, 117, 36, 57, 53, 159, 165, 81, 149, 106, 58, 30, 68, 135, 201, 149, 136, 33]);
	// let key = new Uint8Array([185, 144, 60, 93, 226, 80, 2, 83, 143, 144, 191, 168, 137, 78, 117, 85, 248, 160, 197, 45, 131, 158, 119, 207, 21, 223, 75, 242, 58, 250, 53, 115]);

	let mpcGenerating = false;

	const handleMPCGenerate = async (type: 0 | 1) => {
		mpcGenerating = true;
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			if (type === 0) {
				await mpcWallet.test3_GenKeys();
			}
			mpcGenerating = false;
		});
	};

	const handleMPCSign = async () => {
		mpcGenerating = true;
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			await mpcWallet.test4_Sign();
			mpcGenerating = false;
		});
	};

	$: compressed =
		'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';
	$: decompressed = '';
	$: encrypted = '';
	$: decrypted = '';

	const compressKey = async () => {
		mpcGenerating = true;
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			compressed = await mpcWallet.testCompressKey();
			mpcGenerating = false;
		});
	};

	const decompressKey = async () => {
		mpcGenerating = true;
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			decompressed = await mpcWallet.testDecompressKey(compressed);
			mpcGenerating = false;
		});
	};

	const encryptKey = async () => {
		mpcGenerating = true;
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			encrypted = await mpcWallet.encryptKeyLocal(decompressed);
			mpcGenerating = false;
		});
	};

	const decryptKey = async () => {
		mpcGenerating = true;
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			decrypted = await mpcWallet.decryptKeyLocal(encrypted);
			mpcGenerating = false;
		});
	};
</script>

{#if mpcGenerating}
	<div class="d-flex ai-c jc-c flex-column gap-1 p-r">
		<div class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 overflow-hidden">
			<div class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 p-4">
				<CubeLoader />
				<h6 class="mt-2 mb-0">Creating Your Wallet</h6>
				<span class="t-6 fs80 lh-1">This may take a few minutes</span>
			</div>
			<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} />
		</div>
	</div>
{/if}

<div class="d-flex gap-1 mb-4">
	<Button text="Generate Key" onClick={() => handleMPCGenerate(0)} disabled={mpcGenerating} />
	<Button text="Sign Key" onClick={handleMPCSign} disabled={mpcGenerating} />
	<Button text="Compress Key" onClick={compressKey} disabled={mpcGenerating} />
	<Button text="Decompress Key" onClick={decompressKey} disabled={mpcGenerating} />
	<Button text="Encode Key" onClick={encryptKey} disabled={mpcGenerating} />
	<Button text="Decode Key" onClick={decryptKey} disabled={mpcGenerating} />
</div>

<slot />

compressed:
<input class="db w100" bind:value={compressed} />
<!-- <textarea class="db d-flex w50 mb-4" style="height:300px; font-size:12px; line-height:1.2">{compressed}</textarea> -->
<!-- <Swiper navigation={true} pagination={true} config={{centeredSlides:true, slidesPerView:1}} >
	{#each compressed.match(/.{1,1200}/g) ?? [] as line, i}
	<div class="swiper-slide">
		<span>Key Part {i+1}/{(compressed.match(/.{1,1200}/g) ?? []).length}</span>
		<QR value={line} size="400" />
		</div>
	{/each}
</Swiper> -->
decompressed:
<textarea class="db d-flex w50" style="height:200px; font-size:12px; line-height:1.2">{decompressed}</textarea>

encrypted:
<textarea class="db d-flex w50" style="height:200px; font-size:12px; line-height:1.2">{encrypted}</textarea>

decrypted:
<textarea class="db d-flex w50" style="height:200px; font-size:12px; line-height:1.2">{decrypted}</textarea>
