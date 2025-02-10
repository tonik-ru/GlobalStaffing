<script lang="ts">
    import type { PageData } from './$types';

    export let data: PageData;

    $: findMatchApproval = () => {
		let approvalAvailable = false;
		const combineApprovals = [...$AnnouncementsInterface.approvals.data, ...$AnnouncementsInterface.mpcSignatures.data];
		if (combineApprovals.length && combineApprovals.find((i) => i.transactionID == $PaymentsInterface.objects.transactionConfirmationData.transactionID)) {
			approvalAvailable = true;
		}
		console.log('%csrclibcomponentsPaymentsWizard.svelte:147 approvalAvailable', 'color: #007acc;', approvalAvailable);
		return approvalAvailable;
	};
</script>

{#if $PaymentsInterface.ui.transactionSuccess}
				{#key $AnnouncementsInterface.approvals.states.key}
					{#if findMatchApproval()}
						<div in:fly|global={{ y: 50, duration: 400, delay: 500 }} class="approvalNotice w100 {$device.desktop ? '' : 'px-3'}">
							<div
								class="d-flex w100 flex-row tn_msg b-r c-p ai-c jc-c mt-4"
								on:click={() => {
									$AnnouncementsInterface.approvals.states.transactionID = $PaymentsInterface.objects.transactionConfirmationData.transactionID;
									$AnnouncementsInterface.approvals.states.modalOpen = true;
								}}
								role="button"
								tabindex="0"
								on:keyup={(e) => {
									if (e.key === 'Enter') {
										$AnnouncementsInterface.approvals.states.transactionID = $PaymentsInterface.objects.transactionConfirmationData.transactionID;
										$AnnouncementsInterface.approvals.states.modalOpen = true;
									}
								}}
							>
								<span class="d-flex gap-2 t-6"
									>Approve Pending Transactions
									<!-- <span class="d-flex bg-warning bg-warning-text p-2 br-100 fs80 lh-1 ai-c jc-c" style="width:20px; height:20px;">{$AnnouncementsInterface.approvals.data.length + $AnnouncementsInterface.mpcSignatures.data.length}</span> -->
								</span>
							</div>
						</div>
					{/if}
				{/key}
			{/if}