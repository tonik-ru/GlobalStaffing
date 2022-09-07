<!-- routify:meta wide=true -->
<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, Tabs, Modal, ToggleButton, Dropdown, Input, SectionReveal, SvgIcon } from './../../services/elements';
	import PageTitle from '../../components/PageTitle.svelte';
	// import WalletsTab from '../../components/Accounts/Tabs/WalletsTab.svelte';
	// import AddressesTab from '../../components/Accounts/Tabs/AddressesTab.svelte';
	// import AppsTab from '../../components/Accounts/Tabs/AppsTab.svelte';
	// import CardsTab from '../../components/Accounts/Tabs/CardsTab.svelte';
	// import BanksTab from '../../components/Accounts/Tabs/BanksTab.svelte';
	import { AccountsInterface, Accounts } from '../../components/Accounts/services';
	import { accountInformation, publicTokens } from '../../services/utilities/stores';
	import { device } from '../../services/utilities/general';
    import { url,goto, isActive, meta, activeRoute  } from '@roxi/routify';
	import { onMount, onDestroy } from 'svelte';
    export let context
    const {node} = context
	// let activeComponent = 'Wallets';
    console.log($activeRoute)
    let activeComponent = 'Wallets';  // $activeRoute.fragments.pop().node.name
    let activePath;
    const handleTabNav = () => {
        $goto(activePath)
    }

	onMount(async () => {
		// console.log($activeRoute)
		activeComponent = $activeRoute.fragments.pop().node.name;
	});

	let title = 'Manage Wallets';
	let revealAdvancedApps = false;

	let success = false;
	let text = '';

	const core = new Accounts();

	const handleClose = async (e = true) => {
		text = '';
		success = false;
		// await core.close();
		await core.resetWizard();
		// if (e == true) {
		await core.getApps();
		// }
	};

	const saveApp = async () => {
		$AccountsInterface.account.type = 5;
		// await core.create();
		let result = await core.saveApp($AccountsInterface.account);
		if (result) {
			success = true;
			text = '';
		}
	};
</script>
<PageTitle type={'all'} title={'Manage ' + activeComponent}>
	<svelte:fragment slot="button">
		{#if activeComponent == 'Apps'}
			<Button text="Add App" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => core.appsAddPopup()} />
		{:else if activeComponent == 'Debit Cards'}
			<!-- <Button text="Link New Debit Card" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => console.log('ee')} /> -->
		{:else if activeComponent == 'Banks'}
			<Button text="Add Bank" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => console.log('ee')} />
		{/if}
	</svelte:fragment>
	<svelte:fragment slot="tabs">
		<Tabs
			full={false}
			tabs={[
				{ title: 'Wallets', path:"./wallets", name: 'Wallets' },
				{ title: 'Wallet Addresses', path: "./addresses", name: 'Wallet Addresses' },
				{ title: 'Apps', name: 'Apps', path: "./apps" },
				{ title: 'Debit Cards', name: 'Debit Cards', path: "./cards" },
				{ title: 'Banks', name: 'Banks', path: "./banks" },
			]}
			bind:activeComponent
            bind:activePath
            on:select={handleTabNav} />
	</svelte:fragment>
</PageTitle>

<slot/>
{#if success}
	<Modal
		open={success}
		kind={success ? 'success' : 'error'}
		title={text}
		on:close={() => {
			success ? handleClose(true) : null;
		}} />
{/if}

{#if $AccountsInterface.states.appAdd}
<Modal
	title="New"
	kind="crystal"
	open={$AccountsInterface.states.appAdd}
	actionText="Complete"
	width={600}
	centerAlign={false}
	hideSubTitle={!$device.desktop}
	on:submit={() => saveApp()}
	on:open={() => core.init()}
	on:close={() => {
		handleClose(false);
	}}>
	<div slot="subtitle" class="mt-2 d-flex w100 flex-column">
		<div class="d-flex i-vc justify-content-center gap-1">
			<div class="d-flex i-vc justify-content-center gap-3">
				<SvgIcon icon="/nopack/bill-animated" size={80} />
				<div>
					<h5>New API Connector</h5>
				</div>
			</div>
		</div>
	</div>
	<div>
		<div class="fg mb-3 row mb-2">
			<div class="col-12">
				<ToggleButton
					bind:selectedValue={$AccountsInterface.account.exchangeID}
					className="mt-3"
					on:select={() => {
						core.handleType(true);
						revealAdvancedApps = false;
					}}
					items={$AccountsInterface.ui.apiConnectors} />
			</div>
		</div>

		{#if $AccountsInterface.account.exchangeID}
			{#if $AccountsInterface.objects.proxyList.length > 0}
				<div class="fg mb-3 row">
					<div class="col-12">
						<Dropdown
							label="Proxy"
							items={$AccountsInterface.objects.proxyList}
							forceDefault={[{ name: 'Default', id: 0 }]}
							itemsConstructor="text:name,value:id"
							bind:selectedValue={$AccountsInterface.account.proxyID}
							on:select={() => core.extractProxyName($AccountsInterface.account.proxyID, $AccountsInterface.objects.proxyList)} />
					</div>
				</div>
			{/if}
			<div class="fg mb-3 row">
				<div class="col-12">
					<Input label="API Key" required bind:value={$AccountsInterface.account.apiKey} onInput={() => core.handleAPIInput()} />
				</div>
			</div>
			<div class="fg mb-3 row">
				<div class="col-12">
					<Input label="Secret Key:" bind:value={$AccountsInterface.account.secretKey} onInput={() => core.handleAPIInput()} required />
				</div>
			</div>

			{#if $AccountsInterface.objects.bankAccounts.length > 0}
				<div class="fg mb-3 row">
					<div class="col-12">
						<Dropdown
							label="Bank Account"
							items={$AccountsInterface.objects.bankAccounts}
							itemsConstructor="text:Value,value:ID"
							bind:selectedValue={$AccountsInterface.account.bankID} />
					</div>
				</div>
			{/if}
			<div class="fg mb-3 row">
				<div class="col-12">
					<Input label="Connector Name" bind:value={$AccountsInterface.account.name} required />
				</div>
			</div>

			<div class="fg mb-3 row">
				<SectionReveal bind:reveal={revealAdvancedApps}>
					{#if $accountInformation.isSuperUser}
						<div class="col-12 mb-3">
							<Dropdown label="Coin Exchange" items={$AccountsInterface.objects.coinExchanges} bind:selectedValue={$AccountsInterface.account.lockedType} />
						</div>
					{/if}

					<div class="col-12">
						<Input label="Tag" bind:value={$AccountsInterface.account.tag} />
					</div>
				</SectionReveal>
			</div>
		{/if}
	</div>
</Modal>
{/if}
