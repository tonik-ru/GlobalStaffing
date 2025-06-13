<script lang="ts">
	import type { PageData } from './$types';
	import ActiveInvestments from '$lib/components/Investments/ActiveInvestments.svelte';
	import { InvestmentsUIStore, InvestmentsUIData } from '$lib/components/Investments/services';
	import { accounts } from '$services/utilities/stores';
	import Modal from '$components/elements/Modal.svelte';
	import Input from '$components/elements/Input.svelte';
	import Dropdown from '$components/elements/Dropdown.svelte';

	export let data: PageData;
	const investmentsUIData = new InvestmentsUIData();
</script>

<ActiveInvestments />

<!-- {#if $InvestmentsUIStore.newInvestment.open}
	<Modal bind:open={$InvestmentsUIStore.newInvestment.open} kind="crystal" title="New Investment" width={800} actionText="Confirm">
		<div class="row g-3">
			<div class="col-12">
				<Dropdown label="Investment Type" placeholder="Select Investment Type" items={investmentsUIData.investmentTypes} bind:selectedValue={$InvestmentsUIStore.newInvestment.type} required />
			</div>
			{#if $InvestmentsUIStore.newInvestment.type}
				<div class="col-12">
					<Dropdown
						label="Source Wallet"
						placeholder="Select Source Wallet"
						search
						accounts={$accounts.filter((account) => account.balanceFiat > 0)}
						bind:selectedValue={$InvestmentsUIStore.newInvestment.sourceID}
						required
					/>
				</div>
				<div class="col-12">
					<Input format="currency" label="Amount to Invest" placeholder="Enter the amount you want to invest" required />
				</div>
			{/if}
		</div>
	</Modal>
{/if} -->
