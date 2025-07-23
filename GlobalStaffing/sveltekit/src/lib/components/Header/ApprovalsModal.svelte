<script lang="ts">
	import { eApprovalType } from '$lib/services/misc/types';
	import _ from '$lib/services/utilities/languages';
	import { Modal } from '$lib/services/elements';
	import { onMount, onDestroy } from 'svelte';
	import { Approvals, AnnouncementsInterface } from './services';
	import { device } from '$lib/services/utilities/general';
	import ApprovalTicket from '$lib/components/Header/elements/ApprovalTicket.svelte';

	export let open = false;
	export let title = 'Transactions Approval';
	export let data = undefined;
	export let text = '';

	let core = new Approvals();

	onDestroy(async () => {});

	onMount(async () => {
		await core.getApprovals(false, eApprovalType.Admin);
	});

	$: mpcApprovals = !$AnnouncementsInterface.approvals.states.transactionID
		? $AnnouncementsInterface.mpcSignatures.data
		: ($AnnouncementsInterface.mpcSignatures.data.filter((i) => i.transactionID == $AnnouncementsInterface.approvals.states.transactionID) ?? $AnnouncementsInterface.mpcSignatures.data);
	$: otherApprovals = !$AnnouncementsInterface.approvals.states.transactionID
		? $AnnouncementsInterface.approvals.data
		: ($AnnouncementsInterface.approvals.data.filter((i) => i.transactionID == $AnnouncementsInterface.approvals.states.transactionID) ?? $AnnouncementsInterface.approvals.data);
</script>

{#if $AnnouncementsInterface.approvals.states.modalOpen && ($AnnouncementsInterface.approvals.data.length || $AnnouncementsInterface.mpcSignatures.data.length)}
	<svelte:component
		this={Modal}
		kind="crystal"
		hidePrimaryButton
		titleClass={'jc-c'}
		bind:open={$AnnouncementsInterface.approvals.states.modalOpen}
		width={950}
		contentClass="bg-none shadow_n p-0"
		{title}
		{text}
	>
		<div slot="subtitle" class="w100 {$device.mobile ? 'd-none' : ''}">
			<div class="d-flex w100 flex-row gap-1 flex-column flex-lg-row">
				<div class="d-flex ai-c jc-between gap-1 w100">
					<div class="d-flex ai-c jc-c gap-4 flex-column flex-lg-row w100 p-4 p-lg-0">
						<div class="mw100 gap-1">
							<h5 class="mb-1">{title}</h5>
						</div>
					</div>
				</div>
			</div>
		</div>
		<div id="Approvals" class="db dmaxW50 W100 mx-auto">
			<div class="d-flex gap-2 flex-column flex-1">
				{#key $AnnouncementsInterface.approvals.states.key}
					{#each mpcApprovals as approval}
						<ApprovalTicket {approval} {core} />
					{/each}
					{#each otherApprovals as approval}
						<ApprovalTicket {approval} {core} />
					{/each}
				{/key}
			</div>
		</div>
	</svelte:component>
{/if}

<style>
	.va-middle {
		vertical-align: middle !important;
	}
</style>
