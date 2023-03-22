<script lang="ts">
	import Button from './../../../../components/elements/Button.svelte';
	import type { PageData } from './$types';
	import ManageAccounts from '../../../../components/Accounts/ManageAccounts.svelte';
	import { device } from '../../../../services/utilities/general';
	import { Accounts } from '../../../../components/Accounts/services';

	export let data: PageData;

	const newAccount = () => {
		const core = new Accounts();
		core.showWizard();
	};
</script>

<div class="bg-white shadow-ticket msn">
	<div class="row p-4">
		<div class="d-flex jc-between ai-c mb-3">
			<div>
				<h4 class="">Manage Wallets & Connectors</h4>
			</div>
			<div>
				<Button text="Add New" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={newAccount} />
			</div>
		</div>
	</div>
	<div class="pb-4" class:px-4={$device.desktop}>
		<ManageAccounts />
	</div>
</div>
