<!--
    BBA Input
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Context items={[
            {name: "Edit", value: "1", click: () => functionName(optionalArg) },
            {name: "Remove", value: "0" }
            ]}>
        </Context>
-->

<script lang="ts">

    import Format from "../../services/utilities/format";
    import { onDestroy } from 'svelte';

    /* Element options */
    let randomN = Math.random().toString(36);
    export let id = "bbInput-" + randomN;
    export let name = "bbInput-" + randomN;
    export let type : string = "text";
    export let value;
    export let label = "";
    export let className : string = "";
    export let placeholder : string = "";
    export let format : string = ""; // supported: "currency"
    /* End element options */

    export let ref = null;

    const setType = (node) => {
        node.type = type;
    };

    $: if (ref != null && format != "") {
        
        if (format.toLowerCase() == "currency") {
            new Format().Currency(ref)
        }
    }

    onDestroy(() => {
        value = "";
    });

</script>

<div class="bbInput w100">
    {#if label != ""}
    <span class="muted w100 fs80 db mb-2">{label}</span>
    {/if}
    <!-- bind:this="{ref}" -->
    <input
    id="{id}"
    name="{id != "" && !id.startsWith("bbInput") && name.startsWith("bbInput") ? id : name}"
    use:setType
    class="form-control{className != "" ? " " + className : ""}"
    bind:this={ref}
    bind:value="{value}"
    placeholder="{placeholder}"
    
    />
</div>