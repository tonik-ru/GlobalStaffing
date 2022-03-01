<!--
    BBA TextArea
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <TextArea placeholder="" className="" componentClass="" bind:value={propName} />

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
    export let disabled = false;
    export let required = undefined;
    /* End element options */

    if (disabled) required = false;

    // onDestroy(() => {
    //     value = "";
    // });

    /* HIGHLIGHT ON INPUT FOCUS OPTION */
    let highlightOnFocus = undefined;
    if (selectAll != undefined && value != "") {
        highlightOnFocus = () => {
            ref.select();
        };
    }

</script>

<div class="bbTextArea {className}">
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
    aria-required={required}
    aria-disabled={disabled || undefined}
    {...$$restProps}
    />
</div>

<style>
    .bbTextArea textarea {min-height:135px;}
</style>