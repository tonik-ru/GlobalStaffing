<script lang="ts">
    import { Modal, Ticket, SvgIcon, Button, Input, Label, Note } from "$lib/services/elements";
    import { MPCKeysExportInterface, MPCKeysGetAllStored } from "./services";
    import Storage from "$lib/services/utilities/storage";
	import { onMount } from "svelte";

    const storage = new Storage();
    let keys:Storage.LocalStorage[] = [];
    $: selectedKeys = [] as any[];
    onMount(async () => {
        keys = await MPCKeysGetAllStored();
        for (let key of keys) {
            selectedKeys.push(false);
        }
    });

    const handleSelectAll = () => {
        if (selectedKeys.filter((key) => key === true).length === selectedKeys.length) {
            for (let i = 0; i < selectedKeys.length; i++) {
                selectedKeys[i] = false;
            }
            return;
        }
        for (let i = 0; i < selectedKeys.length; i++) {
            selectedKeys[i] = true;
        }
    }

    $: test = false

</script>

<Modal bind:open={$MPCKeysExportInterface.open} title="Export Cold Wallet Keys" kind="crystal" actionText="Export Keys">
    {#if keys.length}
        <div class="d-flex flex-column gap-1">

            <Label text="Set Protective Password" />
            <Input type="password" className="" required />
            <Note kind="danger" className="t-6 fs90 mb-4" text="Ensure your password is secure, as it is required to decrypt your keys for future imports." />

            <div class="d-flex ai-c">
                <h6>Keys Available To Export</h6>
                {#if keys.length > 2}
                    <Button kind="default" size="sm" text="{selectedKeys.filter((key) => key === true).length === selectedKeys.length ? "Deselect" : "Select"} All" className="ms-auto mb-2" onClick={handleSelectAll} />
                {/if}
            </div>
            {#each keys as key, index}
                <Ticket selectable group="{String(index)}" value={selectedKeys[index]} bind:selected={selectedKeys[index]}>
                    <div class="d-flex gap-2 ai-c jc-s">

                        <SvgIcon icon="key" size={14}/>
                        <div class="d-flex flex-column">
                            <span class="t-6">Unknown Wallet</span>
                            <span class="fs80 text-muted">{key.key}</span>
                        </div>
                    </div>
    
                </Ticket>
            {/each}
        </div>
    {:else}

    {/if}

</Modal>
