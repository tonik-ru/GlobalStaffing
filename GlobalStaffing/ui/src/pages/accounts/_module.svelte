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
		switch (pageTitle) {
			case 'Wallets' : await core.getAccounts(); break;
			case "Wallet Addresses" : await core.getWallets(); break;
			case 'Apps' : await core.getApps(); break;
			case 'Debit Cards' : await core.getCards(); break;
			case 'Banks' : await core.getBanks(); break;
		}
		
		
	};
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
		bind:startingType={startingType} 
		showTabs={false} />
{/if}
