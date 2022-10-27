<script type="ts">
	import fetch from '../services/utilities/fetch';
	// import Input from './elements/Input.svelte';
	// import Dropdown from '../components/elements/Dropdown.svelte';
	// import Button from '../components/elements/Button.svelte';
	import { Input, Dropdown, Button } from '../services/elements';
	import jsonViewer from '../services/utilities/jsonViewer';

	let APIType = 'POSTJSON';
	let APIUrl = 'usersTransactionApprovalRules';
	let APIParameters = 'id=1&something=2';
	let APIres = Promise.resolve(null);
	let prettyPrint = true;
	let sAPIURL = localStorage.getItem('APIUrl') != null ? JSON.parse(localStorage.getItem('APIUrl')) : [];
	let sAPIPar = localStorage.getItem('APIParameters') != null ? JSON.parse(localStorage.getItem('APIParameters')) : [];

	// When you get more student information, you should:
	const pushToStorage = function (name = 'tempStorage', value) {
		var students = JSON.parse(localStorage.getItem(name)) || [];
		if (students.filter((e) => e.name == value).length > 0) return;
		if (students.length > 5) {
			students.pop();
		}
		students.unshift({ name: value });
		localStorage.setItem(name, JSON.stringify(students));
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
			sAPIURL = JSON.parse(localStorage.getItem('APIUrl'));
		}
		if (APIParameters != '') {
			pushToStorage('APIParameters', APIParameters);
			sAPIPar = JSON.parse(localStorage.getItem('APIParameters'));
		}
	}

	let pastAPIURL;
	let pastAPIPar;
	$: if (pastAPIURL) {
		APIUrl = pastAPIURL;
	}
	$: if (pastAPIPar) {
		APIParameters = pastAPIPar;
	}
</script>

<div class="APITester">
	<h3 style="font-size:22px; margin:10px 0 40px;">API Tester</h3>

	{#if sAPIURL.length > 0}
		<div class="row g-2 mb-3 bb-1 pb-2">
			<div class="col-2 ai-cp pt-2 text-muted">API History:</div>
			<div class="col-4">
				<select id="pastAPIURL" class="form-select mb-1 md" bind:value={pastAPIURL}>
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
			<div class="col-2" />
		</div>
	{/if}
	<h6 class="mt-4 dt mb-3">Test New API</h6>
	<div class="row g-2">
		<div class="col-2">
			<Dropdown
				className="w100"
				size="lg"
				bind:selectedValue={APIType}
				items={[
					{ text: 'POSTJSON', value: 'POSTJSON', selected: true },
					{ text: 'POST', value: 'POST' },
					{ text: 'GET', value: 'GET' },
				]}
			/>
		</div>
		<div class="col-4">
			<Input placeholder="API URL..." bind:value={APIUrl} selectAll />
		</div>
		<div class="col-4">
			<Input placeholder="API Parameters..." bind:value={APIParameters} selectAll />
			<small>Example: {String('{ "InvoiceId": 163083769 }')}</small>
		</div>
		<div class="col-2">
			<Button className="Test" text="{APIType} API" kind="primary" style="min-width:120px" onClick={() => APIPost()} />
			<Button kind="default" text="Clear" className="ml-2" onClick={() => (APIres = Promise.resolve(null))} />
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
