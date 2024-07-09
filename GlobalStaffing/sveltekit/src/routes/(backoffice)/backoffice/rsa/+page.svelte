<script lang="ts">
	import type { PageData } from './$types';
	import { Button, Input } from '$lib/services/elements';
	import * as bigintConversion from 'bigint-conversion';

	export let data: PageData;

	$: rsaPublic = '';
	$: rsaPrivate = '';
	$: pass = '';
	const handleRSAGenerate = async () => {
		const imp = await import('$lib/services/mpcWallet/services/dataEncryptorService');
		const module = new imp.RSA();
		const rsa = await module.generateRSAKeyPair();
		rsaPublic = rsa?.publicKey;
		rsaPrivate = rsa?.privateKey;
		debugger;

		await test();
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

		// rsaPublic =
		// 	'MIIBCgKCAQEAtCfOkx9FSI16OI3VRpiZTFdsYnKteJ55AIpYZtxxb6EQ+5SOiw5Om81L5DSXF2jP0AWChkyOdabOeicvlMIYheovLBWf4cR438gCcpRiwj/hHPJj71zzFEVOIgHhCkkv1lJAwF0sd+jR9LDa03cMJzKkLGsbM3wzloajAeo6Un5YHIgvG9wKt/9vGeZKHvGYWOyw0UxY4X7W4H2oKCsIQLV53907pgnVw3i5QI31b3R0rGdDEo6mgpGIebEi5TdAFOQ9MsM3B1ZLF8Ou6mopVBy3kTGln53tFwGj9xBKZHQHeBLhtfJe7FMcBPSFnI7YHllS/cTheNv9DE+YZc8hqQIDAQAB';
		// rsaPrivate =
		// 	'MIIEpQIBAAKCAQEAtCfOkx9FSI16OI3VRpiZTFdsYnKteJ55AIpYZtxxb6EQ+5SOiw5Om81L5DSXF2jP0AWChkyOdabOeicvlMIYheovLBWf4cR438gCcpRiwj/hHPJj71zzFEVOIgHhCkkv1lJAwF0sd+jR9LDa03cMJzKkLGsbM3wzloajAeo6Un5YHIgvG9wKt/9vGeZKHvGYWOyw0UxY4X7W4H2oKCsIQLV53907pgnVw3i5QI31b3R0rGdDEo6mgpGIebEi5TdAFOQ9MsM3B1ZLF8Ou6mopVBy3kTGln53tFwGj9xBKZHQHeBLhtfJe7FMcBPSFnI7YHllS/cTheNv9DE+YZc8hqQIDAQABAoIBAQCq1jDDPN0Tfu3OoVkE2AJO7XwfI0Yy4nw2MfrAl/yN8bvMBkThwpBymEyGPASnM0IVrpPmzMQu9x5Hoc8yDpj4rGlNMbhqfEhvVRhVFTdNowvSylxQCOGNcGc2QnfnrB1L7LXwdKqNjt9CXU81Rmfk59XdNTgXK4k0DbqYP0hNHl6+Sg1V7lvmF7dorFYKuiWducG9GHLKwxBalcq84NrVk/9/QWkDNiVQdCSeuCZzGM8TzU3Al8NWSLWpDiRKoP3Ir0qro7c6lX09YQE0Y/kZ/BkvAO+lNjlFum4LEI22QjItqfdywey++stkyee13XXdFLrW2f95nj8uLV4iLb/9AoGBAO80xL1q/HNc6zTO7ALV75MJ1HNGx2S+KcCsRrsA4EVa0kzVC1VGk+ZUItneurW/L7Fk4SUKeUt2pw6CqNVEq+d2NUeru1OcnD/tmM0P4tzfewI5nJs+GxPR/N3nU4nTXVs7zTotwaPQoQcL1GUwlp2ZcO9f4xT6bnFSd94KHGW3AoGBAMDNufaNxCMUU/3rWIhVDlPje0DWTPtGnU4jBSf1FYAaMczQr2M4nYgYtrEGRGiPExJGscEottCOgCVjoSOP58sL0Jh2D90hMePnj+WGwRgTP06BFVL8iT5ye/UTpN+uKrYSpGa0QbiFjOAL4iZ2J+f1aBYxVw1nF+pTxwK9W7OfAoGBANzLu3IQJ9ggg6bp/OWdLZdusmB5i6FM+mMzYdJJO7oo3Ac5e02KaQhozwaF1ZffUpmOwVccdNuYORlmt4qr6XUsIn/2X2INJBjKKonVyRURX4ytOwX87Kd948e8N9r3c6u75nJ2O9AGyiwj2jhRAiWUta7utj/t7TXC5ovYj1+/AoGBAIYDOTxP48ICUjNPj3ULse7LUpOJoW6S8aorG11ftDcbffwAHbiY1J6RlwLK+We38yij7M/3LcMfGaFjc9DVKOdwaehfP72TYisofFOs67CBSGKXxKuvDvJR/yklI1e6psNxh8Y/iuLoKThd6i6TuD85y8SJPRn6y5u76btUxVW/AoGAPG6/fE8ZVuaFPAFNrEmDR06/4B2Y6VSZW7Ef06j10NAJAxL25C17tgzrHMtcbc4nfgUF5rfKHj4SgU1J02aj6xoLYGPChwcv18YFeBXVYbOaexhIfFCoESO1iCRvL5c+xB8ufawFzlLkDd8+MRSQd+Avfkwa9hG9wrjYuXfpdi0=';

		const encrypted = await module.encrypt(byteArray, rsaPublic);
		const decrypted = await module.decrypt(encrypted, rsaPrivate);

		const decodedString = decoder.decode(decrypted);
		debugger;
	};
</script>

<div class="row mb-4">
	<div class="col-12">
		<div class="d-flex gap-2 dmaxW40">
			<Input required bind:value={pass} placeholder="Password..." />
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
</div>
