<!--
    BBA Dropdown
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        Case 1:
        <Dropdown id="appType" name="toType" label="To Account Type" bind:selectedValue={toType} addHiddenControl items={[
				{text: "Any", value: "0", selected: true},
				{text: "Gift Cards", value: "1" },
				{text: "Account", value: "2" },
				{text: "Profile", value: "3" }
        ]} />
        Case 2:
        <Dropdown id="appTo" name="appTo" label="To Account" addHiddenControl items={toAccountsList}"/>
        Case 3 & 4:
        <Dropdown id="appFrom" name="appFrom" label="From Account" addHiddenControl items={data.accounts} forceDefault={[{name: "Any", id: "0"}]} itemsConstructor="text:name,value:id"/>
        <Dropdown id="appTriggerUser" name="appTriggerUser" label="Trigger By" addHiddenControl items={data.users} placeholder="Select User" forceDefault={[{name: "Any", id: "0"}]} itemsConstructor="text:name,value:id"/>
-->

<script lang="ts">
    import Dropdown from '../elements/Dropdown.svelte';  

    export let className : string = "";

</script>
<div class=""></div>
<div class="bbDDG{className != "" ? " " + className : ""}">
        <slot></slot>
</div>

<svelte:options immutable={true} accessors={true}/>