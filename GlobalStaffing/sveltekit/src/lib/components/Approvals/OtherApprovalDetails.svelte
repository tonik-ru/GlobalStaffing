<script lang="ts">
    import { pendingApprovalDetailsInterface } from "./services";
    import { onMount } from "svelte";
    import Modal from "$elements/Modal.svelte";
    
</script>

{#if $pendingApprovalDetailsInterface.open}
    <Modal bind:open={$pendingApprovalDetailsInterface.open} title="Other Approval Details">
        <div class="d-flex flex-column">
            <div class="d-flex flex-row">
                <div class="d-flex flex-column">
                    <h7>Feature Unavailable</h7>
                </div>
            </div>
        </div>
    </Modal>
{/if}