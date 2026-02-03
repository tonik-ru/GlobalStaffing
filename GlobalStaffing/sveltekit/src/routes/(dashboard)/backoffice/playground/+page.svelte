<script lang="ts">
	import type { PageData } from './$types';
	import { Button, Input, TextArea } from '$lib/services/elements';
	import { FeldmanVssService } from '$lib/services/mpcWallet/services/feldmanVssService';
	import DownloadMPCKeysRich from '$lib/components/MPC/DownloadMPCKeysRich.svelte';
	import { goto } from '$app/navigation';

	export let data: PageData;

	const FS = new FeldmanVssService();
	const vss: MpcWallet.Model.VerifiableSS = {
		Commitments: [],
		Parameters: {
			Threshold: 1,
			ShareCount: 3
		}
	};

	let mpcGenerating = false;

	const grabKeyTest = async () => {
		mpcGenerating = true;
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			await mpcWallet.grabKeyTest();
			mpcGenerating = false;
		});
	};

	let testKeyDecode = '';
	let decodedTestKey = '';
	const decodeTestKey = () => {
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			let keyID = testKeyDecode.split('-')[2].split('~~!ii!~~')[0];
			let key = testKeyDecode.split('~~!!!!~~')[1].split('~~????~~')[0];
			let cKey = testKeyDecode.split('~~!ii!~~')[1].split('~~!!!!~~')[0];
			const decoded = await mpcWallet.grabKeysTest(3, keyID, true, { name: 'keyID', key: key }, cKey);
			decodedTestKey = JSON.stringify(decoded, null, 2);
		});
	};

	let testKeyEncode = '';
	let testKeyEncodeUUID = '';
	let testKeyEncodeCID = '';
	let encodedTestKey = '';
	const encodeTestKey = () => {
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			encodedTestKey = await mpcWallet.encryptKeyForExport(testKeyEncode, testKeyEncodeUUID, testKeyEncodeCID);
		});
	};
</script>

<div class="flex flex-col gap-3">
	<div class="flex items-center gap-1">
		<Button text="Grab Key Test" onClick={grabKeyTest} disabled={mpcGenerating} />
	</div>

	<slot />

	<div class="grid grid-cols-1 gap-3 lg:grid-cols-2">
		<div class="bg-frame b-1 b-r p-3">
			<div class="mb-2 flex items-center justify-between">
				<span class="t-6">Key Encryptor</span>
				<span class="fs80 text-muted">Compress then encrypt</span>
			</div>
			<div class="flex flex-col gap-2">
				<div class="grid grid-cols-1 gap-2 lg:grid-cols-2">
					<Input label="Key UUID" className="w-full!" bind:value={testKeyEncodeUUID} placeholder="04ffa65a-5d69-4673-ae17-7331f6b82e12" />
					<Input label="CID" className="w-full!" bind:value={testKeyEncodeCID} placeholder="Customer ID" />
				</div>
				<TextArea className="w-full!" height={240} placeholder="Paste raw key JSON (or string)..." bind:value={testKeyEncode} />
				<div class="flex items-center gap-1">
					<Button text="Encrypt" onClick={encodeTestKey} disabled={!testKeyEncode || !testKeyEncodeCID || !testKeyEncodeUUID} />
				</div>
			</div>
		</div>

		<div class="bg-frame b-1 b-r p-3">
			<div class="mb-2 flex items-center justify-between">
				<span class="t-6">Encrypted</span>
				<Button text="Copy" kind="default wire" size="sm" clipboard={encodedTestKey} disabled={!encodedTestKey} />
			</div>
			<TextArea className="w-full!" height={315} placeholder="Encrypted output..." bind:value={encodedTestKey} />
		</div>
	</div>

	<div class="grid grid-cols-1 gap-3 lg:grid-cols-2">
		<div class="bg-frame b-1 b-r p-3">
			<div class="mb-2 flex items-center justify-between">
				<span class="t-6">Key Decryptor</span>
				<span class="fs80 text-muted">Uses CID embedded in the payload</span>
			</div>
			<div class="flex flex-col gap-2">
				<TextArea className="w-full!" height={315} placeholder="Paste exported key string..." bind:value={testKeyDecode} />
				<div class="flex items-center gap-1">
					<Button text="Decode" onClick={decodeTestKey} disabled={!testKeyDecode} />
				</div>
			</div>
		</div>

		<div class="bg-frame b-1 b-r p-3">
			<div class="mb-2 flex items-center justify-between">
				<span class="t-6">Decoded</span>
				<Button text="Copy" kind="default wire" size="sm" clipboard={decodedTestKey} disabled={!decodedTestKey} />
			</div>
			<TextArea className="w-full!" height={315} placeholder="Decoded JSON..." bind:value={decodedTestKey} />
		</div>
	</div>
</div>
