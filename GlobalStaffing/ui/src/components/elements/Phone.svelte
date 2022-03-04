<!--
    BBA Label
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
    <Phone className="w100 mb-3" label={_.GetLabel("Mobile Phone")} required bind:phoneNumber={phoneN} bind:phoneCode={phoneC} bind:selectedValue={countryCode} />
        
-->

<script lang="ts">
    import { onMount } from 'svelte';

    import {Dropdown,Input,Label} from '../../services/elements'
    import _ from '../../services/utilities/languages'
    import {getCountries} from '../../services/misc/getCountriesStates'

    export let className = "";
    export let label = "";
    export let required;
    export let phoneCode = "";
    export let phoneNumber = "";
    export let selectedValue = "";
    export let size = "lg";
	export let disabled = false;

    let countries;
    onMount(async ()=> {
        countries = await getCountries();
        if (phoneCode && !selectedValue) selectedValue = phoneCode;
    });

    const focusInput = (selectedValue) => {
        if (!selectedValue) return;

        let ddIn = document.querySelector<HTMLInputElement>(".phDDIn");
        if (ddIn) ddIn.focus()
    }

    let tmr;
    const handleInput = () => {
        clearTimeout(tmr)
        setTimeout(()=> {
            if (phoneNumber.indexOf(phoneCode) > -1) {
                phoneNumber = phoneNumber.replace(phoneCode,"");
            }
        },100)
    }

</script>

<div class="bbPhone {className}">
    {#if label}
    <Label text="{label}"/>
    {/if}
    <div class="d-flex gap-0">
        <Dropdown
            {disabled}
            search
            items={countries}
            size={size}
            required
            placeholder={_.GetLabel("choose")}
            elementClass="br-h btr0 bbr0"
            className="codesDD"
            flags
            codes
            minimal
            itemsConstructor="text:name,value:code"
            bind:selectedValue={selectedValue}
            bind:selectedValue2={phoneCode}
            on:select={()=>focusInput(selectedValue)}
        />
        <Input {disabled} ID="codeDDIn" type="tel" className="flex-1" required={required} onInput={()=>handleInput()} componentClass="phDDIn bl-h btl0 bbl0" size={size} bind:value={phoneNumber} />
    </div>
</div>

<style>
    :global(.codesDD) {width:111px !important;}
</style>