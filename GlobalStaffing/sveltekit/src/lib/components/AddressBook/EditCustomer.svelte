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
	import { publicTokensConsolidated } from '$lib/services/utilities/stores';

	import { Accounts } from '../Accounts/services';

	export let open = false;
	export let title = 'New Customer';
	export let text = '';
	export let data;
	export const isClone = false;

	const dispatch = createEventDispatcher();

	let recipient;
	let fullRecipient;
	let categories;
	let coreRecipient = new Customers();
	let coreAccounts = new Accounts();
	let id = data ? data : -1;

	let addressPattern = '';

	onMount(async () => {
		const res = await coreRecipient.loadRecipients();
		if (res) {
			fullRecipient = res[0];
			recipient = res[1];
		}
	});

	onDestroy(async () => {
		await coreRecipient.clearStore();
	});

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
	<svelte:component this={Modal} bind:open kind="form" width={600} {title} {text} on:close={() => dispatch('close')} on:submit={() => saveRecipient()}>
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
			{#if $AddressBookInterface.objects.income.id == -1 && !$AddressBookInterface.objects.income.isClone}
				<div class="row mb-3">
					<div class="col-4 mt-2">
						<Label text="Coin *" className="align-middle" />
					</div>
					<div class="col-8 mt-2">
						<ToggleButton
							coins
							disabled={$AddressBookInterface.objects.income.id !== -1}
							required
							preselectItem={false}
							items={$publicTokensConsolidated}
							forceInitialRun
							itemsConstructor="text:coinCode,value:coinCode,value2:network"
							bind:selectedValue={$AddressBookInterface.objects.income.toCoinCode}
							on:select={() => getPattern($AddressBookInterface.objects.income.toCoinCode)}
						/>
					</div>
				</div>
			{/if}
			{#if $AddressBookInterface.objects.income.toCoinCode !== '' || $AddressBookInterface.objects.income.id !== -1}
				<div class="row mb-3">
					<div class="col-4 mt-2">
						<Label text="Wallet *" className="align-middle" />
					</div>
					<div class="col-8 {$AddressBookInterface.objects.income.incomingWallet !== '' ? 'd-flex' : ''}">
						<div class={$AddressBookInterface.objects.income.incomingWallet !== '' ? 'flex-1' : ''}>
							<Input
								disabled={$AddressBookInterface.objects.income.id !== -1 || $AddressBookInterface.objects.income.isClone == true}
								bind:value={$AddressBookInterface.objects.income.incomingWallet}
								required
								placeholder="Wallet"
								className="col-8"
								actionIcon={$AddressBookInterface.objects.income.incomingWallet !== '' && $AddressBookInterface.objects.income.id !== -1 ? 'eye' : null}
								actionIconTip="View"
								actionIconFunction={() => {
									$AddressBookInterface.objects.income.incomingWallet !== '' && $AddressBookInterface.objects.income.id !== -1
										? openBlank($AddressBookInterface.objects.income.incomingWallet)
										: void 0;
								}}
							/>
						</div>
						{#if $AddressBookInterface.objects.income.incomingWallet !== '' && $AddressBookInterface.objects.income.id !== -1}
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
							<div class="px-1 pr0">
								<Button icon="clipboard" size="lg" iconSize="s" clipboard={$AddressBookInterface.objects.income.incomingWallet} kind="default" />
							</div>
						{/if}
					</div>
				</div>
			{/if}
		</div>
	</svelte:component>
{/if}
