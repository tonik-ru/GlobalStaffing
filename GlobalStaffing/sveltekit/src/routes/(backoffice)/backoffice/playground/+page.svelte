<script lang="ts">
	import type { PageData } from './$types';
	// import { MpcWallet } from '$lib/services/mpcWallet/services';
	import { Button } from '$lib/services/elements';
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
		},
	};
	// let testAES = new AesEncryptor();
	// let plaintext = new Uint8Array([188, 242, 149, 218, 134, 174, 241, 9, 212, 225, 131, 147, 97, 74, 12, 117, 36, 57, 53, 159, 165, 81, 149, 106, 58, 30, 68, 135, 201, 149, 136, 33]);
	// let key = new Uint8Array([185, 144, 60, 93, 226, 80, 2, 83, 143, 144, 191, 168, 137, 78, 117, 85, 248, 160, 197, 45, 131, 158, 119, 207, 21, 223, 75, 242, 58, 250, 53, 115]);

	let mpcGenerating = false;

	const handleMPCGenerate = async (type:0|1) => {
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

	$: compressed = "";
	$: decompressed = "";
	const compressKey = async () => {
		mpcGenerating = true;
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			compressed = await mpcWallet.testCompressKey()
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
	<Button text="Generate Key" onClick={()=> handleMPCGenerate(0)} disabled={mpcGenerating} />
	<!-- <Button text="Generate Key Workers" onClick={()=> handleMPCGenerate(1)} disabled={mpcGenerating} /> -->
	<Button text="Sign Key" onClick={handleMPCSign} disabled={mpcGenerating} />
	<Button text="Compress Key" onClick={compressKey} disabled={mpcGenerating} />
	<Button text="Decompress Key" onClick={decompressKey} disabled={mpcGenerating} />

</div>


<!-- <Button text="Add ECs" onClick={() => FS.getPointCommitment(vss,1)} /> -->

<slot />

compressed:
<textarea class="db d-flex w50 mb-4" style="height:300px; font-size:12px; line-height:1.2">{compressed}</textarea>
decompressed:
<textarea class="db d-flex w50" style="height:300px; font-size:12px; line-height:1.2">{decompressed}</textarea>