<script lang="ts">
    import _ from '../../services/utilities/languages';
    import {Modal, Button, Label, SvgIcon} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';
		import { InvoicesInterface } from './services';

		export let open = false;
    export let title = `Invoice ${$InvoicesInterface.states.invoiceID > -1 ? 'Updated' : 'Created'} Successfully.`;
    export let text = "";
    // export let data=[];

    const dispatch = createEventDispatcher();
    
    //selectedCompany = company["id"]
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} width="600" kind="success" text={text} on:close={()=> dispatch("close")}>
    <!-- {#each data["invoice"]["paymentMethods"] as method,i}
				{#if method["walletAddress"]}
					{#if i == 0}
						<div class="row mt-5 mb-2">
							<div class="col-12">
								<Label text="{_.GetLabel("PayAddr")}"/>
							</div>
						</div>
					{/if}
					<div class="row mb-2 pb-1 g-2 bb-lightgrey">
						<div class="col-2 pe-3">
							<SvgIcon coinCode={method["coinCode"]} size="xs" />
						</div>
						<div class="col-9 justify-content-center align-self-center ps-2">
							<span class="walletAddress t-6 fs80 nowrap lh-1">{method["walletAddress"]}</span>
						</div>
						<div class="col-1">
							<Button icon="clipboard" size="sm" kind="default" clipboard={method["walletAddress"]} />
						</div>
					</div>
				{/if}
			{/each} -->
</svelte:component>
{/if}