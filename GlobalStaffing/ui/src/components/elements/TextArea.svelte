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

    import { onDestroy } from 'svelte';
    import { Label } from "../../services/elements";

    /* Element options */
    let randomN = Math.floor(Math.random() * 10000);
    export let id = "bbTextArea-" + randomN;
    export let name = "bbTextArea-" + randomN;
    export let value :any = null;
    export let label = "";
    export let className : string = "";
    export let componentClass : string = "";
    export let placeholder : string = "";
    export let selectAll = undefined;
    export let onInput = undefined;
    export let ref = null;
    /* End element options */


    onDestroy(() => {
        value = "";
    });

    /* HIGHLIGHT ON INPUT FOCUS OPTION */
    let highlightOnFocus = undefined;
    if (selectAll != undefined && value != "") {
        highlightOnFocus = () => {
            ref.select();
        };
    }

</script>

<div class="bbTextArea{className != "" ? " " + className : ""}">
    {#if label != ""}
    <Label text={label}/>
    {/if}
    <!-- bind:this="{ref}" -->
    <textarea
    id="{id}"
    name="{id != "" && !id.startsWith("bbTextArea") && name.startsWith("bbTextArea") ? id : name}"
    on:focus={highlightOnFocus || undefined}
    class="form-control{componentClass != "" ? " " + componentClass : ""}"
    bind:this={ref}
    bind:value="{value}"
    on:input={onInput || undefined}
    placeholder="{placeholder}"
    {...$$restProps}
    />
</div>