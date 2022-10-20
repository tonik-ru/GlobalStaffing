<script>
	import Login from '../../components/Login/Login.svelte';
	import { params, url } from '@roxi/routify';

	let state = {
		url: $url('.'),
		params: $params,
	};
</script>

<Login {state} />
