<script>
	import {params, url} from '@roxi/routify'
	import Login from '../../../../src/components/Login/Login.svelte';
	// @ts-ignore
	import ModalHandler from '../../../../src/components/modals/modalHandler.svelte';

	let state= {
		url: $url("."),
		params: $params
	};

</script>
<Login state={state} />
<ModalHandler uniqueID={1} />