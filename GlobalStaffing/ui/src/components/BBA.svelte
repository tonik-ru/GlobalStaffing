<script lang="ts">

	import Header from './Header/Header.svelte'
	import Router from 'svelte-spa-router'
    import routes from '../services/routes'
import {link} from 'svelte-spa-router'
</script>
<Header />
<Router {routes} />

<a href="/abc" use:link>Thus Spoke Zarathustra</a>