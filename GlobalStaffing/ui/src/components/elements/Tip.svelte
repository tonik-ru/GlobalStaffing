<!--
    BBA Tip
    Developer: Nate
    Example of use:
        	

-->

<script lang="ts">

    import { SvgIcon, ModalHandler } from '../../services/elements'
    
    export const className = "";
    export const size:string|number = 16;
    export let title: string = "";
    export let text: string = "";
    export let click : boolean = false;

    let openModal = false;
    const handleClick = () => {
        openModal = true;
    }
    
</script>

<div class="bbTip dib c-p {className}" data-tip="{text}" data-btip={click ? click : undefined} on:click={click ? handleClick : undefined}>
    <SvgIcon icon="help-circled" className="text-muted" size={size} />
</div>

{#if openModal}
    <ModalHandler title={title} text={text} open={true} on:close={()=>openModal = false}>
        <slot/>
    </ModalHandler>
{/if}