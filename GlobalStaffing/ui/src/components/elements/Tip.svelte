<!--
    BBA Tip
    Developer: Nate
    Example of use:
        	

-->

<script lang="ts">

    import { SvgIcon, ModalHandler, Device } from '../../services/elements'
    import {device} from '../../services/utilities/general'

    export const className = "";
    export const size:string|number = $device.mobile ? 20 : 16;
    export let title: string = "";
    export let text: string = "";

    let hasSlots = $$slots.default != undefined ? true : false;

    let openModal = false;
    const handleClick = () => {
        openModal = true;
    }
    
</script>
<!-- data-tip="{!$device.mobile ? text: undefined}" data-btip={hasSlots && !$device.mobile ? true : undefined}-->
<div class="bbTip dib c-p {className}" on:click={hasSlots || $device.mobile ? handleClick : undefined}>
    <SvgIcon icon="help-circled" className="text-muted-light" size={size} />
</div>

{#if openModal}
    <ModalHandler title={title} text={text} open={true} on:close={()=>openModal = false}>
        <slot/>
    </ModalHandler>
{/if}