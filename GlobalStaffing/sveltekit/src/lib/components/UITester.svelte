<script lang="ts">
	import fetch from '$lib/services/utilities/fetch';
	import Input from '$lib/components/elements/Input.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import jsonViewer from '$lib/services/utilities/jsonViewer';

	let APIType = 'POSTJSON';
	let APIUrl = 'usersTransactionApprovalRules';
	let APIParameters = 'id=1&something=2';
	let APIres = Promise.resolve(null);
	let prettyPrint = true;
	const localStorageAPIUrl = localStorage.getItem('APIUrl');
	const localStorageAPIParameters = localStorage.getItem('APIParameters');
	let sAPIURL: any[] = [];
	let sAPIPar: any[] = [];
	if (localStorageAPIUrl) {
		sAPIURL = JSON.parse(localStorageAPIUrl);
	}
	if (localStorageAPIParameters) {
		sAPIPar = JSON.parse(localStorageAPIParameters);
	}

	// When you get more student information, you should:
	const pushToStorage = function (name = 'tempStorage', value: string) {
		const localStorageName = localStorage.getItem(name);
		if (localStorageName) {
			var students = JSON.parse(localStorageName) || [];
			if (students.filter((e: { name: string }) => e.name == value).length > 0) return;
			if (students.length > 5) {
				students.pop();
			}
			students.unshift({ name: value });
			localStorage.setItem(name, JSON.stringify(students));
		}
	};

	async function APIPost() {
		if (APIType == 'POSTJSON') {
			let object = JSON.parse(APIParameters);
			fetch.POSTJSON(APIUrl, object).then((res) => {
				APIres = res.json();
			});
		} else if (APIType == 'POST') {
			fetch.POST(APIUrl, APIParameters).then((res) => {
				APIres = res.json();
			});
		} else {
			fetch.GET(APIUrl).then((res) => {
				APIres = res.json();
			});
		}
		if (APIUrl != '') {
			pushToStorage('APIUrl', APIUrl);
			const localStorageAPIUrl = localStorage.getItem('APIUrl');
			if (localStorageAPIUrl) sAPIURL = JSON.parse(localStorageAPIUrl);
		}
		if (APIParameters != '') {
			pushToStorage('APIParameters', APIParameters);
			const localStorageAPIParameters = localStorage.getItem('APIParameters');
			if (localStorageAPIParameters) sAPIPar = JSON.parse(localStorageAPIParameters);
		}
	}

	let pastAPIURL: string;
	let pastAPIPar: string;
	let instructions = '';
	let copied = false;
	$: if (pastAPIURL) {
		APIUrl = pastAPIURL;
	}
	$: if (pastAPIPar) {
		APIParameters = pastAPIPar;
	}

	const handleClipboard = () => {
		let code = '';
		if (instructions) {
			code += 'Instructions: ' + instructions + '\n';
		}
		code += 'Type: ' + APIType + '\n';
		code += 'API Name: ' + APIUrl + '\n';
		code += 'Payload: ' + APIParameters;
		navigator.clipboard.writeText(code);
		copied = true;
		setTimeout(() => {
			copied = false;
		}, 2500);
	};
</script>

<div class="APITester">
	<h3 style="font-size:22px; margin:10px 0 40px;">API Tester</h3>

	{#if sAPIURL.length > 0}
		<div class="row g-2 bb-1 mb-3 pb-2">
			<div class="ai-cp text-muted col-2 pt-2">API History:</div>
			<div class="col-3">
				<select id="pastAPIURL" class="form-select md mb-1" bind:value={pastAPIURL}>
					{#each sAPIURL as item}
						<option value={item['name']}>{item['name'].substring(0, 80)}</option>
					{/each}
				</select>
			</div>
			<div class="col-4">
				<select id="pastAPIPar" class="form-select mb-1" bind:value={pastAPIPar}>
					{#each sAPIPar as item}
						<option value={item['name']}>{item['name'].substring(0, 80)}</option>
					{/each}
				</select>
			</div>
			<div class="col-3" />
		</div>
	{/if}

	<div class="mt-2 mb-2 flex flex-row items-center">
		<h6 class="dt mt-4 mb-3">Test New API</h6>
		<div class="ss relative ms-auto flex gap-2 bg-white p-2">
			<input placeholder="Instructions / description" class="form-control sm" bind:value={instructions} style="min-width:250px" />
			<Button kind="default" text="Clipboard" size="sm" className="btn-w1" onClick={handleClipboard} />
			{#if copied}
				<SvgIcon icon="check" className="text-success" size={18} wrapperClass="absolute" text="Copied" wrapperStyle="top:-15px; right:0" />
			{/if}
		</div>
	</div>

	<div class="row g-2">
		<div class="col-2">
			<Dropdown
				className="!w-full"
				size="lg"
				bind:selectedValue={APIType}
				items={[
					{ text: 'POSTJSON', value: 'POSTJSON', selected: true },
					{ text: 'POST', value: 'POST' },
					{ text: 'GET', value: 'GET' }
				]}
			/>
		</div>
		<div class="col-3">
			<Input placeholder="API name" bind:value={APIUrl} selectAll />
		</div>
		<div class="col-4">
			<Input placeholder="API payload" bind:value={APIParameters} selectAll />
			<small>Example: {String('{ "InvoiceId": 163083769 }')}</small>
		</div>
		<div class="col-3 flex text-right">
			<Button className="Test flex-1" text="{APIType} API" kind="primary" onClick={() => APIPost()} />
			<Button kind="default" text="Clear" className="flex-1" onClick={() => (APIres = Promise.resolve(null))} />
		</div>
	</div>

	{#await APIres}
		Waiting...
	{:then data}
		{#if data != null}
			<div class="APIRes">
				<span class="dt p5">
					Pretty Print: <input type="checkbox" bind:checked={prettyPrint} />
				</span>
				<pre id="json" style="white-space:normal;">
                {#if prettyPrint}
						{@html jsonViewer(data, true)}
					{:else}
						{JSON.stringify(data)}
					{/if}
            </pre>
			</div>
		{/if}
	{/await}
</div>

<style>
	.APIRes {
		font-size: 15px;
		padding: 15px;
	}
</style>
