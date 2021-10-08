<script lang="ts">
	export let text: any = "";
    export let onClick: any = [];
    export let kind:any = "button";
    export let size:string = "";
    export let className : string = "";
    export let checked = false;

</script>

<div
    class="BBToggle {kind} {kind == "button" ? checked ? "btn btn-primary" : "btn btn-default s__3" : ""} {className} {size != "" ? "btn-"+size :""}"
    class:active={checked}
    on:click|preventDefault={onClick}
    {...$$restProps}
    >
    <slot/>{text}
</div>
