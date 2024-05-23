<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Modal, Grid, Input, Dropdown, Button, Label, ToggleButton, Device, Context } from '$lib/services/elements';
	import { createEventDispatcher, onMount, onDestroy } from 'svelte';
	import { Approvals, ApprovalsInterface } from './services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { device } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';

	export let open = false;
	export let title = 'Transactions Approval';
	export let data = undefined;
	export let text = '';

	let core = new Approvals();

	onDestroy(async () => {});

	onMount(async () => {
		$ApprovalsInterface.data = await core.getApprovals();
	});

	const rowActions = (event: any, show: boolean) => {
		let target;
		if (event) {
			target = event.target.querySelector('.opacity0');
		}
		if (target) {
			show ? target.classList.add('opacity1') : target.classList.remove('opacity1');
		}
	};

	const approve = async (e: any, id: string) => {
		await core.approve(e, id);
	};

	const approveAll = async (e: any) => {
		for (var i = 0; i < e.length; i++) {
			await core.approve(1, e[i].transactionID, true);
		}
	};

</script>

{#if $ApprovalsInterface.states.modalOpen && $ApprovalsInterface.data.length}
	<svelte:component
		this={Modal}
		kind="crystal"
		actionText="Approve All ({$ApprovalsInterface.data.length})"
		hidePrimaryButton={$ApprovalsInterface.data.length <= 1 ? true : false}
		titleClass={'jc-c'}
		open={$ApprovalsInterface.states.modalOpen}
		width={950}
		contentClass="bg-none shadow_n p-0"
		{title}
		{text}
		on:close={() => core.handleCloseModal()}
		on:submit={() => approveAll($ApprovalsInterface.data)}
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
				<div class="d-flex gap-2 flex-column flex-1 ">
					{#key $ApprovalsInterface.states.key}
						{#each $ApprovalsInterface.data as approval}
							<div class="d-flex flex-column bg-white shadow_m p-4 b-r">

								<div class="d-flex flex-row">
									<div class="d-flex flex-column"> 

										<div class="d-flex flex-column mb-2">
											<span class="fs110 t-6">{approval.customer}</span>
											<span>{approval.detail}</span>
										</div>
				
										<div class="fs90">
											<span>{approval.type}</span>
										</div>
										<div class="fs80 d-flex gap-2 ai-c jc-s">
											<span>ID: {approval.transactionID}</span>
											<span>By: {approval.triggerBy}</span>
										</div>
			
									</div>
			
			
									<div class="fs130 t-6 mt-1 ms-auto">
										{FormatString.Currency(approval.amountFiat, { forceCrypto:false})}
									</div>
								</div>


								<div class="d-flex gap-0 ai-c mw100 flex-row mt-3">
									<Button
										text="Approve"
										icon="check-black"
										size="sm"
										className="w100 btr0 bbr0"
										onClick={() => approve(1, approval.transactionID)}
									/>
									<Button text="Reject" iconSize={14} iconClass="text-danger" icon="close" size="sm" kind="default" className="w100 btl0 bbl0" onClick={() => approve(0, approval.transactionID)} />
								</div>
						</div>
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
