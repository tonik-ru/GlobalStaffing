<script lang="ts">
	import { eApprovalType } from '$lib/services/misc/types';
	import _ from '$lib/services/utilities/languages';
	import { Modal, Grid, Input, Dropdown, Button, Label, ToggleButton, Device, Context } from '$lib/services/elements';
	import { createEventDispatcher, onMount, onDestroy } from 'svelte';
	import { Approvals, AnnouncementsInterface } from './services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { device } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';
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

	// const approve = async (e: any, id: string) => {
	// 	await core.approve(e, id);
	// };

	// const approveAll = async (e: any) => {
	// 	for (var i = 0; i < e.length; i++) {
	// 		await core.approve(1, e[i].transactionID, true);
	// 	}
	// };
</script>

{#if $AnnouncementsInterface.approvals.states.modalOpen && ($AnnouncementsInterface.approvals.data.length || $AnnouncementsInterface.mpcSignatures.data.length)}
	<!-- on:close={() => core.handleCloseModal()} -->
	<svelte:component
		this={Modal}
		kind="crystal"
		hidePrimaryButton
		titleClass={'jc-c'}
		open={$AnnouncementsInterface.approvals.states.modalOpen}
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
					{#each $AnnouncementsInterface.mpcSignatures.data as approval}
						<ApprovalTicket {approval} {core} />
					{/each}
					{#each $AnnouncementsInterface.approvals.data as approval}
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
