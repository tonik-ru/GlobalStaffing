<script lang="ts">
	import { ApprovalRequestInterface, ApprovalRequestNote } from './services';
	import { onMount, onDestroy } from 'svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Input from '$lib/components/elements/Input.svelte';

	const core = new ApprovalRequestNote();
	onMount(() => {});
	onDestroy(async () => {
		await core.clear();
	});

</script>

{#if $ApprovalRequestInterface.open}
	<Modal
		title="Request Details"
		bind:open={$ApprovalRequestInterface.open}
		actionText="Submit Note"
		closeButtonText="Skip"
		on:submit={() => core.saveTransactionApproval()}
		kind="crystal"
		width={450}
	>
		<div class="d-flex w100 ai-c">
			<span class="flex-1 w100 fs100 mb-3">This action requires administrator approval. Optionally you can provide a note for the approver to help identify your request.</span>
		</div>
		<Input label="Additional Approval Note" placeholder="Optional request note..." bind:value={$ApprovalRequestInterface.userNote} />
	</Modal>
{/if}
