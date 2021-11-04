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
			<Button text="Login" className="w100 mb-2" size="sm" onClick={()=> loadComponent("Login")} />
			<Button text="Approvals"  className="w100 mb-2" size="sm" onClick={()=> loadComponent("Approvals")} />
			<Button text="Invoices"  className="w100 mb-2" size="sm" onClick={()=> loadComponent("Invoices")} />
			<br>

		</div>
		<div class="col-10">
			<svelte:component this={LoadComponent}></svelte:component>
		</div>
	</div>
</div>