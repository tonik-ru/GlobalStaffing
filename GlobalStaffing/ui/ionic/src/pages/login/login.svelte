<script>
	import Login from '../../../../src/components/Login/Login.svelte';
	import {params, url} from '@roxi/routify'

	let state= {
		url: $url("."),
		params: $params
	};

</script>
<Login state={state} />