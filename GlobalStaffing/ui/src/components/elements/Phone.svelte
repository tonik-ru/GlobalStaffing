<!--
    BBA Label
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->

<script lang="ts">
    import {Dropdown,Input,Label} from '../../services/elements'
    //import {getCountryStates} from '../../services/misc/getCountryStates'

    export let className = "";
    export let selectedValue = "";
    export let label = "";
    export let required;
    export let value;

    let countries = [{ID: 'US', Value: 'United States', code:'+1', Selected: false}, {ID: 'SI', Value: 'Slovenia', code:'+386', Selected: false},{ID: 'AF', Value: 'Afghanistan', Selected: false},{ID: 'AX', Value: 'Aland Islands', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false},{ID: 'AL', Value: 'Albania', Selected: false}]

    const focusInput = () => {
        let ddIn = document.querySelector(".phDDIn");
        if (ddIn) ddIn.focus()
    }

</script>

<div class="bbPhone {className}">
    {#if label}
    <Label text="{label}"/>
    {/if}
    <div class="d-flex gap-0">
        <Dropdown search items={countries} elementClass="br-h btr0 bbr0" className="codesDD" flags codes minimal itemsConstructor="text:Value,value:ID" bind:selectedValue={value} on:select={()=>focusInput()} />
        <Input ID="codeDDIn" type="tel" className="flex-1" required={required} componentClass="phDDIn bl-h btl0 bbl0" size="lg" />
    </div>
</div>

<style>
    :global(.codesDD) {width:111px !important;}
</style>