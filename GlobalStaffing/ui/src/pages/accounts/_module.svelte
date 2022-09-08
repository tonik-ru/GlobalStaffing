<!-- routify:meta wide=true -->
<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, Tabs, Modal, ToggleButton, Dropdown, Input, SectionReveal, SvgIcon } from './../../services/elements';
	import PageTitle from '../../components/PageTitle.svelte';
	import { AccountsInterface, Accounts } from '../../components/Accounts/services';
	import { accountInformation, publicTokens } from '../../services/utilities/stores';
	import { device } from '../../services/utilities/general';
    import { url,goto, isActive, meta, activeRoute  } from '@roxi/routify';
	import { onMount, onDestroy } from 'svelte';
	import Wizard from '../../components/Accounts/Wizard.svelte';

    export let context
    const {node} = context

	let pageTitle = ""
    let activePath;
	let openWizard = false;
	let startingType = 1;

    const handleTabNav = () => {
        $goto(activePath)
    }

	let isMounted = false;
	onMount(async () => {
		activePath = $activeRoute.leaf.node.name;
		isMounted = true;
	});

	let title = 'Manage Wallets';
	let revealAdvancedApps = false;

	const core = new Accounts();

	const handleStartWizard = type => {
		startingType = type;
		openWizard = true;
	}

	const handleClose = async () => {
		await core.getApps();
	};

	// const saveApp = async () => {
	// 	$AccountsInterface.account.type = 5;
	// 	// await core.create();
	// 	let result = await core.saveApp($AccountsInterface.account);
	// 	if (result) {
	// 		success = true;
	// 		text = '';
	// 	}
	// };
</script>

{#if isMounted}
	<PageTitle type={'all'} title={'Manage ' + pageTitle}>
		<svelte:fragment slot="button">
			{#if pageTitle == 'Wallets' || pageTitle == "Wallet Addresses"}
				<Button text="Add Wallet" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => handleStartWizard(1)} />
			{:else if pageTitle == 'Apps'}
				<Button text="Add App" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => handleStartWizard(5)} />
			{:else if pageTitle == 'Debit Cards'}
				<!-- <Button text="Link New Debit Card" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => console.log('ee')} /> -->
			{:else if pageTitle == 'Banks'}
				<Button text="Add Bank" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => handleStartWizard(4)} />
			{/if}
		</svelte:fragment>
		<svelte:fragment slot="tabs">
			<Tabs
				full={false}
				preselect
				tabs={[
					{ title: 'Wallets', path:"./wallets", pageTitle: 'Wallets' },
					{ title: 'Wallet Addresses', path: "./addresses", pageTitle: 'Wallet Addresses' },
					{ title: 'Apps', pageTitle: 'Apps', path: "./apps" },
					{ title: 'Debit Cards', pageTitle: 'Debit Cards', path: "./cards" },
					{ title: 'Banks', pageTitle: 'Banks', path: "./banks" },
				]}
				bind:title={pageTitle}
				bind:activePath
				on:select={handleTabNav} />
		</svelte:fragment>
	</PageTitle>

	<slot options={{noScroll: true}} />
{/if}

{#if openWizard}
	<Wizard
		reinitAccountsOnDestroy={false}
		onMountURLParameter={null}
		onDestroyURLParameter={null}
		bind:open={openWizard}
		on:close={handleClose}
		bind:startingType={startingType} />
{/if}

<!-- {#if success}
	<Modal
		open={success}
		kind={success ? 'success' : 'error'}
		title={text}
		on:close={() => {
			success ? handleClose(true) : null;
		}} />
{/if} -->

<!-- {#if $AccountsInterface.states.appAdd}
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
{/if} -->
