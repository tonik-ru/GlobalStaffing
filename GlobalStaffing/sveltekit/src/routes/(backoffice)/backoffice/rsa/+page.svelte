<script lang="ts">
	import type { PageData } from './$types';
	import { Button, Input } from '$lib/services/elements';
	import * as bigintConversion from 'bigint-conversion';
	import { AesEncryptor } from '$lib/services/mpcWallet/services/aesEncryptor';
	import { arrayBufferToBase64 } from '$lib/services/utilities/converter';

	export let data: PageData;

	$: rsaPublic = '';
	$: rsaPrivate = '';
	$: pass = '';
	$: rsaDecryptTest = '';
	const handleRSAGenerate = async () => {
		const imp = await import('$lib/services/mpcWallet/services/dataEncryptorService');
		const module = new imp.RSA();
		const rsa = await module.generateRSAKeyPair();
		rsaPublic = rsa?.rsaPublic;
		rsaPrivate = rsa?.rsaPrivate;

		if (pass) {
			const AES = new AesEncryptor();
			// const eRSAPublic = await AES.encryptKey(rsaPublic, pass);
			// rsaPublic = arrayBufferToBase64(eRSAPublic);

			const eRSAPrivate = await AES.encryptKey(rsaPrivate, pass);
			rsaPrivate = arrayBufferToBase64(eRSAPrivate);
		}
		// debugger;
		// await test();
	};

	const handleDecryptTest = async () => {
		try {
			let result = '';
			if (pass) {
				const AES = new AesEncryptor();
				result = await AES.decryptKey(rsaDecryptTest, pass);
			}
			console.log('%csrc\routes(backoffice)\backoffice\rsa+page.svelte:32 result', 'color: #007acc;', result);
		} catch (error) {}
	};

	const test = async () => {
		const imp = await import('$lib/services/mpcWallet/services/dataEncryptorService');
		const module = new imp.DataEncryptorService();

		const testString = 'some test string';
		let sb = '';
		for (let i = 0; i < 100; i++) {
			sb += testString + '\n';
		}
		const encoder = new TextEncoder();
		const decoder = new TextDecoder();
		const byteArray = encoder.encode(sb);

		const encrypted = await module.encrypt(byteArray, rsaPublic);
		const decrypted = await module.decrypt(encrypted, rsaPrivate);
		const decodedString = decoder.decode(decrypted);

		console.log('%csrc\routes(backoffice)\backoffice\rsa+page.svelte:36 encrypted', 'color: #007acc;', encrypted);
		console.log('%csrc\routes(backoffice)\backoffice\rsa+page.svelte:38 decodedString', 'color: #007acc;', decodedString);
	};
</script>

<div class="row mb-4">
	<div class="col-12">
		<div class="d-flex gap-2 dmaxW40">
			<Input bind:value={pass} placeholder="Password Encrypt Keys..." />
			<Button text="Generate" onClick={handleRSAGenerate} />
		</div>
	</div>
</div>

<div class="row">
	<div class="col-12 col-md-6 d-flex flex-column">
		<span class="t-6 fs110">Public</span>
		<textarea class="form-control fs80" readonly bind:value={rsaPublic} style="height:250px;" />
	</div>
	<div class="col-12 col-md-6 d-flex flex-column">
		<span class="t-6 fs110">Private</span>
		<textarea class="form-control fs80" readonly bind:value={rsaPrivate} style="height:250px;" />
	</div>

	<!-- <textarea name="test" id="test" bind:value={rsaDecryptTest}></textarea>
	<Button text="Decrypt" onClick={handleDecryptTest} /> -->
</div>
