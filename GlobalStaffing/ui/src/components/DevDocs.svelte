<script lang="ts">
	import Button from '../components/elements/Button.svelte'
	import Components from '../services/listComponents';

	let LoadComponent : any;
	async function loadComponent(name) {
		const res = await Components.Get(name);
		LoadComponent = res.load;
    }

</script>

<div class="container-fluid">
	<div class="row">
		<div class="col-2">
			<Button text="Approvals" size="sm" onClick={()=> loadComponent("Approvals")} />
			<br>
			<Button text="Gift Cards" size="sm" onClick={()=> loadComponent("GiftCards")} />
		</div>
		<div class="col-10">
			<svelte:component this={LoadComponent}></svelte:component>
		</div>
	</div>
</div>