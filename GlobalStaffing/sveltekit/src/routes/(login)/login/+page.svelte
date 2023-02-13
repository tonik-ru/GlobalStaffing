<script lang="ts">
	import Login from '../../../components/Login/Login.svelte';
	import { page } from '$app/stores';

	let state = {
		url: $page.url.href,
		params: $page.params
	};
</script>

<Login {state} />
