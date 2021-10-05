<script lang="ts">
    import {SvgIcon} from '../../services/elements';

	export let text: any = "";
    export let onClick: any = [];
    export let kind:any = "button";
    export let size:string = "";
    export let className : string = "";
    export let checked = false;
    export let icon : string = ""
    export let coinCode : string = ""; 
    export let showCoinCode = false;
    export let iconAlign : string = "left"
    export let iconOnly = undefined;

</script>

<div
    class="BBToggle {kind} {kind == "button" ? checked ? "btn btn-primary" : "btn btn-default s__3" : ""} {className} {size != "" ? "btn-"+size :""}"
    class:active={checked}
    on:click|preventDefault={onClick}
    {...$$restProps}
    >
    {#if (icon != "" || coinCode != "") && (iconAlign == 'left' || iconOnly != undefined)}
    <SvgIcon {icon} {coinCode} {showCoinCode} {iconAlign} className="button-{size}{text==""?" iconOnly":""}" />
    {/if}
    {#if icon == "" || ((icon != "" || coinCode != "") && iconOnly == undefined)}{text}{/if}
    {#if (icon != "" || coinCode != "") && iconAlign == 'right'}
        <SvgIcon {icon} {coinCode} {showCoinCode} {iconAlign} className="button-{size}{text==""?" iconOnly":""}"/>
    {/if}
</div>
