<script lang="ts">
import { onMount } from "svelte";
import { PaymentsInterface, Payments } from "./services";

import Label from "$elements/Label.svelte";
import TicketsGroup from "$elements/TicketsGroup.svelte";
import Destination from "./Components/Destination.svelte";
import SvgIcon from "$elements/SvgIcon.svelte";
import Button from "$elements/Button.svelte";
const payments = new Payments();
let isMounted = false;

onMount(() => {
    isMounted = true;
});

</script>

{#if isMounted}
    <h6 class="d-flex flex-row gap-2 ai-s mb-4 mt-1"><SvgIcon icon="outline/users" size={18} /><span class="text-break p-r lh-sm" style="margin-left:2px; ">{$PaymentsInterface.recipient.name}</span></h6>

    <div class="d-flex flex-row gap-2 ai-c mb-2 mt-2 jc-between">
        <h7 class="fs90 lh-sm">Available Destinations</h7>
        <Button kind="primary" icon="add-plus" iconAlign="right" size="sm" iconSize={12} text="Add Destination" className="fs80 t-6" />
    </div>
    {#if $PaymentsInterface.recipient && Array.isArray($PaymentsInterface.recipient.profilesFull)}
        <TicketsGroup
            className="d-flex flex-column gap-2 ns"
        >
            {#each $PaymentsInterface.recipient.profilesFull as profile}
                <Destination
                    selectable={false}
                    bind:recipient={$PaymentsInterface.recipient}
                    bind:profile
                    disabled={!profile.active}
                    editProfileFunction={() => payments.wizardEditProfile(profile.id)}
                    removeProfileFunction={() => payments.wizardRemoveProfile(profile)}
                    archiveProfileFunction={() => payments.wizardArchiveProfile(profile)}
                />
            {/each}
        </TicketsGroup>
    {/if}
{/if}