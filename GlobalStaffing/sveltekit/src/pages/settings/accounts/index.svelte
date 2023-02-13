<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import { Button } from '../../../services/elements';
	import { Accounts } from '../../../components/Accounts/services';
	import { device } from '../../../services/utilities/general';
	import { activeRoute } from '@roxi/routify';
	import { onMount } from 'svelte';
	import ManageAccounts from '../../../components/Accounts/ManageAccounts.svelte';

	export let context;
	const { node } = context,
		core = new Accounts();

	let activePath,
		isMounted = false;

	onMount(async () => {
		activePath = $activeRoute.leaf.node.name;
		isMounted = true;
	});

	// const handleStartWizard = (type) => {
	// 	startingType = type;
	// 	openWizard = true;
	// };
</script>

{#if isMounted}
	<div class="bg-white shadow-ticket msn">
		<div class="row p-4">
			<div class="d-flex jc-between">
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
						}}
					/>
				</div>
			</div>
		</div>
		<div class="pb-4" class:px-4={$device.desktop}>
			<ManageAccounts />
			<!-- <slot options={{ noScroll: true, showWizard: showWizard }} /> -->
		</div>
	</div>
{/if}
