<script lang="ts">
	export let text: string;
    export let onclick: any;
    export let kind:any = "primary";
    export let size:string = "";
</script>

<button class="btn btn-{kind}{size!="" ? " btn-"+size : ""}" on:click|preventDefault={onclick}>{text}</button>