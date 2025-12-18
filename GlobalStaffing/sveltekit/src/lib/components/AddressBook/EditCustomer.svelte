<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import { createEventDispatcher, onMount, onDestroy } from 'svelte';
	import { Validate } from '$lib/services/utilities/validate';
	import { Customers, AddressBookInterface } from './services';
	import { Accounts } from '../Accounts/services';
	import { Payments } from '../Payments3/services';
	import { publicTokens } from '$lib/services/utilities/stores';

	export let open = false;
	export let title = 'New Customer';
	export let text = '';
	export let data;
	export const isClone = false;

	const PaymentsService = new Payments();
	const dispatch = createEventDispatcher();

	let recipient;
	let fullRecipient;
	let categories;
	let coreRecipient = new Customers();
	let coreAccounts = new Accounts();
	let id = data ? data : -1;

	let addressPattern = '';
	$: newCustomer = $AddressBookInterface.objects.income.id === -1 ? true : false;
	$: networks = [] as iNetwork[];
	$: exchangeProviders = [] as iLookupItem[];

	onMount(async () => {
		const res = await coreRecipient.loadRecipients();
		// await getNetworks();
		if (res) {
			fullRecipient = res[0];
			recipient = res[1];
			// await getAvailableExchangeProviders();
		}
	});

	onDestroy(async () => {
		await coreRecipient.clearStore();
	});

	// const getNetworks = async () => {
	// 	const resp = await PaymentsService.availableNetworks($AddressBookInterface.objects.income.toCoinCode);
	// 	if (resp) networks = resp;
	// 	console.log("networks", networks);
	// };
	// const getAvailableExchangeProviders = async () => {
	// 	if (!$AddressBookInterface.objects.income.toCoinCode || !$AddressBookInterface.objects.income.preferredNetwork) return;
	// 	const providers = await PaymentsService.availableExchangeProviders({ newProfile: false, availableExchangeProvidersInput: { toCoinCode: $AddressBookInterface.objects.income.toCoinCode, toNetwork: $AddressBookInterface.objects.income.preferredNetwork } });
	// 	console.log("providers", providers);
	// 	// if (providers) $exchangeProviders = providers.exchangeTypes;
	// };

	const saveRecipient = async () => {
		// console.log('test');
		let valid = await Validate('newCustomer');
		if (!valid) return false;
		const r = await coreRecipient.saveProfile();
		if (r) {
			open = false;
			dispatch('save');
		} else {
			alert('Error saving customer');
		}
	};

	const openBlank = (e: string | number) => {
		let url = 'https://etherscan.io/address/' + e;
		window.open(url, '_blank')?.focus();
	};

	const getPattern = async (e: string) => {
		if (e == '') return;
		let resp = await coreAccounts.availableNetworks(e);
		if (resp) addressPattern = resp[0].regex;
	};

	const setName = () => {
		if ($AddressBookInterface.objects.income.name == '') {
			const innerText = document.getElementById('recipient')?.querySelector('span')?.innerText;
			if (innerText) $AddressBookInterface.objects.income.name = innerText;
		}
	};
</script>

{#if open && recipient != undefined}
	<svelte:component this={Modal} bind:open kind="form" width={700} {title} {text} on:close={() => dispatch('close')} on:submit={() => saveRecipient()}>
		<div id="newCustomer">
			<div class="row mb-3">
				<div class="col-4 mt-2">
					<Label text="Recipient *" className="align-middle" />
				</div>
				<div class="col-8">
					<Dropdown
						id="recipient"
						required
						search
						items={recipient}
						allowProgrammaticUpdate
						bind:selectedValue={$AddressBookInterface.objects.income.addressID}
						on:select={() => setName()}
						placeholder="Recipient"
						itemsConstructor="text:name,value:id"
					/>
				</div>
			</div>
			<div class="row mb-3">
				<div class="col-4 mt-2">
					<Label text="Payee Name *" className="align-middle" />
				</div>
				<div class="col-8">
					<Input bind:value={$AddressBookInterface.objects.income.name} required placeholder="Payee Name" />
				</div>
			</div>
			<div class="row mb-3">
				<div class="col-4 mt-2">
					<Label text="Description" className="align-middle" />
				</div>
				<div class="col-8">
					<Input bind:value={$AddressBookInterface.objects.income.description} placeholder="Description" />
				</div>
			</div>
			<div class="row mb-3">
				<div class="col-4 mt-2">
					<Label text="Coin *" className="align-middle" />
				</div>
				<div class="col-8 mt-2">
					<ToggleButton
						coins
						disabled={!newCustomer}
						required
						preselectItem={false}
						items={$publicTokens}
						forceInitialRun
						itemsConstructor="text:coinCode,value:coinCode,value2:network"
						bind:selectedValue={$AddressBookInterface.objects.income.toCoinCode}
						on:select={() => {
							getPattern($AddressBookInterface.objects.income.toCoinCode);
							// getNetworks();
							// getAvailableExchangeProviders();
						}}
					/>
				</div>
			</div>
			<!-- {#if $AddressBookInterface.objects.income.toCoinCode}
				<div class="row mb-3">
					<div class="col-4 mt-2">
						<Label text="Network *" className="align-middle" />
					</div>
					<div class="col-8">
						<Dropdown
							id="network"
							required
							disabled={!$AddressBookInterface.objects.income.toCoinCode || !newCustomer}
							search
							items={networks}
							bind:selectedValue={$AddressBookInterface.objects.income.preferredNetwork}
							on:select={() => {
								getAvailableExchangeProviders();
							}}
							placeholder="Select Network"
							itemsConstructor="text:title,value:network"
						/>
					</div>
				</div>
			{/if} -->
			
			<div class="row mb-3">
				<div class="col-4 mt-2">
					<Label text="Wallet *" className="align-middle" />
				</div>
				<div class="col-8 {$AddressBookInterface.objects.income.incomingWallet !== '' ? 'flex' : ''}">
					<div class={$AddressBookInterface.objects.income.incomingWallet !== '' ? 'flex-1' : ''}>
						<Input
							disabled={!newCustomer || $AddressBookInterface.objects.income.isClone == true}
							bind:value={$AddressBookInterface.objects.income.incomingWallet}
							required
							placeholder="Wallet"
							className="col-8"
							actionIcon={$AddressBookInterface.objects.income.incomingWallet !== '' && !newCustomer ? 'eye' : null}
							actionIconTip="View"
							componentClass="fs90"
							actionIconFunction={() => {
								$AddressBookInterface.objects.income.incomingWallet !== '' && !newCustomer
									? openBlank($AddressBookInterface.objects.income.incomingWallet)
									: void 0;
							}}
						/>
					</div>
					{#if $AddressBookInterface.objects.income.incomingWallet !== '' && !newCustomer}
						<!-- <div class="px-1">
							<Button
								onClick={() => {
									openBlank($AddressBookInterface.objects.income.incomingWallet);
								}}
								icon="eye"
								size="lg"
								iconSize="s"
								kind="default" />
						</div> -->
						<div class="pr0 px-1">
							<Button icon="clipboard" size="md" iconSize="s" clipboard={$AddressBookInterface.objects.income.incomingWallet} kind="default" />
						</div>
					{/if}
				</div>
			</div>

	
		</div>
	</svelte:component>
{/if}
