<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import { Button, Tabs, Modal, ToggleButton, Dropdown, Input, SectionReveal, SvgIcon } from '../../../services/elements';
	import PageTitle from '../../../components/PageTitle.svelte';
	import { AccountsInterface, Accounts } from '../../../components/Accounts/services';
	import { accountInformation, publicTokens } from '../../../services/utilities/stores';
	import { device } from '../../../services/utilities/general';
	import { url, goto, isActive, meta, activeRoute } from '@roxi/routify';
	import { onMount, onDestroy } from 'svelte';
	import Wizard from '../../../components/Accounts/Wizard.svelte';

	import ManageAccounts from '../../../components/Accounts/ManageAccounts.svelte';

	export let context;
	const { node } = context;

	let pageTitle = '';
	let activePath;
	let showWizard = false;
	// let openWizard = false;
	let startingType = 1;

	const handleTabNav = () => {
		$goto(activePath);
	};

	let isMounted = false;
	onMount(async () => {
		activePath = $activeRoute.leaf.node.name;
		isMounted = true;
	});

	let title = 'Manage Wallets';
	let revealAdvancedApps = false;

	const core = new Accounts();

	// const handleStartWizard = (type) => {
	// 	startingType = type;
	// 	openWizard = true;
	// };
</script>

{#if isMounted}
	<div class="bg-white shadow-ticket msn">
		<div class="row p-4">
			<div class="d-flex justify-content-between">
				<div>
					<h4 class="">Manage Wallets & Connectors</h4>
				</div>
				<div>
					<Button
						text="Add New"
						size="lg"
						className="btn-glow btn-w2"
						icon="add-plus"
						onClick={() => {
							core.showWizard();
						}} />
				</div>
			</div>
		</div>
		<div class="pb-4" class:px-4={$device.desktop}>
			<ManageAccounts />
			<!-- <slot options={{ noScroll: true, showWizard: showWizard }} /> -->
		</div>
	</div>
{/if}
