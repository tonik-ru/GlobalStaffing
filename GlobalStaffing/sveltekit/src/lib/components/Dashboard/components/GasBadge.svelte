<script lang="ts">
	import { SvgIcon } from "$services/elements";
	export let style = '';
	export let className = '';
	export let balanceFiat = 0;
	export let balanceCoin = 0;
</script>

<span
	class="b-r fs70 text-default t-6 lh-1 p-r {className}"
	style="{style}"
>
	<SvgIcon icon="gas" className="text-muted" size={10} />
</span>
